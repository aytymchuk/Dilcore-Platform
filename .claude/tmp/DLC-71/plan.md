# DLC-71 Connect many to many through an entity in between

Status: implemented.
Mockups: artifact 3Y99h89AmgxtEEW54LEtSK (RelMany = step 1, Relationships, Main, PhoneList; RelNames = pattern for step 2).
Branch: `claude/loving-lamport-nfruee` (the session's branch, in place of `feature/...`).
Blocker DLC-70: merged (#157), Jira still says "In Review".
Out of scope: inherited fields (DLC-72), diagram (DLC-73), half-saved changes (DLC-80), hiding in projections (DLC-24).

## Decided by the owner
- Entity in between is derived, not stored (item 3).
- Step 2 shows four full groups: name, schema name, optional description (item 2).
- Self wording and "Product link" as in item 1.
- "Through" row keeps today's Edit and Remove on the Order and Order product relationship (item 4).

## Not in the mockups (1-4 settled above; texts and 5-10 are proposals)
1. Self: fourth sentence "Each product can have many other products, and the other way round" / "Each product can be listed by many other products". Suggested entity name "Product link". All four side names start empty.
2. Step 2: popup title as today; intro "Name both sides of the two relationships."; box with the two sentences of step 1; four groups in the RelNames pattern (name, schema name + Edit, optional description): "On Order it is called", "On Order product, the order is called", "On Order product, the product is called", "On Product it is called". Suggested: "Products", "Order", "Product", "Orders". Buttons "Back", "Add relationship".
3. Entity in between: exactly two relationships, both "belongs to one". Derived, not stored (story's technical note). An ordinary entity of this shape gets the label too; a third relationship removes it.
4. "Through" row: Edit and Remove act on the real relationship (Order and Order product), with today's popups and texts.
5. Info box says why: "An order can have many products and a product can be in many orders, so something has to hold each pair." then "Each order product belongs to one order and one product. You can add fields to it later, such as Quantity or Price." (sample field names kept as written).
6. Entity name: marked "Suggested" (DESIGN rule 6), numbered if taken. A taken schema name (`ENTITY_SCHEMA_NAME_TAKEN`) returns to step 1 and shows at the name.
7. Toast: "Relationship added" / "Add fields to Order product, such as Quantity or Price." with button "Add fields" that opens the new entity. It respects the leave guard.
8. "Connects Order and Product": in the list in place of "Connects to ..."; on the entity page under the description. Self: "Connects Product and Product".
9. Popup stays 520px (mockup 600px; DLC-70 decision). Phone: same content in the scrolling sheet.
10. Schema names of sides that clash are suffixed by the API, as today.

## Design
- No new relationship type. One create call with two `ManyToOne` references (API supports it, atomic, under the model lock).
- API: `RelationshipDescriber` adds `Through { entityId, entityName }` to a side whose related entity is in between (one extra load of far entities).
- API: a refusal of create says which reference it is about, so the form marks the right one of four fields (today: code only, no index).
- BFF: create accepts relationships (mapping shared with AddRelationship); entity answer passes `through`; list answer gains `connects`.
- SPA: fourth choice is a UI type, not a `RelationshipType`; own four-name step; `Notifier.success` gains an optional action, `useSendCommand` gives it the output; refresh list, both entities and picker data.
- No new dependency kind (`.rules/dependencies.md`): relationships are already covered.

## Criteria and tests
| Criterion | Tests |
|---|---|
| Fourth sentence; box; name and schema name editable | `relationshipSentences.test.ts`, `AddRelationship.test.tsx` |
| What exists afterwards; four suggested names | `relationshipNames.test.ts`, `AddRelationship.test.tsx` |
| Saved together or not at all | grain tests (final save fails with two sides), integration (second side refused: no new entity, targets unchanged) |
| Toast offers to add fields | `toastNotifier.test.tsx`, `AddRelationship.test.tsx` |
| "Connects X and Y" in list and page | `BffEntitiesTests`, `EntityList.test.tsx`, `EntityPage.test.tsx` |
| "through Order product" on both sides | describer tests in Core, integration, `RelationshipsSection.test.tsx` |
| Self many to many | grain, integration, `AddRelationship.test.tsx` |
| Component: normal, taken name, self, failed save | `AddRelationship.test.tsx` |
| Refusal names the right side; busy | Core, integration, `BffRelationshipTests`/`BffEntityTests` |

## Tasks and waves
- A (.NET API): `Through`, reference index on refusals; `src/Blueprints`, its tests, integration tests.
- B (BFF, after A): `src/Web/WebApp.Bff`, its tests, `src/Web/README.md`.
- C (SPA): `src/Web/WebApp.Spa`.
- D (docs, last): GLOSSARY ("Relationship", entity in between), DESIGN.md (toast button, many to many), affected AGENTS.md.
Waves: contract first, then A and C, then B, then D, evaluation and review.

## Risks
- A server stop between the writes leaves half a relationship (DLC-80).
- A rolled-back create still changes the targets' eTag, so someone editing them gets a conflict.

## Baseline
At cdd47e7: `dotnet test Dilcore.Platform.Api.slnf` passes (integration 204/204); `make check` passes all steps (SPA 809, BFF 333) after `npm ci` (stale `node_modules`). Its only failure was this file's final newline. Not run: `WebApi.Client` tests and `Tenancy.Contracts.Tests` (not in the filter).

## Contract (settled)
Owner approved the proposals on 2026-12-30.

API (`src/Blueprints`):
- `EntityReferenceDto.LeadsTo { Guid EntityId, string EntityDisplayName }?`: set when the related entity is in between (exactly two references, both `ManyToOne`) and this side is the other end of one of them; names the target of the other one (may be this entity).
- A refused create that is about one of its references keeps its status, `errorCode` and message, and lists `errors` as `{ "references[n]": [message] }`. Codes are unchanged.

BFF:
- `POST /bff/workspaces/{ws}/entities` accepts optional `relationships: [{ type, entityId, schemaName, name, description, reverseSchemaName, reverseName, reverseDescription }]` (same shape as adding one). Answer stays `{ id }`.
- Entity answer: `connects: string[]` (the two names when the entity is in between, else empty); each relationship gains `leadsTo: { entityId, entityName } | null`.
- List item: `connects: string[]`, same rule. `connectsTo` stays.

SPA sends the in-between entity as `{ name, schemaName, description: "", baseOnly: false, basedOn: null, relationships: [to this entity, to the picked entity] }`, both `ManyToOne`. In each, `name` is the in-between side and `reverseName` the other entity's side. `errorCode` with `RELATED_` means the reverse fields.