import { House } from 'lucide-react'

import type { MenuGroup } from '@/shared/navigation/menu'

function home(to: string): MenuGroup[] {
  return [{ items: [{ id: 'home', label: 'Home', icon: House, to, end: true }] }]
}

export function workspaceAddress(tenant: string) {
  return `/workspaces/${encodeURIComponent(tenant)}`
}

export const appMenu = (tenant: string) => home(workspaceAddress(tenant))

export const adminMenu = (tenant: string) => home(`${workspaceAddress(tenant)}/admin`)
