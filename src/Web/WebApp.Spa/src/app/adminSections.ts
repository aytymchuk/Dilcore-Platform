import { SlidersVertical } from 'lucide-react'
import { lazy } from 'react'

import { defineAdminSections } from './adminSection'

// Add each Admin section here. Load its page with `lazy`, so that it arrives only when opened.
export const adminSections = defineAdminSections([
  {
    group: 'Workspace',
    label: 'General',
    description: 'Name, description and web address',
    icon: SlidersVertical,
    path: 'general',
    permission: 'workspace.settings.update',
    Page: lazy(() => import('./admin/GeneralPage')),
  },
])
