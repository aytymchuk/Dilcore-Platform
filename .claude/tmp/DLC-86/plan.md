# DLC-86: Get a record by id

Story: https://dilcore.atlassian.net/browse/DLC-86 (epic DLC-83). Blocker DLC-20 is merged (`170d8b7`), although Jira still shows it In Review.

Baseline: `dotnet test Dilcore.Platform.Api.slnf` passes on `170d8b7`, integration tests included. Backend only, no UI, no mockups.

Branch: `claude/vibrant-curie-pqdirf`.

## Open questions

1. **A record of an entity that was made abstract after the record was saved.** The story says nothing. The epic maps "abstract entity" to 400. Proposed: 400, the same as create. Consequence: those records cannot be read, yet they still block deleting the entity. DLC-88 must settle how they are removed.
2. **Does `EntityDataGrain` cache the record?** Proposed: no. It reads the database on every call and deactivates, as create does today. The grain is keyed by record id and tenant, without the entity, and one id may exist in two entities, so a cache would first need a new grain key.

## Design

```
GET /data/{entitySchemaName}/{id:guid}   (workspace.data.read)
  -> GetRecordQuery
     -> LoadEntitySchemaBehavior        unknown entity 404, abstract 400
     -> GetRecordHandler
        -> IEntityDataGrain(id, tenant).GetAsync(schema.SchemaName)
           -> RecordGrainStorage.ReadStateAsync
              -> IRecordRepository.FindAsync(schemaName, id)
        -> RecordResponseBuilder        current definition, own and inherited fields
```

- **Behavior shared with create.** `.rules/core.md` keeps existence checks out of handlers. Make `LoadEntitySchemaBehavior` generic over a small request interface with an `EntitySchemaName`, with its own scoped `EntitySchemaContext`. Command validation behaviors stay registered for create only.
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