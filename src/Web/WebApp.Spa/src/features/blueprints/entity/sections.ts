export const sections = [
  { path: 'fields', label: 'Fields' },
  { path: 'relationships', label: 'Relationships' },
  { path: 'settings', label: 'Settings' },
] as const

export type Section = (typeof sections)[number]['path']

export function isSection(value: string): value is Section {
  return sections.some((section) => section.path === value)
}
