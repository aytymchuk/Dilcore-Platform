import { useMatch } from 'react-router'

import { usePermissions } from '@/features/identity/permissions'

export const adminAccess = 'workspace.admin.access'

// Which of the two areas the workspace shows, and whether the person may switch between them.
export function useArea() {
  const isAdminAddress = useMatch('/workspaces/:tenant/admin/*') !== null
  const { data } = usePermissions()
  const canManage = data?.includes(adminAccess) === true
  // A refused person keeps the menu of App. Until the answer, Admin is the likely outcome.
  const isAdmin = isAdminAddress && (data === undefined || canManage)

  return { isAdmin, canManage, granted: data ?? [] }
}
