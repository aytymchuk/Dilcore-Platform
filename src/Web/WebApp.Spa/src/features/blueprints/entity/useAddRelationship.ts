import { useState } from 'react'

import { useSendCommand } from '@/shared/forms/useSendCommand'

import type { Entity } from './entity'
import type { Choice } from './EntityPicker'
import { addRelationship } from './relationships'
import type { RelationshipType } from './relationshipSentences'
import { useAdopt } from './useAdopt'
import { useTyped } from './useTyped'

type Options = {
  workspace: string
  entity: Entity
  onChanged: () => void
  onDone: () => void
}

// The two steps of adding a relationship, with what was chosen and typed in them.
export function useAddRelationship({ workspace, entity, onChanged, onDone }: Options) {
  const [step, setStep] = useState<'connect' | 'names'>('connect')
  const [other, setOther] = useState<Choice>()
  const [type, setType] = useState<RelationshipType>()
  const names = useTyped()
  const adopt = useAdopt({ workspace, onChanged })
  const command = useSendCommand(addRelationship, {
    successMessage: 'Relationship added',
    successDetail: ({ relationship }) => relationship.name,
    onSuccess: (saved) => {
      adopt(saved, other?.id)
      onDone()
    },
  })

  // The names belong to the entity that they were typed for.
  function pick(choice: Choice) {
    const isSame = choice.id === other?.id
    if (isSame) {
      return
    }

    setOther(choice)
    setType(undefined)
    names.reset()
    command.reset()
  }

  return { entity, workspace, step, setStep, other, pick, type, setType, names, command }
}

export type Adding = ReturnType<typeof useAddRelationship>
