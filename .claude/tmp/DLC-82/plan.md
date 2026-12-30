# DLC-82 Search and filter the entities of a workspace

Status: planned, waiting for answers to the questions below.
Story: DLC-82, epic DLC-63. Blocker DLC-67: Done.
Mockups: artifact 3Y99h89AmgxtEEW54LEtSK, `Main`, `PhoneList`, `Member`. None for "no result": `docs/design-system/DESIGN.md`, Empty pages.
Branch: `claude/serene-allen-j34680` (the session's branch, in place of `feature/...`).
Out of scope: half-saved changes (DLC-80), deletion races (DLC-81), diagram (DLC-73).

## Baseline (3dcfb54)
- `dotnet test Dilcore.Platform.Api.slnf`: passes, integration 231/231.
- `make check` (after `npm ci`): lint, SPA 912, BFF 351, coverage 99.06 / 95.5 / 98.61 / 99.02 and build pass.
- Its whitespace step failed only on this file's final newline, since removed.

## Design

### API (`src/Blueprints`, `src/WebApi.Client`)
- `search` matches display name, description and schema name, ignoring case, as typed text (escaped).
- Paged list: sorted by display name, then id, with the `en`/secondary collation, and skip/limit in the database
  (today the whole result is read and skipped in memory). Use `GetListAsync(filter, FindOptions)`; check in a test
  that deleted entities stay out. New index on display name and id with the same collation.
- New `GET /blueprints/entity-definitions/tags`: the distinct tags of the workspace, sorted. Open to every member.
  New method on `IBlueprintsClient`.
- The list fills `Derived` (name and id) for each item, read with one query per level for the whole page.
  A failed read sets `DerivedIncomplete` and does not fail the list.

### BFF
- `GET /entities?page&search&tag&tag&baseOnly=true`. `tag` repeats; the API takes them comma-separated (tags cannot
  hold a comma). `baseOnly` off means no filter.
- Rows gain `baseFor: string[]`.
- The answer gains `hasEntities`. It is asked without filters only when a filtered result is empty.
- `GET /bff/workspaces/{workspace}/entity-tags`.

### SPA (`features/blueprints/entities`)
- The address holds `page`, `search`, `tag` (repeated) and `baseOnly`. A change of search or filter drops `page`.
  Typing replaces the history entry after a short pause; a tag or "Base only" adds one.
- `Pager` and the past-the-last-page redirect keep the filters.
- Search box, Tags menu (checkable items, new `DropdownMenuCheckboxItem`) and "Base only" toggle (`aria-pressed`),
  44px high and 16px text on a phone. No Tags button when the workspace has no tag.
- The controls stay mounted, with focus, while a new result loads: the previous result is kept, never across
  workspaces.
- Row: "Base for Person and Company".
- No result: `NoMatch`, extended for filters. No controls when the workspace has no entity.
- `refreshEntities` also drops the tags.

### Docs
`src/Blueprints/README.md`, `src/Web/README.md`, affected `AGENTS.md`, `.cursor/skills/blueprint-agent/`,
`DESIGN.md` if the no-result wording changes. No new glossary term.

## Criteria and tests
| Criterion | Tests |
|---|---|
| Search by name, description, schema name | Store filter tests, integration (each, mixed case, regex characters) |
| Filters for tags and "Base only" | Integration, `BffEntityTests`, `EntityList.test.tsx` |
| In the address with the page; change goes to page 1 | `pageSearch.test.ts`, `EntityList.test.tsx` (load from address, change, pager) |
| No result says so and clears | `EntityList.test.tsx` (search, filters, both) |
| Hidden without any entity | `EntityList.test.tsx`, also with filters in the address; `BffEntityTests` |
| Base says who is based on it | Core behavior tests, integration (two levels), `BffEntityTests`, component |
| Fixed order | Integration: equal names across pages, no repeat or miss |
| Phone, both themes, view-only | Component tests at 390px and view-only; screenshots light and dark |
| Tags of the workspace | Core, integration (other workspace and deleted entities not listed), client, BFF |

## Tasks and waves
- A (.NET API): contract, search, order, tags, derived, client, tests.
- B (BFF, after A): query, mapping, tags endpoint, tests.
- C (SPA, after the BFF contract below): controls, address, rows, no result, tests.
- D (docs, last).

Waves: A and C, then B, then D, then evaluation and review.

## BFF contract
- List: `{ items: [{ ...today, baseFor: string[] }], totalCount, pageSize, hasEntities }`.
- Tags: `{ tags: string[] }`.

## Questions (proposal in each)
1. Order: the mockup's rows are not alphabetical. Proposal: by name A to Z.
2. "Base for": proposal: every level, as the entity page already does ("Base of ...").
3. Several tags: proposal: entities with any of them (what the API does today).
4. No result with filters only, or with search and filters. Proposal: "Nothing matches these filters" /
   "Nothing matches “term”", with "Remove a filter or search for another word." and one button "Clear all".
   Search alone keeps today's texts.
5. `PhoneList` also has no intro, "Create" and no tags in rows, unlike the screen built in DLC-67.
   Proposal: add only search and filters.

## Smaller choices (change if wrong)
- A base that also has relationships shows both lines.
- The Tags button shows the number chosen: "Tags (2)".
- The count under the list counts the filtered result.

## Risks
- Kept previous data must not cross workspaces.
- The list now reads descendants for up to 20 rows; `ListBases` calls the same API list and pays it too.