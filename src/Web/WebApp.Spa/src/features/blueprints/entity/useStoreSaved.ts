import { useQueryClient } from '@tanstack/react-query'

import { type Entity, entityKey } from './entity'

// A saved entity has no name for its basis when the server could not read it. Saving does not
// change the basis, so the name that was read before still holds.
function withBasisName(saved: Entity, before?: Entity): Entity {
  const isUnnamed = saved.basedOn?.name === ''
  const isSameBasis = before?.basedOn?.id === saved.basedOn?.id

  return isUnnamed && isSameBasis ? { ...saved, basedOn: before?.basedOn } : saved
}

// Puts the entity that a change answered with in the place of the one that was read.
export function useStoreSaved(workspace: string) {
  const queryClient = useQueryClient()

  return async (saved: Entity) => {
    const queryKey = entityKey(workspace, saved.id)
    // An answer that is still on its way is older than the saved entity.
    await queryClient.cancelQueries({ queryKey, exact: true })
    queryClient.setQueryData<Entity>(queryKey, (before) => withBasisName(saved, before))
  }
}
