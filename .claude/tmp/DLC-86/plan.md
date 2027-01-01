# DLC-86: Get a record by id

Story: https://dilcore.atlassian.net/browse/DLC-86 (epic DLC-83). Blocker DLC-20 is merged (`170d8b7`), although Jira still shows it In Review.

Baseline: `dotnet test Dilcore.Platform.Api.slnf` passes on `170d8b7`, integration tests included. Backend only, no UI, no mockups.

Branch: `claude/vibrant-curie-pqdirf`.

## Decisions

1. **No abstract check on read.** A record of an abstract entity cannot be created, so a read of one is a 404. An entity that had records and was made abstract afterwards still shows them.
2. **The grain answers from its state.** The first get reads the record into state; later gets are answered from it, for the same entity only. Two entities can hold the same id today, which must not happen: DLC-95, fixed in its own pull request.

3. **The record is returned as stored** (review of PR 171): plain JSON from the collection with all system fields, not shaped by the current definition. This replaces the story's criterion on added and removed fields, and the response builder and criteria below that mention it.

## Design

```
GET /data/{entitySchemaName}/{id:guid}   (workspace.data.read)
  -> GetRecordQuery
     -> LoadEntitySchemaBehavior        unknown entity 404
     -> GetRecordHandler
        -> IEntityDataGrain(id, tenant).GetAsync(schema.SchemaName)
           -> RecordGrainStorage.ReadStateAsync
              -> IRecordRepository.FindAsync(schemaName, id)
        -> RecordResponseBuilder        current definition, own and inherited fields
```

- **Behavior shared with create.** `.rules/core.md` keeps existence checks out of handlers. Make `LoadEntitySchemaBehavior` generic over a small request interface with an `EntitySchemaName`, with its own scoped `EntitySchemaContext`. The abstract check moves to `RefuseAbstractEntityBehavior`, which only create runs, like its field validation.
- **Read through grain storage.** The grain sets the entity name on its state and calls `ReadStateAsync`. The storage does nothing while the name is empty (the read Orleans makes on activation). Returns null when no document exists. To confirm with the grain test: Orleans keeps the name set before the read.
- **Stored values back to JSON.** The library writes UUIDs as `$binary` and dates before 1970 as `$numberLong`, so its output cannot feed the response builder. Add one reader class in `Data.Store` that turns a `BsonDocument` into the same shape insert returns (`$numberDecimal`, `$date`, `$uuid` markers). GET then matches the POST body, including `5` staying `5`.
- **Response builder.** Move `RecordResponseBuilder` and `ExtendedJson` from `Records/Create/Validation` to `Records/Shared`. Add an `updatedAt` parameter (today it repeats `createdAt`).
- **Route.** `{id:guid}`, so an id that is not a UUID is a 404.
- **Removed fields.** Retired names cannot be reused, so a stored value never meets a field of another type.

## Criteria and tests

| Criterion | Tests |
|---|---|
| 200 with the record | Integration: GET body equals the POST body, every field type, nested and inherited; a date before 1970; `Data.Core.Tests` handler |
| Needs `workspace.data.read` | `Data.WebApi.Tests` with and without the permission; integration: role without it gets 403 |
| Unknown record or entity: 404 | Handler, behavior, integration; non-UUID id |
| Another tenant's record: 404 | Integration: tenant B has an entity of the same name and asks for A's id, before and right after A reads it |
| Added field null, removed field hidden | Integration: create, change the entity, read |
| Same id in two entities | Grain and integration: each returns its own values |
| Typed client method | `WebApi.Client.Tests`: `GetRecordAsync`, `SafeGetRecordAsync` |
| No storage names in a response | Integration on 200 and 404; repository failure is sanitized (`Data.Store.Tests`) |

## Tasks

In order, one area, TDD for each (`.rules/testing.md`).

| # | Task | Files |
|---|---|---|
| 1 | `FindAsync` and the stored-value reader | `Data.Core/Abstractions`, `Data.Store`, `Data.Store.Tests` |
| 2 | `GetAsync` on the grain, storage read, result type | `Data.Actors.Abstractions`, `Data.Actors`, `Data.Actors.Tests` |
| 3 | Generic schema behavior, shared builder, query and handler | `Data.Core`, `Data.Core.Tests` |
| 4 | Endpoint | `Data.WebApi`, `Data.WebApi.Tests` |
| 5 | Client methods | `WebApi.Client`, `WebApi.Client.Tests` |
| 6 | End-to-end tests | `WebApi.IntegrationTests/RecordReadEndpointTests.cs` |
| 7 | Docs | `GLOSSARY.md` ("Get record"), `AGENTS.md` of the projects above |

## Evaluation

`dotnet build` and `dotnet test Dilcore.Platform.Api.slnf`, `dotnet test Dilcore.Platform.Client.slnf`, `python3 tools/check-whitespace.py`, then a review against `.rules/evaluation.md` and `.rules/maintenance.md`.

Out of scope: update, delete, list, relationship links (DLC-21), BFF and SPA.