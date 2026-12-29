import { createContext, use } from 'react'

import type { AdminSection } from './adminSection'

export const AdminSectionsContext = createContext<AdminSection[]>([])

export const useAdminSections = () => use(AdminSectionsContext)
