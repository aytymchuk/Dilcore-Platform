# DLC-90: Name relationships with Id and block name clashes

Story: https://dilcore.atlassian.net/browse/DLC-90 (epic DLC-83, blocks DLC-21, no blockers, no comments, no mockups).

## Decisions (answered by Arsen)

- **D1** A schema name that is not typed comes from the related entity's schema name, on each side: `customerId`, `orderIds`, then `customer2Id`. The relationship name no longer affects it, so "Billing address" to Address gives `addressId`.
- **D2** The suffix always matches the cardinality: `Id` for one, `Ids` for many. A typed wrong suffix is replaced (`orderIds` for one gives `orderId`, `customerId` for many gives `customerIds`).
- **D3** A new field with a generated name that a relationship holds is numbered (`customerId2`). Field against field along the chain stays a refusal.

## Acceptance criteria and tests

| AC | Rule | Tests |
|---|---|---|
| 1 | camelCase, `Id` for one (OneToOne, ManyToOne), `Ids` for many (OneToMany), both sides | Domain: suffix helper. Actors: every type, both sides, self-relationship |
| 2 | Typed name without suffix gets it | Actors: typed with and without; maximum length 64 |
| 3 | Generated from the related entity (D1), number before suffix | Actors: second and third relationship, long names |
| 4 | Fields and relationships share one namespace, chain and removed names included | Actors and Core: field against relationship and reverse; own, base, derived; active and removed |
| 5 | Checked on final name: create, update, add relationship | Actors: create with both in one request, update, add (own side and related side); saga create with a base |
| 6 | Generated clash is numbered, typed clash is a validation error | Actors: both cases, both sides. Integration: HTTP 400 at the right input |
| 7 | Existing relationships keep names; clashing definitions stay savable | Actors: load and save unchanged, unsuffixed side edited and removed |

Behaviour change: a typed schema name that another relationship of the same entity has is numbered today. It becomes a validation error. Existing tests that expect the number change with it.

## Design

- **Domain**: one helper for the suffix by `EntityReferenceType`: add or replace it, number before it, stay within 64.
- **Actors.Abstractions**: `ReferenceChain` gets the field names of the chain (active and removed). `TakenFieldName` (or a sibling record) also carries relationship schema names of the chain, active and removed. New `[Id]` members only.
- **Core**: `ReferenceChainReader` and `TakenFieldNamesReader` fill them from the family.
- **Actors**:
  - `EntityReferenceSchemaNameExtensions`: drop the source-and-target combination (`orderCustomer`); the base is the related entity's schema name. Keep any trailing digits of that name out, as `CompactSchemaName` does today.
  - `ReferenceSidePlanner`: suffix first, then check the final name against own sides, own retired sides, own fields and retired top-level fields, and the chain. Typed: refuse. Generated: number.
  - `ReferencePlanContext`: carries fields and retired field paths (state, DTO, and the new entity in `RelationshipCreatePlanner`).
  - `ChainOfCreatedReverse`: add the new entity's fields when the target is one of its bases.
  - Field side (`ValidateUpdatedFields`, `ValidateCreateFields`, `FieldLevel.Suggest`): new top-level fields only, against own and chain relationship names.
  - Saga apply and restore steps keep names as planned. No rename.
- **BFF**: passes schema names through already. No change expected; tests confirm.
- **SPA**:
  - `shared/blueprints/schemaName.ts`: suffix rule, mirroring Domain.
  - `newSides.ts` and `useManySides.ts`: preview from the related entity's schema name (read by `useRelatedNames`; from `useBetween` for the entity in between) with suffix by type. The preview no longer follows the relationship name, and the "cannot make one from this name" case goes away for sides. Send a schema name only when the person typed it, so the API numbers generated ones.
  - `fieldNames.ts`, `useFieldForm.ts`, `inherited.ts`: relationship names count as taken for fields.
  - `relationships.ts` `refusalFields`: add `SCHEMA_NAME_TAKEN` and `RELATED_SCHEMA_NAME_TAKEN`.

## Tasks

| Wave | Task | Owns | Depends on |
|---|---|---|---|
| 1 | T1 Suffix helper | Blueprints.Domain and its tests | none |
| 1 | T2 Chain and taken-name contracts, readers | Actors.Abstractions, Core, their tests | none |
| 2 | T3 Relationship naming in planners | Blueprints.Actors (reference files) and tests | T1, T2 |
| 3 | T4 Field-side checks and numbering | Blueprints.Actors (field files) and tests | T2, T3 |
| 3 | T5 App preview and errors | WebApp.Spa (and BFF tests) | T3 contract |
| 4 | T6 Integration tests, docs | WebApi.IntegrationTests, `GLOSSARY.md` (Schema name, Base), AGENTS.md of Domain, Actors, Core, WebApp.Spa | T3 to T5 |

Start each task with a failing test (`.rules/testing.md`).

## Evaluation

`dotnet build` and `dotnet test Dilcore.Platform.Api.slnf` (integration tests need Docker), `make check`, `python3 tools/check-whitespace.py`, review against `.rules/evaluation.md` and `.rules/maintenance.md`.

Branch: `claude/elegant-rubin-y7uk82` (set for this session, in place of the skill's `feature/...`).

## Baseline (before any edit)

- `dotnet test Dilcore.Platform.Api.slnf`: exit 0, no failures. **`WebApi.IntegrationTests`: all 280 skipped** (no Docker daemon here). `Data.Store.Tests`: 16 skipped.
- `make check`: exit 0.

Before T6 the Docker daemon has to run, else the integration suite counts as blocked.