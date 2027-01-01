# DLC-88: Delete a record

Story: https://dilcore.atlassian.net/browse/DLC-88 (epic DLC-83). Blocker DLC-20 is merged (`170d8b7`), though Jira still shows it In Review.

Backend only, no UI, no mockups. Branch: `claude/practical-fermi-qpqsmw`.

## A claim left behind (decided: accept)

The record is deleted first, then its id claim. If the second step fails, the answer is 500, the record is gone and the claim stays: the same entity can reuse the id, another cannot, and a retried DELETE returns 404. As for the claim a failed insert leaves, this is accepted and said in `Data.Store/AGENTS.md`. The other order is not an option: a record without a claim would let another entity take its id (DLC-95).

## Decisions

1. **The command is `ICommand<Guid>`**, so the existing generic behaviors apply. The endpoint answers 204.
2. **An abstract entity returns 400**, as update does and the epic's table says. The behavior's message ("Cannot write a record of abstract entity") also fits.
3. **`eTag` is read as update reads it**: a number, else 400 at path `eTag`. Unknown entity: 404, also without an `eTag`.
4. **Links are not touched.** DLC-21 is not built, so nothing links yet.
5. **No model lock** (`IEntityModelChange`): the epic leaves the lock between records and entity deletion out of scope.
6. **The empty collection stays** after the last record. `HasAnyAsync` is false, so the entity definition can be deleted.

## Design

```
DELETE /data/{entitySchemaName}/{id:guid}?eTag=   (workspace.data.write)
  -> DeleteRecordCommand(entitySchemaName, id, eTag) : ICommand<Guid>
     -> LoadEntitySchemaBehavior                  unknown entity: 404          (reused)
     -> RefuseAbstractEntityBehavior              abstract entity: 400         (reused)
     -> DeleteRecordHandler                       missing or bad eTag: 400
        -> IEntityDataGrain.DeleteAsync           unknown record: 404, outdated eTag: 409
           -> RecordGrainStorage.ClearStateAsync  (throws NotSupportedException today)
              -> IRecordRepository.DeleteAsync    delete by _id and eTag, then the claim by _id and entity
```

- **eTag.** Move `RecordETagReader` to `Shared` and have it take the text; update passes its body value. The handler parses it: one value needs no behavior of its own.
- **Grain.** Load through the `GetAsync` path, compare the eTag, clear the state, then always `DeactivateOnIdle`, so nothing is answered from held state.
- **Result.** `DeleteRecordGrainResult`: deleted, outdated or not found.
- **Storage.** No document matched is `InconsistentStateException`, answered as 409. The claim is then left alone.
- **Concurrency.** Create, update and delete of one id go through one grain, so a create cannot run between the two deletes.
- **Client.** `DeleteRecordAsync(entitySchemaName, id, string eTag)`, the string a response has, and `SafeDeleteRecordAsync`.

## Tasks

One sequential area, done in the main thread, failing test first in each step.

| # | Change | Tests |
|---|---|---|
| 1 | Store: `IRecordRepository.DeleteAsync` and claim release | `RecordRepositoryTests`, `RecordStorageTests` |
| 2 | Actors: `IEntityDataGrain.DeleteAsync`, result type, `ClearStateAsync` | new `EntityDataGrainDeleteTests` |
| 3 | Core: command and handler in `Features/Records/Delete`, shared eTag reader, register behaviors | new `Delete/*Tests`, update tests stay green |
| 4 | WebApi: `MapDelete` | `DataEndpointsTests` |
| 5 | Client: typed and safe methods | `DataClient*Tests` |
| 6 | Integration | new `RecordDeleteEndpointTests` on `RecordEndpointTestBase` |
| 7 | Docs: `AGENTS.md` of Data.Core, Actors, Actors.Abstractions, Store, WebApi, WebApi.Client; `GLOSSARY.md` gets **Delete record** | `tools/check-whitespace.py` |

Task 7 also removes the outdated DLC-95 remark in `Data.Actors/AGENTS.md`.

## Acceptance criteria and tests

| Criterion | Proved by |
|---|---|
| DELETE returns 204 and removes the record | repository, endpoint, integration |
| Missing `eTag` 400, outdated 409, nothing deleted | handler, grain, integration |
| Get, update and delete afterwards return 404 | grain, integration |
| Claim removed, id usable again, also by another entity | repository, integration |
| A record that others link to can be deleted | integration: an `Identifier` field holding its id stays unchanged |
| Entity definition deletable after its last record | integration |
| `workspace.data.write` required | endpoint, integration (403) |
| Typed client method | client tests, used by integration |
| Another workspace gets 404 and nothing changes | integration |
| Unknown entity 404, abstract entity 400 | integration |

## Evaluate

`dotnet test Dilcore.Platform.Api.slnf` and `Dilcore.Platform.Client.slnf` (Docker for integration tests), `python3 tools/check-whitespace.py`, review against `.rules/`.

## Baseline

`dotnet test Dilcore.Platform.Api.slnf` at `c154438`, with Docker: 1479 passed (280 of them integration tests), 0 failed, 0 skipped.

## Result

Implemented. With Docker: `Dilcore.Platform.Api.slnf` 1514 passed, `Dilcore.Platform.Client.slnf` passed (292 integration tests in it), 0 failed, 0 skipped. Whitespace check passed.

## Changed in review (PR #173)

A record made again under a deleted record's id started at `eTag` 1, so an old `eTag` could delete or overwrite it. The owner decided: the `eTag` is the time of the write in Unix milliseconds, always greater than the record's last one. This replaces "a new record has `eTag` 1" of DLC-20. Records stored with a small `eTag` keep working, and no migration is needed.