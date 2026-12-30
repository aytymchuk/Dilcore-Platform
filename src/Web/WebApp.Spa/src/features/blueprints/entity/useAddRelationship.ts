import { useState } from 'react'

import { useSendCommand } from '@/shared/forms/useSendCommand'

import type { Entity } from './entity'
import type { Choice } from './EntityPicker'
import { sideKeys } from './relationshipDraft'
import { addRelationship } from './relationships'
import type { RelationshipType } from './relationshipSentences'
import { useAdopt } from './useAdopt'
import { type TypedValues, useTyped } from './useTyped'

type Options = {
  workspace: string
  entity: Entity
  onChanged: () => void
  onDone: () => void
}

// The inputs of the names that were not typed, which another rule fills differently.
function suggestedKeys(typed: TypedValues) {
  const untouched = Object.values(sideKeys).filter(({ name }) => typed[name] === undefined)
  const keys = untouched.flatMap(({ name, schemaName }) => [name, schemaName])

  return keys.filter((key) => typed[key] === undefined)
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
    onSuccess: (saved) => void adopt(saved, other?.id).then(onDone),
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

  // What was refused about a suggestion says nothing about the next one.
  function chooseType(next: RelationshipType) {
    names.outdate(suggestedKeys(names.typed))
    setType(next)
  }

  return { entity, workspace, step, setStep, other, pick, type, chooseType, names, command }
}

export type Adding = ReturnType<typeof useAddRelationship>
