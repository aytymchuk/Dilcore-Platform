import { lazy, Suspense } from 'react'

import { usePermissions } from '@/features/identity/permissions'
import { AccessDeniedState } from '@/shared/states/AccessDeniedState'
import { LoadingState } from '@/shared/states/LoadingState'
import { QueryState } from '@/shared/states/QueryState'

import { adminAccess } from './useArea'

// Loaded only for a person who may open it. Only this file imports Admin code.
const AdminArea = lazy(() => import('./admin/AdminArea'))

export function AdminRoute() {
  const permissions = usePermissions()

  return (
    <QueryState query={permissions}>
      {(granted) =>
        granted.includes(adminAccess) ? (
          <Suspense fallback={<LoadingState />}>
            <AdminArea granted={granted} />
          </Suspense>
        ) : (
          <AccessDeniedState />
        )
      }
    </QueryState>
  )
}
