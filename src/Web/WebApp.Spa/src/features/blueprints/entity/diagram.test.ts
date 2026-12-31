import { expect, test } from 'vitest'

import { diagramOf, hasDiagram, sentencesOf } from './diagram'
import type { Entity } from './entity'
import type { Relationship } from './relationships'

function side(more: Partial<Relationship> = {}): Relationship {
  return {
    schemaName: 'customer',
    type: 'ManyToOne',
    entityId: 'c',
    entityName: 'Customer',
    name: 'Billing customer',
    reverseName: 'Orders',
    leadsTo: null,
    ...more,
  }
}

function entity(more: Partial<Entity> = {}): Entity {
  return {
    id: 'o',
    eTag: '1',
    schemaName: 'order',
    name: 'Order',
    tags: [],
    baseOnly: false,
    fieldCount: 0,
    fields: [],
    bases: [],
    basesIncomplete: false,
    derived: [],
    derivedIncomplete: false,
    relationships: [],
    connects: [],
    ...more,
  }
}

const base = (relationships: Relationship[]) => ({
  id: 'b',
  name: 'Contact',
  fields: [],
  relationships,
})
const derived = (id: string, basedOnId: string) => ({ id, name: id, basedOnId, relationships: [] })

test.each([
  ['ManyToOne', 'belongs to one customer'],
  ['OneToMany', 'has many customers'],
  ['OneToOne', 'has one customer'],
] as const)('diagramOf_%s_SaysAShortPhrase', (type, phrase) => {
  // Act
  const { neighbors } = diagramOf(entity({ relationships: [side({ type })] }))

  // Assert
  expect(neighbors).toEqual([{ id: 'c', name: 'Customer', labels: [phrase] }])
})

test('diagramOf_Nothing_HasNoDiagram', () => {
  // Act
  const model = diagramOf(entity())

  // Assert
  expect(model).toEqual({
    current: { id: 'o', name: 'Order' },
    self: [],
    derived: [],
    neighbors: [],
  })
  expect(hasDiagram(model)).toBe(false)
})

test('diagramOf_ThroughAnEntityInBetween_ShowsTheFarSide', () => {
  // Arrange
  const through = side({
    type: 'OneToMany',
    entityId: 'op',
    entityName: 'Order product',
    leadsTo: { entityId: 'p', entityName: 'Product' },
  })

  // Act
  const { neighbors } = diagramOf(entity({ relationships: [through] }))

  // Assert
  expect(neighbors).toEqual([{ id: 'p', name: 'Product', labels: ['has many products'] }])
})

test.each([2, 3])('diagramOf_%iWithOneNeighbor_HasALineForEachWithItsName', (count) => {
  // Arrange
  const names = ['Billing customer', 'Delivery customer', 'Buyer'].slice(0, count)
  const relationships = names.map((name) => side({ schemaName: name, name }))

  // Act
  const { neighbors } = diagramOf(entity({ relationships }))

  // Assert
  expect(neighbors).toEqual([{ id: 'c', name: 'Customer', labels: names }])
})

const exchange = (name: string, leadsTo: string) =>
  side({
    schemaName: name,
    name,
    type: 'OneToMany',
    entityId: 'x',
    entityName: 'Currency exchange',
    leadsTo: { entityId: leadsTo, entityName: 'Order' },
  })

test('diagramOf_ThroughAnEntityBackToItself_ShowsTheEntityInBetween', () => {
  // Act
  const { neighbors, self } = diagramOf(
    entity({ relationships: [exchange('Buy', 'o'), exchange('Sell', 'o')] }),
  )

  // Assert
  expect(neighbors).toEqual([{ id: 'x', name: 'Currency exchange', labels: ['Buy', 'Sell'] }])
  expect(self).toEqual([])
})

test('diagramOf_BaseThroughAnEntityBackToTheBase_ShowsTheEntityInBetween', () => {
  // Arrange
  const based = entity({
    basedOn: { id: 'b', name: 'Contact' },
    bases: [base([exchange('Buy', 'b'), exchange('Sell', 'b')])],
  })

  // Act
  const { neighbors } = diagramOf(based)

  // Assert
  expect(neighbors).toEqual([{ id: 'x', name: 'Currency exchange', labels: ['Buy', 'Sell'] }])
})

// The two sides of one relationship of an entity to itself.
function pair(id: string, one: string, other: string): Relationship[] {
  const shared = { entityId: id, entityName: 'Order' }
  const many = {
    ...shared,
    schemaName: other,
    name: other,
    type: 'OneToMany' as const,
    reverseSchemaName: one,
  }

  return [side(many), side({ ...shared, schemaName: one, name: one, reverseSchemaName: other })]
}

test.each([
  [pair('o', 'Parent', 'Children'), ['Parent']],
  [
    [...pair('o', 'Parent', 'Children'), ...pair('o', 'Manager', 'Team')],
    ['Parent', 'Manager'],
  ],
  [
    [
      side({
        entityId: 'o',
        entityName: 'Order',
        type: 'OneToOne',
        schemaName: 'a',
        name: 'Next',
        reverseSchemaName: 'b',
      }),
      side({
        entityId: 'o',
        entityName: 'Order',
        type: 'OneToOne',
        schemaName: 'b',
        name: 'Previous',
        reverseSchemaName: 'a',
      }),
    ],
    ['Next'],
  ],
  [[side({ entityId: 'o', entityName: 'Order', reverseSchemaName: null })], ['Billing customer']],
])('diagramOf_ToItself_HasOneLineForEachRelationship %#', (relationships, names) => {
  // Act
  const model = diagramOf(entity({ relationships }))

  // Assert
  expect(model.self).toEqual(names)
  expect(model.neighbors).toEqual([])
  expect(hasDiagram(model)).toBe(true)
})

test('diagramOf_BaseToItself_HasOneLineToTheBase', () => {
  // Arrange
  const based = entity({
    basedOn: { id: 'b', name: 'Contact' },
    bases: [base(pair('b', 'Parent', 'Children'))],
  })

  // Act
  const { neighbors } = diagramOf(based)

  // Assert
  expect(neighbors).toEqual([{ id: 'b', name: 'Order', labels: ['belongs to one other order'] }])
})

// One side of a relationship named "manager" from one end and "reports" from the other.
const manager = (entityId: string) =>
  side({ entityId, schemaName: 'manager', name: 'Manager', reverseSchemaName: 'reports' })
const reports = (entityId: string) =>
  side({
    entityId,
    type: 'OneToMany',
    schemaName: 'reports',
    name: 'Reports',
    reverseSchemaName: 'manager',
  })

test('diagramOf_RelatedToItsBase_HasOnlyTheLineOfItsOwnSide', () => {
  // Arrange
  const based = entity({
    basedOn: { id: 'b', name: 'Contact' },
    bases: [base([reports('o')])],
    relationships: [manager('b')],
  })

  // Act
  const { neighbors, self } = diagramOf(based)

  // Assert
  expect(neighbors.map(({ id, labels }) => [id, labels.length])).toEqual([['b', 1]])
  expect(self).toEqual([])
})

test('diagramOf_BaseRelatedToItsOwnBase_HasOneLine', () => {
  // Arrange
  const further = { id: 'f', name: 'Party', fields: [], relationships: [reports('b')] }
  const based = entity({
    basedOn: { id: 'b', name: 'Contact' },
    bases: [base([manager('f')]), further],
  })

  // Act
  const { neighbors, self } = diagramOf(based)

  // Assert
  expect(neighbors.map(({ id }) => id)).toEqual(['f'])
  expect(self).toEqual([])
})

test('diagramOf_UnknownEntity_IsLeftOut', () => {
  // Act
  const model = diagramOf(entity({ relationships: [side({ entityName: null })] }))

  // Assert
  expect(model.neighbors).toEqual([])
})

test('diagramOf_Base_ShowsItAndItsRelationshipsAsNeighbors', () => {
  // Arrange
  const based = entity({ basedOn: { id: 'b', name: 'Contact' }, bases: [base([side()])] })

  // Act
  const model = diagramOf(based)

  // Assert
  expect(model.base).toEqual({ id: 'b', name: 'Contact' })
  expect(model.neighbors).toEqual([
    { id: 'c', name: 'Customer', labels: ['belongs to one customer'] },
  ])
})

test('diagramOf_BaseThatCannotBeRead_IsLeftOut', () => {
  // Act
  const model = diagramOf(entity({ basedOn: { id: 'b', name: '' } }))

  // Assert
  expect(model.base).toBeUndefined()
})

test('diagramOf_DerivedAtSeveralLevels_ShowsTheDirectOnesOnly', () => {
  // Arrange
  const all = [derived('Person', 'o'), derived('Employee', 'Person'), derived('Company', 'o')]

  // Act
  const model = diagramOf(entity({ derived: all }))

  // Assert
  expect(model.derived.map(({ name }) => name)).toEqual(['Person', 'Company'])
  expect(hasDiagram(model)).toBe(true)
})

test('sentencesOf_WithEverything_SaysWhatTheDiagramShows', () => {
  // Arrange
  const through = side({
    type: 'OneToMany',
    entityId: 'op',
    entityName: 'Order product',
    leadsTo: { entityId: 'p', entityName: 'Product' },
  })
  const all = entity({
    basedOn: { id: 'b', name: 'Contact' },
    bases: [base([side()])],
    derived: [derived('Person', 'o')],
    relationships: [through, side({ entityName: null })],
  })

  // Act
  const sentences = sentencesOf(all)

  // Assert
  expect(sentences).toEqual([
    'Based on Contact',
    'Base for Person',
    'Each order can have many products, through Order product',
    'Each contact belongs to one customer',
  ])
})
