# DLC-87: Update part of a record

Story: https://dilcore.atlassian.net/browse/DLC-87 (epic DLC-83). Blocker DLC-20 is merged (`170d8b7`). DLC-21 waits for this story.

Backend only, no UI, no mockups. Branch: `claude/gracious-ritchie-acvgxa`. Baseline: not run yet; run `dotnet test Dilcore.Platform.Api.slnf` before the first edit.

## Open question

**What does the 200 body look like?** The epic says responses follow the current definition (POST does). DLC-86 was changed in review so that GET answers the record as stored.

- **Proposed: as stored, like GET.** PATCH then answers exactly what the next GET answers, and `StoredRecordBody` is reused unchanged.
- Alternative: current definition, like POST. `RecordResponseBuilder.Build` then needs an `updatedAt` argument.

## Design

```
PATCH /data/{entitySchemaName}/{id:guid}          (workspace.data.write)
  RecordBody.ReadAsync                            not one JSON object: 400
  -> UpdateRecordCommand
     -> LoadEntitySchemaBehavior                  unknown entity: 404          (reused)
     -> RefuseAbstractEntityBehavior              abstract entity: 400         (made generic)
     -> ValidateRecordChangesBehavior             eTag and sent values: 400, all errors by path
     -> UpdateRecordHandler
        -> IEntityDataGrain.UpdateAsync           unknown record: 404, outdated eTag: 409
           -> RecordGrainStorage.WriteStateAsync
              -> IRecordRepository.UpdateAsync    replace, filtered by _id and eTag
        -> StoredRecordBody.Build                 (reused)
```

- **Validation.** `RecordFieldsValidator` already checks only the values sent and drops unknown names, so `id`, `createdAt` and `updatedAt` are ignored with no extra code. Update does not call `RecordIdReader`: the id comes from the route.
- **eTag.** Must be a string holding a number, as responses send it. Missing or anything else: 400 at path `eTag`, returned together with the field errors. A different number: 409.
- **Merge.** In the grain, on a copy of the held record:
  `Merge(changes, MergeArrayHandling.Replace, MergeNullValueHandling.Merge)`.
  This covers nested merge, array replace, null on a field or an object, and keeps removed fields. Field types cannot change and removed names cannot be reused (`FieldSafetyRules`), so stored and sent values always match in kind.
- **Copy before merge.** `CreateRecordGrainResult` is `[Immutable]` and may share the held `JObject`.
- **Grain.** Load through the existing `GetAsync` path, compare eTag, merge, set `ETag + 1` and `UpdatedAt`, then save. `SaveAsync` is shared with create: a refused write drops the activation.
- **Storage.** `ETag == 1` inserts, anything higher updates with the filter `eTag == ETag - 1`. No match is `InconsistentStateException`, answered as 409.
- **Repository.** Reuse `BuildDocument`, without the record's `id` property (it is `_id`). The id registry does not change.
- **No model lock and no new dependency**, as with create.

## Tasks

One sequential area, done in the main thread, test first in each step.

| # | Change | Tests |
|---|---|---|
| 1 | Store: `IRecordRepository.UpdateAsync`; rename `InsertRecordRequest` to `WriteRecordRequest` | `RecordRepositoryTests`, `RecordStorageTests` |
| 2 | Actors: `UpdateRecordGrainRequest` and `UpdateRecordGrainResult` (`IsOutdated`, `RecordGrainResult?`), `IEntityDataGrain.UpdateAsync`, storage branch | `EntityDataGrainTests` |
| 3 | Core: move `FieldValueRules`, `RecordErrors`, `RecordFieldsValidator` to `Shared`; make the abstract behavior generic; command, context, behavior, handler in `Features/Records/Update`; register | new `Update/*Tests`, existing create tests stay green |
| 4 | WebApi: `MapPatch` | `DataEndpointsTests` |
| 5 | Client: `UpdateRecordAsync`, `SafeUpdateRecordAsync` | `DataClient*Tests` |
| 6 | Integration | new `RecordUpdateEndpointTests` on `RecordEndpointTestBase` |
| 7 | Docs: `AGENTS.md` of Data.Core, Actors, Actors.Abstractions, Store, WebApi, WebApi.Client; `GLOSSARY.md` gets **Update record** | `tools/check-whitespace.py` |

## Acceptance criteria and tests

| Criterion | Proved by |
|---|---|
| PATCH returns 200 with the updated record | integration, endpoint |
| `eTag` missing 400, outdated 409 | behavior, grain, integration (also two updates with one eTag) |
| Omitted and removed fields keep their values | grain, integration |
| Nested merge, array replace | grain, integration |
| `null` on a field and on an object | grain, integration |
| `id`, `createdAt`, `updatedAt` ignored | behavior, integration |
| `eTag` increases, `updatedAt` set | grain (manual clock) |
| `workspace.data.write` required | endpoint, integration (403) |
| Typed client method | client tests, used by integration |
| Several errors by path, unknown names ignored | behavior, integration |
| Unknown record or entity 404, abstract entity 400 | behavior, integration |
| Another workspace gets 404 and nothing changes | integration |

## Evaluate

`dotnet test Dilcore.Platform.Api.slnf` and `Dilcore.Platform.Client.slnf` (Docker needed for integration tests), `python3 tools/check-whitespace.py`, review against `.rules/`.