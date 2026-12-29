import { useCallback } from 'react'
import { Route, Routes, useNavigate, useParams } from 'react-router'

import { usePermissions } from '@/features/identity/permissions'
import { CreateEntity } from '@/features/blueprints/create'
import { EntityList, refreshEntities } from '@/features/blueprints/entities'
import { EntityPage } from '@/features/blueprints/entity'
import { useServices } from '@/shared/di/ServicesProvider'
import { NotFoundState } from '@/shared/states/NotFoundState'

// What the slices of Entities do in one another's place.
function useEntityMoves(listPath: string) {
  const { queryClient } = useServices()
  const navigate = useNavigate()
  const changed = useCallback(() => refreshEntities(queryClient), [queryClient])

  const created = useCallback(
    (id: string) => {
      changed()
      void navigate(`${listPath}/${id}/fields`)
    },
    [changed, navigate, listPath],
  )

  const deleted = useCallback(() => {
    changed()
    void navigate(listPath)
  }, [changed, navigate, listPath])

  return { changed, created, deleted }
}

export default function EntitiesPage() {
  // The route has the parameter, so it is always there.
  const { tenant = '' } = useParams()
  // Admin opens only after the permissions have answered.
  const { data: granted = [] } = usePermissions()
  const isViewOnly = granted.includes('workspace.blueprints.manage') === false
  const listPath = `/workspaces/${tenant}/admin/entities`
  const { changed, created, deleted } = useEntityMoves(listPath)

  const create = isViewOnly ? undefined : <CreateEntity workspace={tenant} onCreated={created} />
  const entity = (
    <EntityPage
      tenant={tenant}
      listPath={listPath}
      isViewOnly={isViewOnly}
      onChanged={changed}
      onDeleted={deleted}
    />
  )

  return (
    <Routes>
      <Route
        index
        element={<EntityList tenant={tenant} isViewOnly={isViewOnly} create={create} />}
      />
      <Route path=":id/:section?" element={entity} />
      <Route path="*" element={<NotFoundState />} />
    </Routes>
  )
}
