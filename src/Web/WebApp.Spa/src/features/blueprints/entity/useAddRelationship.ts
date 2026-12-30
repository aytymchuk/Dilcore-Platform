import { useState } from 'react'

import { isRefused } from '@/shared/data/RequestError'
import { useRequestQuery } from '@/shared/data/useRequest'

import type { Entity } from './entity'
import type { Choice } from './EntityPicker'
import { sideKeys } from './relationshipDraft'
import { getRelatableEntities } from './relationships'
import type { RuleChoice } from './relationshipSentences'
import { useAddCommands } from './useAddCommands'
import { useBetween } from './useBetween'
import { type Typed, type TypedValues, useTyped } from './useTyped'

type Options = {
  workspace: string
  entity: Entity
  listPath: string
  onChanged: () => void
  onDone: () => void
}

// The inputs of the names that were not typed, which another rule fills differently.
function suggestedKeys(typed: TypedValues) {
  const untouched = Object.values(sideKeys).filter(({ name }) => typed[name] === undefined)
  const keys = untouched.flatMap(({ name, schemaName }) => [name, schemaName])

  return keys.filter((key) => typed[key] === undefined)
}

// The names of the workspace's entities, none of which the one in between should repeat.
function useEntityNames(workspace: string) {
  const relatable = useRequestQuery(getRelatableEntities, workspace)
  const items = isRefused(relatable.error) ? undefined : relatable.data?.items

  return items?.map(({ name }) => name) ?? []
}

// What was typed about the names: of one relationship, or of the two of a many to many.
function useNames() {
  const names = useTyped()
  const many: [Typed, Typed] = [useTyped(), useTyped()]
  const all = [names, ...many]
  const reset = () => all.forEach((typed) => typed.reset())
  // What was refused about a suggestion says nothing about the next one.
  const outdateSuggested = () => all.forEach((typed) => typed.outdate(suggestedKeys(typed.typed)))

  return { names, many, reset, outdateSuggested }
}

// The two steps of adding a relationship, with what was chosen and typed in them.
export function useAddRelationship(options: Options) {
  const { workspace, entity } = options
  const [step, setStep] = useState<'connect' | 'names'>('connect')
  const [other, setOther] = useState<Choice>()
  const [type, setType] = useState<RuleChoice>()
  const { names, many, reset, outdateSuggested } = useNames()
  const between = useBetween({
    entity: entity.name,
    other: other?.name,
    isSelf: other?.id === entity.id,
    taken: useEntityNames(workspace),
  })
  // A taken name of the entity in between is changed on the first step.
  const onTaken = () => {
    between.refuse()
    setStep('connect')
  }
  const { command, connect } = useAddCommands({ ...options, otherId: other?.id, onTaken })

  // The names belong to the entity that they were typed for.
  function pick(choice: Choice) {
    const isSame = choice.id === other?.id
    if (isSame) {
      return
    }

    setOther(choice)
    setType(undefined)
    reset()
    between.reset()
    command.reset()
    connect.reset()
  }

  function chooseType(next: RuleChoice) {
    outdateSuggested()
    setType(next)
  }

  const chosen = { step, setStep, other, pick, type, chooseType }

  return { entity, workspace, ...chosen, names, many, between, command, connect }
}

export type Adding = ReturnType<typeof useAddRelationship>
