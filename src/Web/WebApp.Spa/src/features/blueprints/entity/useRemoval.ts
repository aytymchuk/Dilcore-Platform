import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'

import { useSendCommand } from '@/shared/forms/useSendCommand'

import { type Entity, entityKey, isMissing } from './entity'
import { type Relationship, removeRelationship } from './relationships'

type Options = {
  workspace: string
  entity: Entity
  relationship: Relationship
  onChanged: () => void
  onRemoved: () => void
}

export function useRemoval({ workspace, entity, relationship, onChanged, onRemoved }: Options) {
  const queryClient = useQueryClient()
  const [isAgreed, setAgreed] = useState(false)
  const command = useSendCommand(removeRelationship, {
    successMessage: 'Relationship removed',
    successDetail: () => relationship.name ?? relationship.schemaName,
    onSuccess: removed,
    onError: removedElsewhere,
  })

  // Takes the rows away at once, then asks for both entities again.
  function removed() {
    const { schemaName, entityId, reverseSchemaName } = relationship
    const gone = entityId === entity.id ? [schemaName, reverseSchemaName] : [schemaName]
    const queryKey = entityKey(workspace, entity.id)
    // What is cached may be newer than what was shown when the removal was sent.
    function withoutGone(current?: Entity) {
      const kept = current?.relationships.filter((side) => !gone.includes(side.schemaName))

      return current && kept && { ...current, relationships: kept }
    }

    queryClient.setQueryData<Entity>(queryKey, withoutGone)
    void queryClient.invalidateQueries({ queryKey })
    void queryClient.invalidateQueries({ queryKey: entityKey(workspace, entityId) })
    onChanged()
    onRemoved()
  }

  // Someone else removed it first, so it leaves the page as well.
  function removedElsewhere(error: Error) {
    if (isMissing(error)) {
      removed()
    }
  }

  function confirm() {
    if (isAgreed) {
      command.send({ workspace, id: entity.id, schemaName: relationship.schemaName })
    }
  }

  // Giving up a removal that is under way says that it may still happen.
  function reset() {
    if (command.isSending) {
      command.cancel()
    }

    setAgreed(false)
    command.reset()
  }

  return { isAgreed, setAgreed, confirm, reset, command }
}

export type Removal = ReturnType<typeof useRemoval>
