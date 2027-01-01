import type { FormEvent } from 'react'

import { LockableForm } from '@/shared/forms/LockableForm'
import { UnplacedErrors } from '@/shared/forms/UnplacedErrors'

import { alongChain, sharesChain, takenSchemaNames } from './inherited'
import type { Choice } from './EntityPicker'
import { NamesActions } from './NamesActions'
import type { NewSides } from './newSides'
import { entityErrors } from './referenceErrors'
import { type Side, sideKeys } from './relationshipDraft'
import { manyTitles, type Pair } from './relationshipNames'
import { choiceTexts } from './relationshipSentences'
import { SideFields } from './SideFields'
import type { Adding } from './useAddRelationship'
import { useManySides } from './useManySides'
import { useRelatedNames } from './useRelatedNames'

type Props = { adding: Adding; other: Choice }

const placed = Object.values(sideKeys).flatMap((keys) => Object.values(keys))

function schemasOf(
  entity: Adding['entity'],
  theirs: ReturnType<typeof useRelatedNames>,
  isSelf: boolean,
) {
  const own = { schemaName: entity.schemaName, taken: takenSchemaNames(entity) }

  return { entity: own, other: isSelf ? own : theirs }
}

function useSides({ adding, other }: Props) {
  const { workspace, entity, between, many, connect } = adding
  const theirs = useRelatedNames({ workspace, entity, otherId: other.id })
  const pair: Pair = { entity: entity.name, other: other.name, isSelf: other.id === entity.id }
  const sides = useManySides({
    pair,
    between: between.name.trim(),
    betweenSchema: between.schemaName.value,
    schemas: schemasOf(entity, theirs, pair.isSelf),
    isShared: sharesChain(entity, other.id),
    own: entity.relationships.flatMap(({ name }) => name ?? []),
    theirs: theirs.names,
    bases: alongChain(entity),
    theirBases: theirs.bases,
    isConnected: entity.relationships.some(({ entityId }) => entityId === other.id),
    typed: many,
    error: connect.error,
  })

  return { pair, sides }
}

function Sentences({ entity, other, isSelf }: Pair) {
  const [forward, reverse] = choiceTexts('ManyToMany', entity, other, isSelf)

  return (
    <div className="rounded-md border bg-primary/10 p-3 wrap-anywhere">
      <p className="font-semibold">{forward}.</p>
      <p>{reverse}.</p>
    </div>
  )
}

// The four names, from this entity through the one in between to the other.
function Groups({ pair, between, first, second }: GroupsProps) {
  const titles = manyTitles(pair, between)
  const groups: [NewSides, Side][] = [
    [first, 'reverse'],
    [first, 'own'],
    [second, 'own'],
    [second, 'reverse'],
  ]

  return groups.map(([sides, side], index) => (
    <div key={index} className={index > 0 ? 'border-t pt-4' : undefined}>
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
  ))
}

type GroupsProps = { pair: Pair; between: string; first: NewSides; second: NewSides }

// What the server said that no input shows.
function Unplaced({
  first,
  second,
  error,
}: {
  first: NewSides
  second: NewSides
  error: Error | null
}) {
  return (
    <>
      <UnplacedErrors errors={first.errors} placed={placed} />
      <UnplacedErrors errors={second.errors} placed={placed} />
      <UnplacedErrors errors={entityErrors(error)} placed={[]} />
    </>
  )
}

// The second step of a many to many: what each side of the two relationships is called.
export function ManyNamesForm(props: Props) {
  const { adding, other } = props
  const { pair, sides } = useSides(props)
  const { connect, between, entity, workspace } = adding

  function submit(event: FormEvent) {
    event.preventDefault()
    const named = between.submit()
    const relationships = named && sides.submit(other.id, entity.id)
    if (named && relationships) {
      connect.send({ workspace, between: { ...named, relationships } })
    }
  }

  return (
    <LockableForm
      title={
        pair.isSelf ? `Connect ${entity.name} with itself` : `Add relationship to ${entity.name}`
      }
      intro="Name both sides of the two relationships."
      onSubmit={submit}
      isLocked={connect.isSending}
      isSlow={connect.canCancel}
      ifCancelled="the relationship may still be added"
      actions={<NamesActions command={connect} onBack={() => adding.setStep('connect')} />}
    >
      <Sentences {...pair} />
      <Groups pair={pair} between={between.name.trim()} {...sides} />
      <Unplaced {...sides} error={connect.error} />
    </LockableForm>
  )
}
