import { listOf } from '@/shared/blueprints/listOf'

import type { Entity } from './entity'
import type { Relationship } from './relationships'
import { phraseOf, sentenceOf, textOf } from './relationshipSentences'

// What the diagram of one entity shows: the entity and what is directly around it.

export type Named = { id: string; name: string }

// A related entity, with the words on its line.
export type Neighbor = Named & { label: string }

export type DiagramModel = {
  current: Named
  // Says in the entity's own box that it is connected to itself.
  note?: string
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

function linkOf({ relationship, subject }: Side): Link {
  const target = targetOf(relationship)
  const phrase = phraseOf(relationship.type, target.name, target.id === subject.id)

  return { target, phrase, name: relationship.name ?? phrase }
}

// One phrase for one relationship, the names for more.
function labelOf(links: Link[]) {
  return links.length === 1 ? links[0].phrase : listOf(links.map(({ name }) => name))
}

// A relationship to an entity that cannot be read is only in the sentences.
function linksOf(entity: Entity) {
  return sidesOf(entity)
    .filter(({ relationship }) => relationship.entityName)
    .map(linkOf)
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
    note: self && labelOf(self),
    base: basedOn?.name ? { id: basedOn.id, name: basedOn.name } : undefined,
    derived: directDerived(entity),
    neighbors: [...byTarget.values()].map((links) => ({
      ...links[0].target,
      label: labelOf(links),
    })),
  }
}

export function hasDiagram({ note, base, derived, neighbors }: DiagramModel) {
  return Boolean(note || base) || derived.length + neighbors.length > 0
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
