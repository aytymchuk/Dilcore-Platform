# DLC-21: Link records of related entities

Story: https://dilcore.atlassian.net/browse/DLC-21 (epic DLC-83). Blockers DLC-19, DLC-20, DLC-87 and DLC-90 are on `main` (DLC-20, 87 and 90 still show "In Review" in Jira).

Backend only, no UI. Branch: `claude/jolly-ptolemy-19ln6i`. Baseline: `dotnet test Dilcore.Platform.Api.slnf` passes, integration tests included (301).

## Open questions

Each has a proposed answer, which the design below assumes.

1. **List is not built.** The story wants relationship fields on "GET and list", but listing records is DLC-89, still To Do.
   Proposed: do GET here, make the reverse query take many ids, and let DLC-89 use it.
2. **Inherited side that does not store the link.** `Order` declares one-to-many `lines`; `SpecialOrder` extends `Order`. `line.orderId` accepts only records of `Order`, and a child's record does not count as its parent's. So `specialOrder.lineIds` can never hold anything.
   Proposed: such a side is not part of the derived entity. It is not returned, and a value sent for it is ignored. Inherited sides that store the link work normally, but `customer.orderIds` does not list a `SpecialOrder`.
3. **`links` is not a reserved name.** The story stores links under `links.<name>`, and a tenant's own field called `links` would collide with it.
   Proposed: store them under `_links.<name>`. No schema name starts with an underscore.
4. **`null` for a "many" field.** The epic says any field accepts `null`; the story says `null` clears a single link and `[]` clears all.
   Proposed: 400 for `null` on a "many" field.

## Assumptions

- A relationship field with no link is returned as `null` or `[]`, never left out.
- The same id twice in an array counts once. A `null` item is a 400.
- A field and an old relationship with the same name: the field wins.
- A new record cannot link to itself (the target does not exist yet). An existing one can.
- A PATCH that changes only the non-storing side still raises the `eTag` of the requested record, as every PATCH does now.
- No new `IEntityDependencySource`: links live inside records, and records already block the deletion of their entity.

## Design

Only a ManyToOne side, or one side of a one-to-one, stores a link. So a stored link is always one UUID, never an array.

```
POST / PATCH
  LoadEntitySchemaBehavior
  RefuseAbstractEntityBehavior
  Validate fields (existing)
  ValidateRecordLinksBehavior    new: shape and target exists, errors by path; splits into
                                   own links  -> record._links.<name>
                                   other side -> "the records holding me must be exactly these"
  handler -> EntityDataGrain -> RecordGrainStorage -> RecordRepository
                                 no other-side sets: write as today
                                 otherwise one transaction: this record and the added/removed ones
  handler tells each changed record's grain to reload
GET
  handler -> grain (own record) + one indexed query per non-storing side
```

- **Which side stores what** is decided in Blueprints. `IEntitySchemaGrain` gains a call that answers, per relationship field: name, one or many, stores or not, target entity, and the other side's name. It uses `IsLinkOwner` (old sides have no stored flag) and `FindCounterpart` against the declaring entity, which for an inherited side is the base.
- **Grain state** keeps `_links` inside the record `JObject`, so the existing PATCH merge handles omitted and `null`. `StoredRecordBody` turns it into flat fields and hides links of removed relationships.
- **Transaction.** For each wanted set, read the current holders, unlink the ones left out, link the added ones. An added record that points to another *existing* record is a 409. Updates filter on the value read, and take a new `eTag` and `updatedAt`. Parallel claims cause a write conflict; the retry then sees the link and answers 409.
- **One-to-one** from the storing side: a unique partial index on `_links.<name>`, duplicate key answered as 409. Every other link field gets a plain index.
- **Indexes** are ensured per tenant, entity and set of link fields, before any transaction, so that a relationship added later gets its index.
- **Reload.** The handler calls a new `IEntityDataGrain.ReloadAsync` for each changed record. Grains do not call each other, so two records cannot wait on each other.
- **Deleting** a record needs no change.

## Tasks

One sequential chain, done in the main thread, each test first.

| # | Change | Tests | After |
|---|---|---|---|
| 1 | Blueprints: relationship field descriptor on `IEntitySchemaGrain` | `Blueprints.Actors.Tests`: both sides, one-to-one, self, inherited, old sides | - |
| 2 | Store: `_links` read and write, reverse query, exists check, indexes | `Data.Store.Tests` | 1 |
| 3 | Store: transaction for other-side writes, 409 | `Data.Store.Tests` with a replica set | 2 |
| 4 | Actors: pass link sets, report changed records, `ReloadAsync` | `Data.Actors.Tests` | 3 |
| 5 | Core: link validation behavior, handlers, response shape | `Data.Core.Tests` | 1, 4 |
| 6 | Integration: new `RecordLinkEndpointTests` on `RecordEndpointTestBase` | itself | 5 |
| 7 | Docs: `AGENTS.md` of touched projects, `GLOSSARY.md` (linking records) | `tools/check-whitespace.py` | 6 |

WebApi endpoints and the typed client carry flat JSON already, so no change is expected there.

## Acceptance criteria and tests

| Criterion | Proved by |
|---|---|
| POST and PATCH take both sides, inherited too | Core, integration |
| UUID or `null`; array of UUIDs | Core |
| Non-UUID, missing or child-entity target: 400 with path | Core, integration |
| Omitted keeps; `null` clears; array is the whole list; `[]` clears | actors, integration (create and update, both sides) |
| Other-side write is all or nothing and raises each `eTag` | store, integration |
| Taken record: 409, nothing saved, also in parallel; own `customerId` still changes | store, integration (two parallel requests) |
| GET returns both sides; get after an other-side write is fresh | actors, integration |
| List returns both sides | DLC-89 (question 1) |
| Deleted target: UUID stays, drops out of computed fields, can be replaced | integration |
| Unknown names ignored; existing relationship names work | Core, integration with an old relationship document |
| Link fields indexed, also for later relationships | store, integration |
| No links across workspaces | integration: another workspace's id is reported as missing |

## Risk

Transactions need MongoDB to run as a replica set. The integration tests do; confirm that the deployed cluster and local setups do too.

## Evaluate

`dotnet test Dilcore.Platform.Api.slnf` (Docker needed), `python3 tools/check-whitespace.py`, review against `.rules/evaluation.md` and `.rules/maintenance.md`.