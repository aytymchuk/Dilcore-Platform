import type { FormEvent } from 'react'

import { LockableForm } from '@/shared/forms/LockableForm'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'

import { alongChain, sharesChain, takenSchemaNames } from './inherited'
import { NamesActions } from './NamesActions'
import { sideKeys } from './relationshipDraft'
import { type Connection, sideTitles } from './relationshipNames'
import {
  bothSentences,
  lowerName,
  type RelationshipType,
  textOf,
  withArticle,
} from './relationshipSentences'
import { SideFields } from './SideFields'
import type { Choice } from './EntityPicker'
import type { Adding } from './useAddRelationship'
import { useNewSides } from './useNewSides'
import { useRelatedNames } from './useRelatedNames'

type Props = { adding: Adding; other: Choice; type: RelationshipType }

const placed = Object.values(sideKeys).flatMap((keys) => Object.values(keys))

// Each side is named after the entity that it leads to.
function schemasOf(
  entity: Adding['entity'],
  theirs: ReturnType<typeof useRelatedNames>,
  { isSelf, type }: Connection,
) {
  const ownTaken = takenSchemaNames(entity)

  return {
    own: {
      related: isSelf ? entity.schemaName : theirs.schemaName,
      isMany: type === 'OneToMany',
      taken: ownTaken,
    },
    reverse: {
      related: entity.schemaName,
      isMany: type === 'ManyToOne',
      taken: isSelf ? ownTaken : theirs.taken,
    },
  }
}

function useSides({ adding, other, type }: Props) {
  const { workspace, entity, names, command } = adding
  const theirs = useRelatedNames({ workspace, entity, otherId: other.id })
  const connection: Connection = {
    entity: entity.name,
    other: other.name,
    isSelf: other.id === entity.id,
    type,
  }
  const sides = useNewSides({
    connection,
    own: entity.relationships.flatMap(({ name }) => name ?? []),
    reverse: theirs.names,
    bases: alongChain(entity),
    reverseBases: theirs.bases,
    isConnected: entity.relationships.some(({ entityId }) => entityId === other.id),
    typed: names,
    error: command.error,
    schemas: schemasOf(entity, theirs, connection),
    isShared: sharesChain(entity, other.id),
  })

  return { connection, sides }
}

function introOf({ entity, other, isSelf }: Connection) {
  if (isSelf) {
    return 'Name both sides, so that it is clear who is who.'
  }

  const from = `from ${withArticle(lowerName(entity))} and from ${withArticle(lowerName(other))}`

  return `Name both sides. People see this relationship ${from}.`
}

function Sentences({ entity, other, isSelf, type }: Connection) {
  const [forward, reverse] = bothSentences(type, entity, other, isSelf).map(textOf)

  const isDifferent = reverse !== forward

  return (
    <div className="rounded-md border bg-primary/10 p-3 wrap-anywhere">
      <p className="font-semibold">{forward}.</p>
      {isDifferent && <p>{reverse}.</p>}
    </div>
  )
}

// The second step: what each of the two entities calls the relationship.
export function NamesForm(props: Props) {
  const { adding, other, type } = props
  const { connection, sides } = useSides(props)
  const titles = sideTitles(connection)
  const { isSending, canCancel } = adding.command

  function submit(event: FormEvent) {
    event.preventDefault()
    const relationship = sides.submit()
    if (relationship) {
      const { workspace, entity } = adding
      adding.command.send({
        workspace,
        id: entity.id,
        relationship: { ...relationship, type, entityId: other.id },
      })
    }
  }

  return (
    <LockableForm
      title={
        connection.isSelf
          ? `Connect ${connection.entity} with itself`
          : `Add relationship to ${connection.entity}`
      }
      intro={introOf(connection)}
      onSubmit={submit}
      isLocked={isSending}
      isSlow={canCancel}
      ifCancelled="the relationship may still be added"
      actions={<NamesActions command={adding.command} onBack={() => adding.setStep('connect')} />}
    >
      <Sentences {...connection} />
      {(['own', 'reverse'] as const).map((side, index) => (
        <div key={side} className={index > 0 ? 'border-t pt-4' : undefined}>
          <SideFields
            title={titles[index]}
            side={side}
            values={sides.values}
            errors={sides.errors}
            schemaName={sides.schemaName(side)}
            onChange={sides.change}
            isSuggested={sides.isSuggested(side)}
            onLeaveName={() => sides.accept(side)}
          />
        </div>
      ))}
      <UnplacedErrors errors={sides.errors} placed={placed} />
    </LockableForm>
  )
}
