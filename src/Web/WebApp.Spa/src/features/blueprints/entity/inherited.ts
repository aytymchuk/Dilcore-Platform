import { listOf } from '@/shared/blueprints/listOf'

import type { Entity } from './entity'
import { type DraftField, fromSaved } from './fieldDraft'
import type { FieldName } from './fieldNames'
import { isTakenName } from './relationshipNames'

// What an entity gets from its bases, and what the entities based on it get from it. Inherited
// fields and relationships are shown, and are never part of the draft or of what is sent.

export type Base = Entity['bases'][number]

// A base or a derived entity, as far as the names of its relationships go.
export type Holder = {
  id: string
  name: string
  relationships: { name?: string | null; schemaName: string }[]
}

export type InheritedField = { field: DraftField; from: string }

// The top-level fields of the bases, the nearest base first. The base is part of every key.
export function inheritedFields(bases: Base[]): InheritedField[] {
  return bases.flatMap(({ id, name, fields }) =>
    fromSaved(fields, '', `base:${id}`).map((field) => ({ field, from: name })),
  )
}

export function inheritedNames(fields: DraftField[]): [string, FieldName][] {
  return fields.flatMap(({ key, saved, fields: below }) => [
    [key, { shown: saved ?? null, sent: saved }] as [string, FieldName],
    ...inheritedNames(below),
  ])
}

// The API refuses a new field with the schema name of a field of a base.
export function inheritedNameError(schemaName: string, bases: Base[]) {
  const sought = schemaName.toLowerCase()
  const base = bases.find(({ fields }) =>
    fields.some((field) => field.schemaName.toLowerCase() === sought),
  )

  return base ? `"${base.name}" already has a field with this schema name.` : undefined
}

// The entities whose relationship names this one cannot use.
export function alongChain({ bases, derived }: Pick<Entity, 'bases' | 'derived'>): Holder[] {
  return [...bases, ...derived]
}

// Whether a relationship name of the entity counts for the other one: itself, a base or a derived entity.
export function sharesChain(entity: Pick<Entity, 'id' | 'bases' | 'derived'>, otherId: string) {
  return [entity, ...alongChain(entity)].some(({ id }) => id === otherId)
}

// The names that the relationships of these entities use.
export function inheritedRelationshipNames(bases: Holder[]) {
  return bases.flatMap(({ relationships }) => relationships.flatMap(({ name }) => name ?? []))
}

// The holders without one side of a relationship, for the entities of a chain that are connected.
export function withoutSide(holders: Holder[], baseId: string, schemaName?: string | null) {
  return holders.map((holder) =>
    holder.id === baseId
      ? {
          ...holder,
          relationships: holder.relationships.filter((side) => side.schemaName !== schemaName),
        }
      : holder,
  )
}

// The schema names of the relationships of an entity and of those along its chain.
export function relationshipSchemaNames({
  relationships,
  bases,
  derived,
}: Pick<Entity, 'relationships' | 'bases' | 'derived'>) {
  const holders = [{ relationships }, ...bases, ...derived]

  return holders.flatMap((holder) => holder.relationships.map(({ schemaName }) => schemaName))
}

// The schema names that a new side cannot have, in small letters: relationships and fields share them.
export function takenSchemaNames(entity: Entity) {
  const fields = [entity, ...entity.bases].flatMap((holder) => holder.fields)
  const names = [
    ...relationshipSchemaNames(entity),
    ...fields.map(({ schemaName }) => schemaName),
    // A path below the top has a dot, and no schema name has one.
    ...(entity.retiredFieldPaths ?? []),
  ]

  return names.map((name) => name.toLowerCase())
}

// The API refuses a relationship name that a base or a derived entity uses, ignoring case and surrounding spaces.
export function inheritedRelationshipError(name: string, bases: Holder[]) {
  const base = bases.find((one) => isTakenName(name, inheritedRelationshipNames([one])))

  return base ? `"${base.name}" already has a relationship with this name.` : undefined
}

// Added to a removal's question: who else loses what is removed. Nothing when nobody does.
export function alsoLose(
  { name, derived }: { name: string; derived: { name: string }[] },
  what = 'it too',
) {
  if (derived.length === 0) {
    return ''
  }

  const names = listOf(derived.map((entity) => entity.name))
  const [are, lose] = derived.length === 1 ? ['is', 'loses'] : ['are', 'lose']

  return ` ${names} ${are} based on ${name} and ${lose} ${what}.`
}
