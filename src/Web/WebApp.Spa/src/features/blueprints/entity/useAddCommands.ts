import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'

import { isTakenEntityError } from '@/shared/blueprints/entityTexts'
import { RequestError } from '@/shared/data/RequestError'
import { useSendCommand } from '@/shared/forms/useSendCommand'
import { slowAfter } from '@/shared/loading/timings'

import { type Entity, entityKey } from './entity'
import { addRelationship, connectThroughEntity, getRelatableEntities } from './relationships'
import { useAdopt } from './useAdopt'

type Options = {
  workspace: string
  entity: Entity
  listPath: string
  otherId?: string
  onChanged: () => void
  onDone: () => void
  // The name of the entity in between is in use.
  onTaken: () => void
}

function useAddOne({ workspace, otherId, onChanged, onDone }: Options) {
  const adopt = useAdopt({ workspace, onChanged })

  return useSendCommand(addRelationship, {
    successMessage: 'Relationship added',
    successDetail: ({ relationship }) => relationship.name,
    onSuccess: (saved) => void adopt(saved, otherId).then(onDone),
  })
}

// Both entities changed, and there is one more to pick from. The answer carries none of them.
// Returns the reading of this entity, which the popup waits for.
function useRefresh({ workspace, entity, otherId, onChanged }: Options) {
  const queryClient = useQueryClient()
  const read = (id: string) => queryClient.invalidateQueries({ queryKey: entityKey(workspace, id) })

  return () => {
    const isAnother = otherId && otherId !== entity.id
    if (isAnother) {
      void read(otherId)
    }

    void queryClient.invalidateQueries({ queryKey: [getRelatableEntities.name] })
    onChanged()

    return read(entity.id)
  }
}

// Ends the wait also when the server is slow, as the relationship is saved already.
function withinSlowTime(reading: Promise<unknown>) {
  return Promise.race([reading, new Promise((done) => setTimeout(done, slowAfter))])
}

function useConnect(options: Options) {
  const { listPath, onDone, onTaken } = options
  const [isRefreshing, setRefreshing] = useState(false)
  const refresh = useRefresh(options)
  const navigate = useNavigate()

  // The form stays locked, so that nothing is sent twice, and closes onto what was saved.
  function finish() {
    setRefreshing(true)
    void withinSlowTime(refresh()).then(onDone)
  }

  const command = useSendCommand(connectThroughEntity, {
    successMessage: 'Relationship added',
    successDetail: ({ between }) => `Add fields to ${between.name}, such as Quantity or Price.`,
    successAction: ({ id }) => ({
      label: 'Add fields',
      onClick: () => void navigate(`${listPath}/${id}/fields`),
    }),
    onSuccess: finish,
    onError: (error) => {
      const isTaken = error instanceof RequestError && error.errors.some(isTakenEntityError)
      if (isTaken) {
        onTaken()
      }
    },
  })

  return { ...command, isSending: command.isSending || isRefreshing }
}

// The two ways of connecting: one relationship, or an entity in between with two.
export function useAddCommands(options: Options) {
  return { command: useAddOne(options), connect: useConnect(options) }
}
