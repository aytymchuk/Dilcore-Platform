# DLC-94 Draw one line for every relationship in the entity diagram

Status: implemented. The owner accepted all five proposals.
Story: DLC-94, epic DLC-63. Follows DLC-73 (merged).
Mockups: artifact 3Y99h89AmgxtEEW54LEtSK: `RelMultiLines` (light), `RelMultiSelf` (dark).
Out of scope: API, BFF, sentences, diagram of the whole workspace, any diagram library.

## Baseline (ad3ca7c, after `npm ci`)
- `make check`: lint and type check pass. SPA 990 of 991; fails
  `app/loading.test.tsx > App_OpeningAPageWhoseContentIsSlow_KeepsTheLoaderUntilItIsReady`
  ("Entities could not be loaded"), also when run again. CI "Lint & Test" fails on the same commit.
  `make check` stops there, so coverage and build were not reached.
- `dotnet test tests/Web/WebApp.Bff.Tests`: 369 of 369.

## Built differently from the design below
- Several lines to one neighbor each have their own column, with the names at the same height. Nested curves
  with names at their own heights would have covered other lines in 440px.
- No lines run along a side. Neighbors with several lines take one side, in one row, and the others the other
  side. With derived entities, all of them share the row above.
- The diagram widens and scrolls sideways where the columns or the loop names need it.
- After the change: `make check` passes (SPA 1014, BFF 369, coverage 99.14 / 95.82 / 98.75 / 99.11).
  The failing baseline test had a fixture without `hasEntities`; fixed in its own commit.

## Design (all in `src/Web/WebApp.Spa/src/features/blueprints/entity`)

### Model: `diagram.ts`
- A neighbor has a list of line texts in place of one `label`. One relationship: the short phrase.
  Several: the name of each, one line each.
- `note` is replaced by `self`: one name for each relationship of the entity directly to itself.
- Such a relationship arrives as two sides that name each other (`schemaName` and `reverseSchemaName`).
  They are paired into one line. A side without the other one has its own line.
- Through an entity in between: when `leadsTo` is the entity itself, the neighbor is the entity in between.
  Otherwise it is `leadsTo`, as today.
- Base relationships go through the same rules. A base's relationship to itself stays a line to the base's box.
- `sentencesOf` does not change.

### Layout: `diagramLayout.ts`
- A line becomes an SVG path, so that it can curve as in the mockups.
- One line to a neighbor: placed as today.
- Two lines: a curve on each side, the names at the same height (the mockups).
- Three or more (no mockup): the group has its own row, centred, farther out than the single-line rows.
  Each further pair of curves lies farther out, names at their own height, and the gap between the boxes grows.
- A second group on the same side: lines to rows beyond the first run along the side, past its box.
- To itself (no mockup): loops leave the current box and return, on the right, then the left, the name
  beside each. With more than two, the box grows taller and the rows move out.
- Names are cut at their width, with the full text in the tooltip.
- Lines to different neighbors may still share the trunk from the middle, as today.

### Components
- `DiagramCanvas.tsx`: draws paths, removes the note in the box.
- `DiagramFigure.tsx`, `DiagramPopup.tsx`: no change expected. Both use the same model and layout.

### Docs
- `docs/design-system/DESIGN.md`, "Entity diagram": one line for each relationship, loops instead of the box note.
- `WebApp.Spa/AGENTS.md`: only if the files of the diagram change. No glossary change.

## Criteria and tests
| Criterion | Tests |
|---|---|
| One line for each relationship (2 and 3 with one neighbor) | `diagram.test.ts`, `diagramLayout.test.ts`, `DiagramFigure.test.tsx` |
| In between leading back: the entity in between, two lines | `diagram.test.ts`, `DiagramFigure.test.tsx` (Currency) |
| Otherwise the far side | existing `diagramOf_ThroughAnEntityInBetween_ShowsTheFarSide` |
| 1 and 2 relationships to itself: loops, no note | `diagram.test.ts`, `diagramLayout.test.ts`, `DiagramFigure.test.tsx` |
| Only line keeps the phrase; several and loops show names | `diagram.test.ts` |
| No overlap, also with 3 or more | `diagramLayout.test.ts`: no name meets another name, a box or another line, in both sizes |
| Base relationships follow the same rules | `diagram.test.ts` |
| Limit counts neighbors | see question 2 |
| Same in small and full, both themes | `DiagramFigure.test.tsx` (popup); theme tokens; screenshots in both themes |
| Long names cut, tooltip | `DiagramFigure.test.tsx` |

Tests that change: `..._TwoWithOneNeighbor_...` and `..._ToItself_...` in `diagram.test.ts` and
`DiagramFigure.test.tsx`, `layoutOf_Note_...` in `diagramLayout.test.ts`.

## Tasks
One sequential area, no subagents: model, then layout, then canvas, then docs. TDD per `.rules/testing.md`.
Then `make check`, `python3 tools/check-whitespace.py`, review against the rules, screenshots.
Branch: `claude/practical-newton-81utvx` (the session's branch, in place of `feature/...`).

## Questions (proposal in each)
1. A relationship to itself has two names, such as "Manager" and "Team members". Which is on the line?
   Proposal: the "belongs to one" side ("Manager"); for one to one, the first listed.
2. The story mentions an eight-neighbor limit. It was dropped while implementing DLC-73, and the code and
   DESIGN.md show every neighbor. Proposal: keep no limit and remove the criterion from the story.
3. No mockup for 3 or more lines, two groups on one side, or loops. Proposal: build the rules above and
   review screenshots; the other way is to draw mockups first.
4. On a derived entity, the base has two relationships through an entity in between back to the base.
   Proposal: show the entity in between, as for the entity itself.
5. The baseline fails in `loading.test.tsx`, on `main` too. Fix it first, continue with it failing, or stop?
   Proposal: fix it as a separate change first, so that DLC-94 can be checked in full.