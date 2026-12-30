import { useState } from 'react'

import { useServices } from '@/shared/di/ServicesProvider'
import { useSendCommand } from '@/shared/forms/useSendCommand'

import { alongChain, withoutSide } from './inherited'
import { type Entity, isOutdated } from './entity'
import { checkTexts, type Names, takenErrors, type SideKey } from './relationshipDraft'
import type { SideValues } from './relationshipDraft'
import { type Relationship, updateRelationship } from './relationships'
import { useAdopt } from './useAdopt'
import { useRelatedNames } from './useRelatedNames'
import { useTyped } from './useTyped'

export type EditOptions = {
  workspace: string
  entity: Entity
  relationship: Relationship
  // Asks the server for the entity again.
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  onChanged: () => void
  onClose: () => void
}

function savedValues(relationship: Relationship): SideValues {
  const { name, description, reverseName, reverseDescription } = relationship

  return {
    name: name ?? '',
    description: description ?? '',
    reverseName: reverseName ?? '',
    reverseDescription: reverseDescription ?? '',
  }
}

// The names that this entity and the other one use, apart from those of this relationship.
function useNames({ workspace, entity, relationship }: EditOptions): Names {
  const { schemaName, reverseSchemaName, entityId, entityName } = relationship
  const isSelf = entityId === entity.id
  const theirs = useRelatedNames({
    workspace,
    entity,
    otherId: entityId,
    except: reverseSchemaName,
  })
  const edited = isSelf ? [schemaName, reverseSchemaName] : [schemaName]
  const others = entity.relationships.filter((side) => !edited.includes(side.schemaName))

  return {
    entity: entity.name,
    other: entityName ?? '',
    own: others.flatMap(({ name }) => name ?? []),
    bases: withoutSide(alongChain(entity), entityId, reverseSchemaName),
    ...(isSelf === false && {
      reverse: theirs.names,
      reverseBases: withoutSide(theirs.bases, entity.id, schemaName),
    }),
  }
}

function useUpdate({ workspace, relationship, onChanged, onClose }: EditOptions) {
  const adopt = useAdopt({ workspace, onChanged })

  return useSendCommand(updateRelationship, {
    successMessage: 'Relationship saved',
    successDetail: ({ change }) => change.name,
    onSuccess: (saved) => void adopt(saved, relationship.entityId).then(onClose),
  })
}

// Takes the latest version, keeping what was typed over it.
function useLoadLatest({ relationship, reload, onClose }: EditOptions) {
  const { notifier } = useServices()

  return async (onLoaded: (latest: Entity) => void) => {
    const { data, error } = await reload()
    if (error) {
      notifier.error('The latest version was not loaded', error.message)
      return
    }

    const isThere = data?.relationships.some((s) => s.schemaName === relationship.schemaName)
    if (data && isThere) {
      onLoaded(data)
      return
    }

    notifier.error('This relationship was removed', 'Someone else removed it.')
    onClose()
  }
}

export function useEditRelationship(options: EditOptions) {
  const { workspace, entity, relationship } = options
  // The version that the typing started from, so that a newer one is not overwritten unseen.
  const [basis, setBasis] = useState<string>()
  const typed = useTyped()
  const names = useNames(options)
  const command = useUpdate(options)
  const loadLatest = useLoadLatest(options)

  const saved = savedValues(relationship)
  const values = { ...saved, ...typed.typed } as SideValues
  const checked = checkTexts(values)
  const clashes = takenErrors(values, names, saved)
  const api = typed.apiErrors(command.error)
  const errors = { ...(typed.isSubmitted && checked.errors), ...clashes, ...api }
  const isDirty = JSON.stringify(values) !== JSON.stringify(saved)
  const outdated = isOutdated(command.error)

  function change(key: SideKey, value: string) {
    setBasis((current) => current ?? entity.eTag)
    typed.change({ [key]: value })
  }

  function submit() {
    typed.submit()
    const isWrong = Object.keys({ ...checked.errors, ...clashes }).length > 0
    if (isDirty && outdated === false && isWrong === false) {
      const { id } = entity
      const eTag = basis ?? entity.eTag
      const { schemaName } = relationship
      typed.markSent()
      command.send({ workspace, id, schemaName, change: { ...checked.value, eTag } })
    }
  }

  function moveTo(latest: Entity) {
    setBasis(latest.eTag)
    command.reset()
  }

  return {
    values,
    errors,
    change,
    submit,
    canSave: isDirty && outdated === false,
    isOutdated: outdated,
    loadLatest: () => loadLatest(moveTo),
    command,
  }
}

export type Editing = ReturnType<typeof useEditRelationship>
