# DLC-70 Connect entities with relationships

Mockups: artifact 3Y99h89AmgxtEEW54LEtSK (Relationships, RelAdd, RelNames, RelSelf, RelEdit, RelRemove, phone and dark).
Branch: `claude/focused-maxwell-nvi0mp`. Out of scope: many-to-many (DLC-71), inherited marks (DLC-72), diagram (DLC-73), DLC-80.

## Decided by the owner
- Plurals: npm `pluralize` (with `@types/pluralize`).
- New API error codes, including which side's name is taken.
- Removal also needs the "I understand that this cannot be undone" tick box (DESIGN.md rule 10).
- DLC-70 goes ahead without DLC-80.

## Proposed (approve or change)
1. Self-relationship offers two sentences, not three: "belongs to one other" and "has one other". "Can have many others" is the first one read from the other end.
2. Self one-to-one titles: "What do you call the first person?" / "What do you call the other person?". Many-to-one uses the mockup's titles.
3. Suggested names: the other entity's name, plural where that side sees many ("Customer" / "Orders"), numbered if taken. Both marked "Suggested" until changed, or visited and left.
4. Already connected: this side's Name starts empty. Several existing names are joined with "and".
5. Schema names: generated from the name and sent as shown. A retired one gets its own code and is shown at the schema name field.
6. Entity names in sentences: lower case unless a word has further capitals (VAT, iPhone); "an" before a vowel.
7. Picker: built in the entity slice from the existing Popover and Input, no new shared component. All entities (BFF `entities/bases`), base-only included.
8. Empty state: "Connect Order to other entities" / "Relationships let people see connected records together." / "Add relationship". View-only: no button, no Edit.
9. Toasts: "Relationship added", "Relationship saved", "Relationship removed", with matching "Could not ..." titles.
10. Popups keep the standard 520px width. API 50-limit text says "relationships", not "references".

## Criteria and tests
| Criterion | Tests |
|---|---|
| Sentences map to ManyToOne/OneToMany/OneToOne, both directions, plurals, self | `relationshipSentences.test.ts` |
| List rows, related entity link, empty, view-only | `RelationshipsSection.test.tsx` |
| Add in two steps, search, self, second relationship, suggested, schema names, taken name, failed save, field draft kept | `AddRelationship.test.tsx` |
| Rename from either side, rule shown read-only | `EditRelationship.test.tsx` |
| Remove: texts, tick box, reload | `RemoveRelationship.test.tsx` |
| Phone and both themes | same files |
| Distinct codes for taken (this/related), busy, retired schema name | Actors, Core, integration tests |
| BFF add, change, remove; relationships in GetEntity; codes pass through | `BffRelationshipTests`, `BffOperation.All` |

## Tasks
- A (.NET API): codes `RELATIONSHIP_NAME_TAKEN`, `RELATED_RELATIONSHIP_NAME_TAKEN`, `RELATIONSHIP_SCHEMA_NAME_RETIRED`, `MODEL_BUSY`. Stale eTag stays `CONFLICT`. Owns `src/Blueprints`, `src/Common/FluentResults`, their tests and docs.
- B (BFF, after A): `Relationships` on the entity answer; POST/PUT/DELETE `.../entities/{id}/relationships[/{schemaName}]`; `CodesWithApiText`. Owns `src/Web/WebApp.Bff`, its tests, `src/Web/README.md`.
- C (SPA, parallel with A and B): sentences, list, add, edit, remove; busy no longer reads as stale. Owns `src/Web/WebApp.Spa`.

Waves: 1 = A and C, 2 = B. Then evaluation and review.

## Baseline
`dotnet test Dilcore.Platform.Api.slnf`, `make check` and the whitespace check pass (SPA 683, BFF 292, integration 199).

## Contract (settled)
Approved by the owner on 2026-12-30.

Entity answer (GET and PUT entity, POST and PUT relationship) gains `relationships`:
`[{ schemaName, type: "ManyToOne"|"OneToMany"|"OneToOne", entityId, entityName|null, name|null, description|null, reverseSchemaName|null, reverseName|null, reverseDescription|null }]`
`type` reads from this entity. `name` is what this entity calls it, `reverseName` what the other one does.

- `POST /bff/workspaces/{workspace}/entities/{id}/relationships` body `{ type, entityId, schemaName, name, description, reverseSchemaName, reverseName, reverseDescription }`, answers the entity.
- `PUT .../relationships/{schemaName}` body `{ eTag, name, description, reverseName, reverseDescription }`, answers the entity.
- `DELETE .../relationships/{schemaName}` answers `{ schemaName }`.

Error codes (`errorCode`):
- 409 `RELATIONSHIP_NAME_TAKEN`, `RELATED_RELATIONSHIP_NAME_TAKEN`, `MODEL_BUSY`; stale eTag stays `CONFLICT`
- 400 `RELATIONSHIP_SCHEMA_NAME_RETIRED`, `RELATED_RELATIONSHIP_SCHEMA_NAME_RETIRED`
"Related" means the reverse side (`reverseName`, `reverseSchemaName`).