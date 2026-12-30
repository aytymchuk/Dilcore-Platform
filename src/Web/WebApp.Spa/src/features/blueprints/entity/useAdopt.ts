import { useQueryClient } from '@tanstack/react-query'

import { type Entity, entityKey } from './entity'
import { useStoreSaved } from './useStoreSaved'

// Takes over the entity that a change answered with. The other entity of the relationship changed
// too, so it is asked for again.
export function useAdopt({ workspace, onChanged }: { workspace: string; onChanged: () => void }) {
  const queryClient = useQueryClient()
  const store = useStoreSaved(workspace)

  return async (entity: Entity, otherId?: string) => {
    await store(entity)
    const isAnother = otherId && otherId !== entity.id
    if (isAnother) {
      void queryClient.invalidateQueries({ queryKey: entityKey(workspace, otherId) })
    }

    onChanged()
  }
}
