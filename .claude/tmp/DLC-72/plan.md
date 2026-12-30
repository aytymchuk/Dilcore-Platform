# DLC-72 Show what an entity gets from its base

Status: planned. Waiting for answers to Q1-Q6.
Story: DLC-72, epic DLC-63. Blockers DLC-69 and DLC-70: Done.
Mockup: artifact 3Y99h89AmgxtEEW54LEtSK, `Inherited` (also `FieldRemove` and `Fields` for the popup and list).
Branch: `claude/clever-mayer-ftw704` (the session's branch, in place of `feature/...`).
Out of scope: diagram (DLC-73), half-saved changes (DLC-80), changing the base later, records and projections.

## Baseline (01994db)
- `dotnet test Dilcore.Platform.Api.slnf`: passes, integration 209/209.
- `make check` (after `npm ci`): passes, SPA 863, BFF 346, coverage 99 / 95.3 / 98.56 / 99.
- Not run: `WebApi.Client` tests and `Tenancy.Contracts.Tests` (not in the filter).

## From the mockup
- Header: "Based on Contact" link under the description.
- Own fields first, then inherited, in one list. Inherited rows have a "From Contact" tag, no move and no Edit.
- An inherited group can be opened. It has no "Add field to ...".
- Below the list: "Fields from Contact are changed on Contact."

## Design

### API (`src/Blueprints`)
- Merge: a pure chain walk in `Blueprints.Domain` (visited ids, nearest first). `Actors` cannot reference `Core`, and DLC-20/DLC-22 reuse it.
- `fields` and `references` stay own only, so `PUT` cannot copy inherited fields onto the entity.
- `EntityDefinitionDto` gains:
  - `bases: [{ entityId, entityName, fields, references }]`, nearest first
  - `basesIncomplete: bool`
  - `derived: [{ entityId, entityName }]`, all levels
- A behavior fills them for get-one, update, add relationship and edit relationship. Not for the list.
- Each base is described as itself (names of its relationships), then listed.
- Clashes, top-level names, case-insensitive, newly added fields only:
  - a name inherited from a base, on create and update
  - a name used by any entity based on this one, on update; the message names that entity
  - a generated name is checked like a typed one and is not numbered around it
  - error path `fields[n].schemaName`
- The taken names go into the grain command, because the grain generates blank schema names.
- `UpdateEntityDefinitionCommand` joins the model lock, so that a base and a derived entity cannot both take a name. `PUT` can then answer 409.

### BFF
- Pass `bases`, `basesIncomplete` and `derived` through, with BFF response models.
- Take the base name from `bases`. Drop the second base request, so an unreadable base no longer fails the page.
- `entity-bases` keeps its own field count (no change).

### SPA
- Header: "Based on X" link; list of entities based on this one.
- Fields: inherited rows after own ones, outside the draft, save payload and move logic. Search, count, long-list threshold and empty state include them.
- Relationships: inherited rows with "From X" and no Edit.
- Field popup: message at the name for an inherited name, typed or generated.
- Remove confirmation: names the entities that lose the field.
- Note when `basesIncomplete`.

### Docs
`src/Blueprints/README.md`, `src/Web/README.md`, affected `AGENTS.md`, `GLOSSARY.md` (base entity), `docs/design-system/DESIGN.md` (inherited rows), `.cursor/skills/blueprint-agent/`.

## Criteria and tests
| Criterion | Tests |
|---|---|
| Page says what it is based on, with a link | `EntityPage.test.tsx` |
| Inherited rows marked, not editable or movable | `FieldsSection.test.tsx`, `RelationshipsSection.test.tsx` |
| "... are changed on X" link | `FieldsSection.test.tsx` |
| Several levels; own first, nearest first; loop | Domain merge tests, Core behavior tests, integration, component tests for one and three levels |
| Taken inherited name: message and API refusal | `fieldNames.test.ts`, `FieldsSection.test.tsx`, grain tests, integration |
| New base field clashing with a derived one, entity named | Core, grain, integration |
| Base page lists derived; removal says who loses it | Core, `BffEntityTests`, `EntityPage.test.tsx`, `FieldsSection.test.tsx` |
| Base cannot be loaded | Core, integration (corrupt `extendsEntityId`), `BffEntityTests`, `EntityPage.test.tsx` |
| Update under the lock | `SerializeModelChangesBehaviorTests`, integration |

## Tasks and waves
- A (.NET API): Domain merge, Core behaviors, grain rule, DTOs, tests.
- B (BFF, after A): models, mapping, tests.
- C (SPA): header, lists, popup, confirmation, tests.
- D (docs, last).

Waves: contract first, then A and C, then B, then D, evaluation and review.

## Questions (proposal in each)
1. Relationship clashes: the story rejects only field names. Proposal: fields only.
2. Which base relationships are shown: proposal: all of them, also ones others added towards the base. The sentence names the base ("Each contact belongs to one company"), because the connection is defined on it.
3. No mockup for the list on a base page. Proposal: one line in the header, "Base of Person and Supplier", all levels, each a link.
4. Removing a relationship from a base: should it also name who loses it? Proposal: yes, same list as for fields.
5. Base cannot be read: proposal: the page shows "Some fields and relationships from a base are missing." Saving is allowed when a base no longer exists, and checked against what exists. A storage failure fails the save.
6. Data that already clashes: proposal: show both rows and block only new additions.

## Smaller choices (change if wrong)
- One "changed on" line per base that has fields, under each list.
- Inherited rows have no button at all, as in the mockup.
- Retired names of a base are not blocked on derived entities.

## Risks
- Every get-one now walks the chain and the descendants (one query per level or per entity; `extendsEntityId` is indexed).
- The projections guide with `EntityCatalog` was not found: not in the repo, and the site has no Confluence.