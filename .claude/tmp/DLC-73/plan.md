# DLC-73 Show an entity and its neighbors in a simple diagram

Status: implemented. The owner accepted all six proposals.
Story: DLC-73, epic DLC-63. Blockers DLC-70 and DLC-72: merged.
Mockups: artifact 3Y99h89AmgxtEEW54LEtSK: `Relationships`, `RelationshipsDark`, `RelParent`, `RelParentMany`,
`RelChild`, `RelDiagramFull`, `PhoneRelationships`.
Out of scope: diagram of the whole workspace, editing in the diagram, any diagram library.

## Baseline (3dcfb54)
- `make check` (after `npm ci`): passes, SPA 912, BFF 351, coverage 99.06 / 95.5 / 98.61 / 99.02.
- `dotnet test Dilcore.Platform.Api.slnf`: passes, integration 231/231.

## From the mockups
- Small diagram: framed figure, "What X is connected to. Press a box to look at it.", "Full screen" button, 440px wide.
- Current entity: highlighted box. Neighbors: 132x44 boxes. Full screen: 148x44 boxes, 980px canvas, 6 per row.
- Base: top, dashed, "based on". Derived: below, dashed, one "base for" label, rows of 2 (small) or 6 (full).
- Relationships list: "Base for X" rows before the relationship rows. "Based on X" stays in the page header.
- Phone: list only.

## Where the story and the code or mockups disagree
- The API returns `derived` at every level, without saying which are direct. The story needs direct ones only.
- The story puts the diagram below the sentences. The mockups put it to the right at 1280px.
- `docs/design-system/DESIGN.md` rule 12 and its checklist forbid diagrams (the story asks to change this).

## Design

### API and BFF
- `DerivedDefinition` (Domain) and `DerivedEntityDto` gain `BasedOnEntityId`, set in `DescribeInheritanceBehavior`.
- BFF `DerivedEntity` passes it on as `basedOnId`; the SPA `derivedSchema` reads it.
- A direct one is `basedOnId == entity.id`. The header and removal texts keep using all levels.
- No new endpoint: the popup reuses `getEntity` for the pressed entity.

### SPA (`features/blueprints/entity`)
- `diagram.ts` (pure): builds the model from `Entity`: current, base, direct derived, neighbors, self note.
  - Neighbors come from own and base relationships. Through an entity in between, `leadsTo` is the neighbor.
  - Grouped by neighbor id. Unreadable entities and bases are left out (the list already says so).
- `diagramLayout.ts` (pure): model and size in, box, line and label positions out.
- `Diagram.tsx`: SVG lines, HTML boxes and labels, cut text with the full name in a tooltip.
- `DiagramFigure.tsx`: caption and "Full screen", hidden below 768px with `useIsWide`.
- `DiagramPopup.tsx`: `DialogContent` over the whole screen, its own "shown id", loaded with `QueryState`.
- When `derivedIncomplete`, the section says that some entities based on this one could not be loaded.
- `BaseForRows.tsx`, and `RelationshipsSection.tsx` shows rows and diagram for a base or derived entity
  without relationships (today it shows the first step only).

### Layout rules (beyond the mockups)
- Phrases: "belongs to one x", "has many xs", "has one x". Reuse `lowerName` and `pluralName`.
- Related neighbors sit in rows of 2 (small) above and below the current box; all above when there are derived.
- With more than 3 neighbors, lines run as elbows from a central trunk, the phrase beside each box.
- Both diagrams show every related neighbor. The owner changed this on implementation: the story's limit of eight
  and its "how many more" line are dropped.

### Docs
DESIGN.md (rule 12, checklist, a short diagram section), `src/Web/README.md`, `WebApp.Spa/AGENTS.md`,
`src/Blueprints/README.md` (`derived` shape). No glossary change expected.

## Criteria and tests
| Criterion | Tests |
|---|---|
| Sentences first, diagram below, caption | `RelationshipsSection.test.tsx` |
| Current entity and direct neighbors | `diagram.test.ts`, `Diagram.test.tsx` |
| Base above, dashed "based on"; base relationships as neighbors | `diagram.test.ts`, `Diagram.test.tsx` |
| Direct derived below, "base for", all of them, wrapped | `diagramLayout.test.ts`, `Diagram.test.tsx` (1, several, more than 8) |
| "Base for X" rows; "Based on X" in header | `RelationshipsSection.test.tsx`, `EntityPage.test.tsx` |
| Diagram with a base or derived only; none with nothing | `RelationshipsSection.test.tsx` |
| Far side of many to many; short phrases, no symbols | `diagram.test.ts` |
| Two relationships, one line; self note | `diagram.test.ts`, `Diagram.test.tsx` |
| Press a neighbor, Back returns | `EntityPage.test.tsx` |
| Every neighbor shown, also 30 and more | `diagram.test.ts`, `Diagram.test.tsx` |
| Full screen: all, scroll, close, Escape, focus in and back, press a box | `DiagramPopup.test.tsx` |
| Screen readers; nothing can be changed | `Diagram.test.tsx` |
| Below 768px only sentences | `RelationshipsSection.test.tsx` |
| Both themes, long names | theme tokens only; `Diagram.test.tsx`; screenshots in both themes |
| Direct derived known to the app | `DescribeInheritanceBehaviorTests`, `EntityInheritanceEndpointTests`, `BffEntityTests` |
| Derived could not be loaded | `RelationshipsSection.test.tsx` |

## Tasks and waves
| Task | Files | Needs |
|---|---|---|
| A: API and BFF `basedOnId` | Domain, Contracts, Core behavior, BFF, their tests | none |
| B: model and layout | `diagram.ts`, `diagramLayout.ts`, tests | contract of A |
| C: components and section | new `.tsx`, `entity.ts`, `RelationshipsSection.tsx`, tests | B |
| D: docs | files under Docs | C |

Waves: A and B together, then C, then D, evaluation and review.
Branch: `claude/laughing-knuth-nf5rpz` (the session's branch, in place of `feature/...`), with `main` merged in.

## Questions (proposal in each)
1. Diagram below (story) or beside (mockup)? Proposal: below, as written.
2. Label of one line for two relationships: proposal: their names, "Billing customer and Delivery customer".
3. Self note: proposal: the phrase inside the box, "has many other people"; with two, their names.
4. Screen readers in the popup, where there are no sentences: proposal: small diagram is hidden and not in the
   tab order; popup boxes can be reached by keyboard, with the shown entity's sentences as hidden text.
5. The header already says "Base of A and B" (all levels). Keep it beside the new "Base for" rows?
   Proposal: keep.
6. Are the layout rules above acceptable where there is no mockup (more than 3 neighbors, neighbors together
   with derived)?

## Smaller choices (change if wrong)
- A base or derived entity that is also a related neighbor has two boxes, one per line.
- Closing the popup leaves the page on the entity it was on, whatever was looked at.
- "Based on" shows the direct base only; bases further up are not drawn.