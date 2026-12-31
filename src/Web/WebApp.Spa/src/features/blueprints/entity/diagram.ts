import type { Entity } from './entity'
import type { Relationship } from './relationships'
import { phraseOf, sentenceOf, textOf } from './relationshipSentences'

// What the diagram of one entity shows: the entity and what is directly around it.

export type Named = { id: string; name: string }

// A related entity, with the words on each of its lines.
export type Neighbor = Named & { labels: string[] }

export type DiagramModel = {
  current: Named
  // A name for each relationship of the entity directly to itself.
  self: string[]
  base?: Named
  derived: Named[]
  neighbors: Neighbor[]
}

type Side = { relationship: Relationship; subject: Named }

type Link = { target: Named; phrase: string; name: string }

// The entity's own relationships, then those of its bases.
function sidesOf(entity: Entity): Side[] {
  return [entity, ...entity.bases].flatMap((subject) =>
    subject.relationships.map((relationship) => ({ relationship, subject })),
  )
}

// Through an entity in between, the other end is what that one leads to.
function targetOf({ entityId, entityName, leadsTo }: Relationship): Named {
  return leadsTo
    ? { id: leadsTo.entityId, name: leadsTo.entityName }
    : { id: entityId, name: entityName ?? '' }
}

// An entity in between that leads back is drawn itself, as the other end would be the entity again.
function drawnTargetOf({ relationship, subject }: Side, currentId: string): Named {
  const { entityId, entityName, leadsTo } = relationship
  const leadsBack = leadsTo?.entityId === currentId || leadsTo?.entityId === subject.id

  return leadsBack ? { id: entityId, name: entityName ?? '' } : targetOf(relationship)
}

function linkOf(side: Side, currentId: string): Link {
  const { relationship, subject } = side
  const target = drawnTargetOf(side, currentId)
  const phrase = phraseOf(relationship.type, target.name, target.id === subject.id)

  return { target, phrase, name: relationship.name ?? phrase }
}

// Both sides of a relationship are at hand when it relates an entity to itself or to its own base.
function isOtherSideOf(one: Side, other: Side) {
  return (
    one.relationship.leadsTo === null &&
    other.relationship.leadsTo === null &&
    one.relationship.entityId === other.subject.id &&
    other.relationship.entityId === one.subject.id &&
    one.relationship.schemaName === other.relationship.reverseSchemaName &&
    one.relationship.reverseSchemaName === other.relationship.schemaName
  )
}

// Of the two sides of an entity's relationship to itself, "belongs to one" names the line.
// Otherwise the first does, which is the entity's own rather than a base's.
function isSpokenFor(side: Side, index: number, sides: Side[]) {
  const at = sides.findIndex((other) => isOtherSideOf(other, side))
  if (at < 0) {
    return false
  }

  const isEarlier = at < index
  if (sides[at].subject === side.subject) {
    const isPreferred = side.relationship.type === 'ManyToOne'
    const isOtherPreferred = sides[at].relationship.type === 'ManyToOne'

    return isPreferred === false && (isOtherPreferred || isEarlier)
  }

  return isEarlier
}

// One phrase for one relationship, the names for more.
function labelsOf(links: Link[]) {
  return links.length === 1 ? [links[0].phrase] : links.map(({ name }) => name)
}

// A relationship to an entity that cannot be read is only in the sentences.
function linksOf(entity: Entity) {
  const sides = sidesOf(entity).filter(({ relationship }) => relationship.entityName)

  return sides
    .filter((side, index) => isSpokenFor(side, index, sides) === false)
    .map((side) => linkOf(side, entity.id))
}

export function directDerived(entity: Entity): Named[] {
  return entity.derived
    .filter(({ basedOnId }) => basedOnId === entity.id)
    .map(({ id, name }) => ({ id, name }))
}

function byTargetOf(links: Link[]) {
  const groups = new Map<string, Link[]>()
  links.forEach((link) => {
    groups.set(link.target.id, [...(groups.get(link.target.id) ?? []), link])
  })

  return groups
}

export function diagramOf(entity: Entity): DiagramModel {
  const byTarget = byTargetOf(linksOf(entity))
  const self = byTarget.get(entity.id)
  byTarget.delete(entity.id)
  const { basedOn } = entity

  return {
    current: { id: entity.id, name: entity.name },
    self: (self ?? []).map(({ name }) => name),
    base: basedOn?.name ? { id: basedOn.id, name: basedOn.name } : undefined,
    derived: directDerived(entity),
    neighbors: [...byTarget.values()].map((links) => ({
      ...links[0].target,
      labels: labelsOf(links),
    })),
  }
}

export function hasDiagram({ self, base, derived, neighbors }: DiagramModel) {
  return Boolean(base) || self.length + derived.length + neighbors.length > 0
}

function sideText({ relationship, subject }: Side) {
  const { type, entityName, leadsTo } = relationship
  const target = targetOf(relationship)
  const text = textOf(sentenceOf(type, subject.name, target.name, target.id === subject.id))

  return leadsTo ? `${text}, through ${entityName}` : text
}

// Everything the diagram shows, in words, for where the list of sentences is out of reach.
export function sentencesOf(entity: Entity) {
  const { base, derived } = diagramOf(entity)

  return [
    ...(base ? [`Based on ${base.name}`] : []),
    ...derived.map(({ name }) => `Base for ${name}`),
    ...sidesOf(entity)
      .filter(({ relationship }) => relationship.entityName)
      .map(sideText),
  ]
}
