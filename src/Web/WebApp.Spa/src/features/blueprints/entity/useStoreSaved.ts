import { useQueryClient } from '@tanstack/react-query'

import { type Entity, entityKey } from './entity'

// A saved entity has no name for its basis when the server could not read it. Saving does not
// change the basis, so the name that was read before still holds.
function withBasisName(saved: Entity, before?: Entity): Entity {
  const isUnnamed = saved.basedOn?.name === ''
  const isSameBasis = before?.basedOn?.id === saved.basedOn?.id

  return isUnnamed && isSameBasis ? { ...saved, basedOn: before?.basedOn } : saved
}

// A saved entity lists no derived ones when the server could not read them. Saving an entity
// does not change what is based on it, so the ones that were read before still hold.
function withDerived(saved: Entity, before?: Entity): Entity {
  return losesDerived(saved, before) ? { ...saved, derived: before?.derived ?? [] } : saved
}

// An empty list may also mean that none are left, which only a new read can tell.
function losesDerived(saved: Entity, before?: Entity) {
  return saved.derived.length === 0 && (before?.derived.length ?? 0) > 0
}

function merged(saved: Entity, before?: Entity): Entity {
  return withDerived(withBasisName(saved, before), before)
}

// Puts the entity that a change answered with in the place of the one that was read.
export function useStoreSaved(workspace: string) {
  const queryClient = useQueryClient()

  return async (saved: Entity) => {
    const queryKey = entityKey(workspace, saved.id)
    // An answer that is still on its way is older than the saved entity.
    await queryClient.cancelQueries({ queryKey, exact: true })
    const before = queryClient.getQueryData<Entity>(queryKey)
    queryClient.setQueryData<Entity>(queryKey, merged(saved, before))
    if (losesDerived(saved, before)) {
      void queryClient.invalidateQueries({ queryKey, exact: true })
    }
  }
}
