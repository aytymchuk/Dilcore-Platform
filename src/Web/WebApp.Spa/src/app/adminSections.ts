import { Box, SlidersVertical } from 'lucide-react'
import { lazy } from 'react'

import { defineAdminSections } from './adminSection'

// Add each Admin section here. Load its page with `lazy`, so that it arrives only when opened.
export const adminSections = defineAdminSections([
  {
    group: 'Data setup',
    label: 'Entities',
    description: 'The things you keep track of, such as customers and orders',
    icon: Box,
    path: 'entities',
    permission: 'workspace.admin.access',
    Page: lazy(() => import('./admin/EntitiesPage')),
  },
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
