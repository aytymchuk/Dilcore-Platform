import type { ReactNode } from 'react'
import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

import type { Entity } from './entity'
import { FromTag } from './FromTag'
import type { Relationship } from './relationships'
import { sentenceOf } from './relationshipSentences'

type Props = {
  // The entity that the sentence is about: for a relationship from a base, the base.
  entity: Pick<Entity, 'id' | 'name'>
  // The base that the relationship comes from.
  from?: string
  relationship: Relationship
  listPath: string
  // Left out for a person who may only look.
  onEdit?: () => void
}

const muted = 'text-[13px] text-muted-foreground'

type LinkProps = { listPath: string; id: string; children: ReactNode }

function EntityLink({ listPath, id, children }: LinkProps) {
  return (
    <Link
      to={`${listPath}/${id}/relationships`}
      className="text-primary-text underline underline-offset-2"
    >
      {children}
    </Link>
  )
}

// The rule, with the other entity's name as the way to it. Through an entity in between, the rule
// is about what that one leads to.
function Sentence({ entity, relationship, listPath }: Props) {
  const { type, entityId, entityName, reverseName, leadsTo } = relationship
  const isUnknown = !entityName
  if (isUnknown) {
    return <p>The other entity could not be found.</p>
  }

  const target = leadsTo ?? { entityId, entityName }
  const isSelf = target.entityId === entity.id
  const { lead, noun } = sentenceOf(type, entity.name, target.entityName, isSelf)

  const isHalf = !reverseName

  return (
    <>
      <p>
        {lead}{' '}
        <EntityLink listPath={listPath} id={target.entityId}>
          {noun}
        </EntityLink>
        {leadsTo && (
          <>
            , through{' '}
            <EntityLink listPath={listPath} id={entityId}>
              {entityName}
            </EntityLink>
          </>
        )}
      </p>
      {isHalf && <p className={muted}>The other side is missing. Remove it and add it again.</p>}
    </>
  )
}

export function RelationshipRow(props: Props) {
  const { relationship, from, onEdit } = props
  const { name, schemaName, description } = relationship

  return (
    <li className="flex items-center gap-3 border-b py-3">
      <div className="min-w-0 flex-1 wrap-anywhere">
        <p className="flex flex-wrap items-baseline gap-x-2">
          <span className="font-semibold">{name ?? schemaName}</span>
          <span className={muted}>{schemaName}</span>
          {from && <FromTag base={from} />}
        </p>
        <Sentence {...props} />
        {description && <p className={muted}>{description}</p>}
      </div>
      {onEdit && (
        <Button type="button" variant="outline" className="max-md:h-11" onClick={onEdit}>
          Edit<span className="sr-only"> {name ?? schemaName}</span>
        </Button>
      )}
    </li>
  )
}
