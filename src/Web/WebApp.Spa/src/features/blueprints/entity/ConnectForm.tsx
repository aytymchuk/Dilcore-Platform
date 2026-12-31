import type { FormEvent } from 'react'

import { listOf } from '@/shared/blueprints/listOf'
import { useRequestQuery } from '@/shared/data/useRequest'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { QueryState } from '@/shared/states/QueryState'
import { Button } from '@/shared/ui/button'
import { DialogClose } from '@/shared/ui/dialog'

import { BetweenFields } from './BetweenFields'
import { EntityPicker } from './EntityPicker'
import { getRelatableEntities } from './relationships'
import { RuleChoices } from './RuleChoices'
import type { Adding } from './useAddRelationship'

function OtherEntity({ adding }: { adding: Adding }) {
  const { workspace, entity, other, pick } = adding
  const relatable = useRequestQuery(getRelatableEntities, workspace)

  return (
    <QueryState query={relatable}>
      {({ items }) => {
        const isListed = items.some(({ id }) => id === entity.id)

        return (
          <EntityPicker
            label={`Connect ${entity.name} with`}
            hint={`You can also pick ${entity.name} itself.`}
            options={isListed ? items : [...items, entity]}
            value={other}
            onPick={pick}
          />
        )
      }}
    </QueryState>
  )
}

// What the two are connected through already.
function Connected({ adding: { entity, other } }: { adding: Adding }) {
  const connected = entity.relationships.filter(({ entityId }) => entityId === other?.id)
  const names = connected.map(({ name, schemaName }) => name ?? schemaName)
  if (other === undefined || names.length === 0) {
    return null
  }

  const both =
    other.id === entity.id
      ? `${entity.name} is already connected to itself`
      : `${entity.name} and ${other.name} are already connected`

  return (
    <p role="note" className="rounded-md border bg-primary/10 p-3 wrap-anywhere">
      {both} through <strong>{listOf(names)}</strong>. Give the new one a name that tells them
      apart.
    </p>
  )
}

function Actions({ isReady }: { isReady: boolean }) {
  return (
    <>
      <DialogClose asChild>
        <Button type="button" variant="outline" className="max-md:h-11">
          Cancel
        </Button>
      </DialogClose>
      <LoadingButton
        type="submit"
        className="max-md:h-11"
        isLoading={false}
        isUnavailable={isReady === false}
        loadingLabel=""
      >
        Next
      </LoadingButton>
    </>
  )
}

// The first step: the other entity, and the rule that connects the two.
export function ConnectForm({ adding }: { adding: Adding }) {
  const { entity, other, type, chooseType, setStep, between } = adding
  const isReady = other !== undefined && type !== undefined

  const isSelf = other?.id === entity.id
  const isMany = type === 'ManyToMany'

  // The entity in between is named here, so its name is checked before going on.
  function submit(event: FormEvent) {
    event.preventDefault()
    const isNamed = isMany === false || between.submit() !== undefined
    if (isReady && isNamed) {
      setStep('names')
    }
  }

  return (
    <LockableForm
      title={`Add relationship to ${entity.name}`}
      intro="A relationship lets you see connected records together. Pick an entity, then the sentence that is true for you."
      onSubmit={submit}
      isLocked={false}
      isSlow={false}
      actions={<Actions isReady={isReady} />}
    >
      <OtherEntity adding={adding} />
      <Connected adding={adding} />
      {other && (
        <RuleChoices
          entity={entity.name}
          other={other.name}
          isSelf={isSelf}
          value={type}
          onChange={chooseType}
        />
      )}
      {other && isMany && (
        <BetweenFields
          pair={{ entity: entity.name, other: other.name, isSelf }}
          between={between}
        />
      )}
    </LockableForm>
  )
}
