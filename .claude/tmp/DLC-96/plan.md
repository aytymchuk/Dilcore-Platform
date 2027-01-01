# DLC-96: Return a created record as stored

Story: https://dilcore.atlassian.net/browse/DLC-96 (epic DLC-83). No blockers: `GET` (DLC-86) is merged. Its own pull request, apart from DLC-87.

Backend only, no UI, no mockups. Branch: `claude/eloquent-ritchie-v9pd4h`. Baseline: `dotnet test Dilcore.Platform.Api.slnf` on `25d6371`.

## Decisions

1. **The 201 body is built by `StoredRecordBody`**, the builder that `GET` and `PATCH` use.
2. **The grain contract does not change.** `CreateRecordGrainResult` has no `UpdatedAt`; the handler passes `CreatedAt` for it, as a new record has one time.
3. **This replaces the epic's rule** "Responses follow the current definition" for create.

## Design

```
POST /data/{entitySchemaName}              (unchanged up to the handler)
  -> CreateRecordHandler
     -> IEntityDataGrain.CreateAsync       unchanged
     -> StoredRecordBody.Build             replaces RecordResponseBuilder
  -> CreatedRecordResult                   201 and Location, unchanged
```

## Tasks

One sequential area, done in the main thread, test first.

| # | Change | Files |
|---|---|---|
| 1 | Failing unit test: a field not sent is left out, one sent as `null` is `null`, markers are plain values, `updatedAt` equals `createdAt` | `CreateRecordHandlerTests` |
| 2 | Failing integration tests: omitted and `null` fields, top level and nested; `POST` body equals `GET` body, from grain state and from the database | `RecordCreationEndpointTests`, `RecordReadEndpointTests` |
| 3 | Build the body with `StoredRecordBody` | `CreateRecordHandler` |
| 4 | Delete the old builder and its test | `RecordResponseBuilder`, `RecordResponseBuilderTests` |
| 5 | Docs: create now answers the record as stored | `src/Data/Data.Core/AGENTS.md` |

The equality test covers every field type, nested objects, arrays, empty objects and arrays, `null` for `Object`, `Array` and `File`, and a number with a trailing zero (`1.50`).

`ExtendedJson.Plain`, `RecordSystemFields` and `RecordTestSchemas.OrderFields` stay: others use them. `GLOSSARY.md` and the client do not change.

## Acceptance criteria and tests

| Criterion | Proved by |
|---|---|
| 201 with the record as stored, plain JSON | handler, integration |
| Field not sent is left out; `null` stays `null` | handler, integration |
| Body equals `GET` | integration |
| Status codes, `Location`, validation, storage unchanged | existing creation, endpoint, pipeline and storage tests |
| `RecordResponseBuilder` removed | build |

## Evaluate

`dotnet test Dilcore.Platform.Api.slnf` (integration tests need Docker), `python3 tools/check-whitespace.py`, review against `.rules/evaluation.md` and `.rules/maintenance.md`.

## Open point

The description of epic DLC-83 still says responses follow the current definition. Ask before editing it.