import { Box } from 'lucide-react'
import { expect, test } from 'vitest'

import { type AdminSection, allowedGroups, defineAdminSections } from './adminSection'

function section(label: string, path: string, over: Partial<AdminSection> = {}): AdminSection {
  return {
    group: 'Workspace',
    label,
    description: `About ${label}`,
    icon: Box,
    path,
    permission: 'allowed',
    Page: () => null,
    ...over,
  }
}

const labels = (groups: ReturnType<typeof allowedGroups>) =>
  groups.map((group) => [group.heading, ...group.sections.map((found) => found.label)])

test('allowedGroups_SectionsInAnyOrder_ReturnsTheGroupsInTheirFixedOrder', () => {
  // Arrange
  const sections = [
    section('General', 'general'),
    section('Users', 'users', { group: 'People' }),
    section('Views', 'views', { group: 'Data setup' }),
    section('Entities', 'entities', { group: 'Data setup' }),
  ]

  // Act
  const groups = allowedGroups(sections, ['allowed'])

  // Assert
  expect(labels(groups)).toEqual([
    ['Data setup', 'Views', 'Entities'],
    ['People', 'Users'],
    ['Workspace', 'General'],
  ])
})

test('allowedGroups_GroupWithoutAnAllowedSection_LeavesItOut', () => {
  // Arrange
  const sections = [
    section('General', 'general'),
    section('Users', 'users', { group: 'People', permission: 'other' }),
  ]

  // Act
  const groups = allowedGroups(sections, ['allowed'])

  // Assert
  expect(labels(groups)).toEqual([['Workspace', 'General']])
})

test('defineAdminSections_DifferentRoutes_ReturnsThem', () => {
  // Arrange
  const sections = [
    section('General', 'general'),
    section('Entities', 'data/entities'),
    section('Database', 'database'),
  ]

  // Act & Assert
  expect(defineAdminSections(sections)).toBe(sections)
})

test('defineAdminSections_SameRouteTwice_FailsNamingBoth', () => {
  // Arrange
  const sections = [section('General', 'general'), section('Settings', 'general')]

  // Act & Assert
  expect(() => defineAdminSections(sections)).toThrow(
    'Admin sections "General" and "Settings" have the same route "general".',
  )
})

test.each([
  ['AfterItsParent', 'data', 'data/entities'],
  ['BeforeItsParent', 'data/entities', 'data'],
])('defineAdminSections_RouteRegistered%s_FailsNamingBoth', (_, first, second) => {
  // Arrange
  const sections = [section('First', first), section('Second', second)]

  // Act & Assert
  expect(() => defineAdminSections(sections)).toThrow(
    `Admin sections "First" and "Second" have overlapping routes "${first}" and "${second}".`,
  )
})

test.each([
  ['Empty', ''],
  ['LeadingSlash', '/general'],
  ['TrailingSlash', 'general/'],
  ['UpperCase', 'General'],
  ['Parameter', ':id'],
  ['Wildcard', 'general/*'],
])('defineAdminSections_%sRoute_FailsNamingTheSection', (_, path) => {
  // Act & Assert
  expect(() => defineAdminSections([section('General', path)])).toThrow(
    `Admin section "General" has an invalid route "${path}".`,
  )
})
