import { House } from 'lucide-react'

import type { MenuGroup } from '@/shared/navigation/menu'

import type { AdminSection, AllowedGroup } from './adminSection'

function home(to: string): MenuGroup[] {
  return [{ items: [{ id: 'home', label: 'Home', icon: House, to, end: true }] }]
}

export function workspaceAddress(tenant: string) {
  return `/workspaces/${encodeURIComponent(tenant)}`
}

export function adminAddress(tenant: string) {
  return `${workspaceAddress(tenant)}/admin`
}

export const appMenu = (tenant: string) => home(workspaceAddress(tenant))

function sectionItem(address: string, { path, label, icon }: AdminSection) {
  return { id: `admin/${path}`, label, icon, to: `${address}/${path}` }
}

function sectionGroup(address: string, { heading, sections }: AllowedGroup): MenuGroup {
  return { heading, items: sections.map((section) => sectionItem(address, section)) }
}

export function adminMenu(tenant: string, groups: AllowedGroup[]): MenuGroup[] {
  const address = adminAddress(tenant)

  return [...home(address), ...groups.map((group) => sectionGroup(address, group))]
}
