import type { LucideIcon } from 'lucide-react'
import type { ComponentType } from 'react'

// The menu and the Admin home show the groups in this order.
export const adminGroups = ['Data setup', 'People', 'Workspace'] as const

export type AdminSection = {
  group: (typeof adminGroups)[number]
  label: string
  // What the section is for, on the Admin home.
  description: string
  icon: LucideIcon
  // The address below `/workspaces/:tenant/admin/`. The page owns everything under it.
  path: string
  // What the person needs, besides access to Admin.
  permission: string
  Page: ComponentType
  // What the Admin home shows above the sections while something is left to set up.
  SetupStep?: ComponentType
}

export type AllowedGroup = { heading: AdminSection['group']; sections: AdminSection[] }

// Fixed words in lower case, so that two routes are the same only when their text is.
const route = /^[a-z0-9-]+(\/[a-z0-9-]+)*$/

function checkRoute({ label, path }: AdminSection) {
  if (route.test(path)) {
    return
  }

  throw new Error(`Admin section "${label}" has an invalid route "${path}".`)
}

function isUnder(path: string, parent: string) {
  return path.startsWith(`${parent}/`)
}

// A page owns every address under its route, so no other route may be the same or lie there.
function checkApart({ label, path }: AdminSection, earlier: AdminSection[]) {
  const same = earlier.find((other) => other.path === path)
  if (same) {
    throw new Error(`Admin sections "${same.label}" and "${label}" have the same route "${path}".`)
  }

  const near = earlier.find((other) => isUnder(path, other.path) || isUnder(other.path, path))
  if (near) {
    throw new Error(
      `Admin sections "${near.label}" and "${label}" have overlapping routes "${near.path}" and "${path}".`,
    )
  }
}

// Fails when the app or a test loads the list, before a person can meet the mistake.
export function defineAdminSections(sections: AdminSection[]) {
  for (const [index, section] of sections.entries()) {
    checkRoute(section)
    checkApart(section, sections.slice(0, index))
  }

  return sections
}

// The sections the person may open, by group. A group without any is left out.
export function allowedGroups(sections: AdminSection[], granted: string[]): AllowedGroup[] {
  const allowed = sections.filter((section) => granted.includes(section.permission))
  const groups = adminGroups.map((heading) => ({
    heading,
    sections: allowed.filter((section) => section.group === heading),
  }))

  return groups.filter((group) => group.sections.length > 0)
}
