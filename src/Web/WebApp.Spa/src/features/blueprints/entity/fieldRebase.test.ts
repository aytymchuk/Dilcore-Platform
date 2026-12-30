import { expect, test } from 'vitest'

import { diffFields } from './fieldChanges'
import {
  addField,
  type DraftField,
  findField,
  fromSaved,
  moveField,
  removeField,
  updateField,
} from './fieldDraft'
import { rebaseFields } from './fieldRebase'
import { newDraftField, savedField, savedFields } from './fieldSamples'

const base = fromSaved(savedFields)
const names = (list: DraftField[]) => list.map((field) => field.name)
const theirs = (change: (fields: DraftField[]) => DraftField[]) => change(fromSaved(savedFields))

test('RebaseFields_TheirAddition_Stays', () => {
  // Arrange
  const latest = fromSaved([...savedFields, savedField('Theirs')])
  const mine = updateField(base, 'saved:total', { name: 'Sum' })

  // Act
  const { fields, dropped } = rebaseFields(base, mine, latest)

  // Assert
  expect(names(fields)).toEqual(['Number', 'Sum', 'Delivery', 'Theirs'])
  expect(dropped).toEqual([])
})

test('RebaseFields_BothChangedAField_MineWinsAndTheRestIsTheirs', () => {
  // Arrange
  const latest = theirs((fields) =>
    updateField(fields, 'saved:number', { name: 'Reference', description: 'Theirs' }),
  )
  const mine = updateField(base, 'saved:number', { name: 'Order number' })

  // Act
  const { fields } = rebaseFields(base, mine, latest)

  // Assert
  expect(fields[0]).toMatchObject({ name: 'Order number', description: 'Theirs' })
})

test('RebaseFields_TheyRemovedAFieldIChanged_DropsItAndSaysSo', () => {
  // Arrange
  const latest = theirs((fields) => removeField(fields, 'saved:total'))
  const mine = updateField(base, 'saved:total', { description: 'Without tax' })

  // Act
  const { fields, dropped } = rebaseFields(base, mine, latest)

  // Assert
  expect(names(fields)).toEqual(['Number', 'Delivery'])
  expect(dropped).toEqual(['Total'])
})

test('RebaseFields_TheyRemovedAGroupIAddedTo_DropsTheGroupAndSaysSo', () => {
  // Arrange
  const latest = theirs((fields) => removeField(fields, 'saved:delivery'))
  const mine = addField(base, 'saved:delivery', newDraftField('Zip'))

  // Act & Assert
  expect(rebaseFields(base, mine, latest).dropped).toEqual(['Delivery'])
})

test('RebaseFields_TheyRemovedAFieldIDidNotChange_DropsItQuietly', () => {
  // Arrange
  const latest = theirs((fields) => removeField(fields, 'saved:total'))

  // Act
  const { fields, dropped } = rebaseFields(base, base, latest)

  // Assert
  expect(names(fields)).toEqual(['Number', 'Delivery'])
  expect(dropped).toEqual([])
})

test('RebaseFields_MyRemovalAndMyAdditions_AreApplied', () => {
  // Arrange
  const removed = removeField(base, 'saved:total')
  const nested = addField(removed, 'saved:delivery', newDraftField('Zip'))
  const mine = [newDraftField('First'), ...nested]
  const latest = fromSaved([...savedFields, savedField('Theirs')])

  // Act
  const { fields } = rebaseFields(base, mine, latest)

  // Assert
  expect(names(fields)).toEqual(['First', 'Number', 'Delivery', 'Theirs'])
  expect(names(findField(fields, 'saved:delivery')!.field.fields)).toEqual([
    'Street',
    'City',
    'Zip',
  ])
})

test('RebaseFields_MyNewFieldAfterAnother_StaysAfterIt', () => {
  // Arrange
  const mine = [base[0], newDraftField('Second'), base[1], base[2]]

  // Act
  const { fields } = rebaseFields(base, mine, fromSaved(savedFields))

  // Assert
  expect(names(fields)).toEqual(['Number', 'Second', 'Total', 'Delivery'])
})

test('RebaseFields_MyOrder_IsKeptAroundTheirAddition', () => {
  // Arrange
  const mine = moveField(base, 'saved:total', -1)
  const latest = fromSaved([savedFields[0], savedField('Theirs'), ...savedFields.slice(1)])

  // Act
  const { fields } = rebaseFields(base, mine, latest)

  // Assert
  expect(names(fields)).toEqual(['Total', 'Theirs', 'Number', 'Delivery'])
  expect(diffFields(latest, fields).status.get('saved:total')).toBe('changed')
})

test('RebaseFields_ITouchedNoOrder_TakesTheirs', () => {
  // Arrange
  const latest = theirs((fields) => moveField(fields, 'saved:total', -1))
  const mine = updateField(base, 'saved:number', { name: 'Reference' })

  // Act & Assert
  expect(names(rebaseFields(base, mine, latest).fields)).toEqual(['Total', 'Reference', 'Delivery'])
})

test('RebaseFields_MyNewFieldsThatTheyHave_AreNotAddedTwice', () => {
  // Arrange: my save reached the server, which named the new fields.
  const group = newDraftField('Extra', { type: 'Object', fields: [newDraftField('Zip')] })
  const nested = addField(base, 'saved:delivery', newDraftField('Floor'))
  const mine = [...nested, group, newDraftField('Last')]
  const latest = fromSaved([
    savedFields[0],
    savedFields[1],
    { ...savedFields[2], fields: [...savedFields[2].fields!, savedField('Floor')] },
    savedField('Extra', 'Object', { fields: [savedField('Zip')] }),
    savedField('Last'),
  ])

  // Act
  const { fields } = rebaseFields(base, mine, latest)

  // Assert
  expect(names(fields)).toEqual(['Number', 'Total', 'Delivery', 'Extra', 'Last'])
  expect(diffFields(latest, fields).isDirty).toBe(false)
})

test('RebaseFields_MyNewFieldAfterOneTheyHave_FollowsIt', () => {
  // Arrange
  const mine = [base[0], newDraftField('Sent'), newDraftField('Unsent'), base[1], base[2]]
  const latest = fromSaved([savedFields[0], savedField('Sent'), ...savedFields.slice(1)])

  // Act
  const { fields } = rebaseFields(base, mine, latest)

  // Assert
  expect(names(fields)).toEqual(['Number', 'Sent', 'Unsent', 'Total', 'Delivery'])
})

test.each([
  ['type', savedField('Note', 'Number')],
  ['description', savedField('Note', 'String', { description: 'Theirs' })],
  ['schema name', savedField('Note', 'String', { schemaName: 'other' })],
])('RebaseFields_TheirNewFieldWithAnother%s_IsNotMine', (_, added) => {
  // Arrange
  const mine = [...base, newDraftField('Note', { schemaName: 'note' })]
  const latest = fromSaved([...savedFields, added])

  // Act & Assert
  expect(names(rebaseFields(base, mine, latest).fields).slice(3)).toEqual(['Note', 'Note'])
})

test('RebaseFields_TwoAlikeNewFieldsAndOneOfTheirs_AddsTheOtherOne', () => {
  // Arrange
  const mine = [...base, newDraftField('Note'), newDraftField('Note', { key: 'new:second' })]
  const latest = fromSaved([...savedFields, savedField('Note')])

  // Act & Assert
  expect(names(rebaseFields(base, mine, latest).fields).slice(3)).toEqual(['Note', 'Note'])
})

test('RebaseFields_EditedAfterASaveThatReachedThem_StaysOneFieldWithTheEdit', () => {
  // Arrange
  const sent = [...base, newDraftField('Note')]
  const mine = updateField(sent, 'new:Note', { description: 'Edited since' })
  const latest = fromSaved([...savedFields, savedField('Note')])

  // Act
  const { fields } = rebaseFields(base, mine, latest, [sent])

  // Assert
  expect(names(fields)).toEqual(['Number', 'Total', 'Delivery', 'Note'])
  expect(fields[3]).toMatchObject({ saved: 'note', description: 'Edited since' })
})

test('RebaseFields_MovedAfterASaveThatReachedThem_KeepsTheMove', () => {
  // Arrange
  const sent = [base[0], newDraftField('Note')]
  const mine = moveField(sent, 'new:Note', -1)
  const before = fromSaved([savedFields[0]])
  const latest = fromSaved([savedFields[0], savedField('Note')])

  // Act
  const { fields } = rebaseFields(before, mine, latest, [sent])

  // Assert
  expect(names(fields)).toEqual(['Note', 'Number'])
  expect(diffFields(latest, fields).isDirty).toBe(true)
})

test('RebaseFields_InANewGroupThatReachedThem_KeepsLaterEdits', () => {
  // Arrange
  const zip = newDraftField('Zip')
  const group = newDraftField('Extra', { type: 'Object', fields: [zip] })
  const sent = [...base, group]
  const edited = updateField(sent, 'new:Zip', { name: 'Postcode' })
  const mine = addField(edited, 'new:Extra', newDraftField('Floor'))
  const extra = savedField('Extra', 'Object', { fields: [savedField('Zip')] })

  // Act
  const { fields } = rebaseFields(base, mine, fromSaved([...savedFields, extra]), [sent])

  // Assert
  expect(names(fields)).toEqual(['Number', 'Total', 'Delivery', 'Extra'])
  expect(names(fields[3].fields)).toEqual(['Postcode', 'Floor'])
})
