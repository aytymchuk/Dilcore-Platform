import { Link } from 'react-router'

import { Button } from '@/shared/ui/button'

import type { Entity } from './entity'
import type { Relationship } from './relationships'
import { sentenceOf } from './relationshipSentences'

type Props = {
  entity: Entity
  relationship: Relationship
  listPath: string
  // Left out for a person who may only look.
  onEdit?: () => void
}

const muted = 'text-[13px] text-muted-foreground'

// The rule, with the other entity's name as the way to it.
function Sentence({ entity, relationship, listPath }: Props) {
  const { type, entityId, entityName, reverseName } = relationship
  const isUnknown = !entityName
  if (isUnknown) {
    return <p>The other entity could not be found.</p>
  }

  const { lead, noun } = sentenceOf(type, entity.name, entityName, entityId === entity.id)

  const isHalf = !reverseName

  return (
    <>
      <p>
        {lead}{' '}
        <Link
          to={`${listPath}/${entityId}/relationships`}
          className="text-primary-text underline underline-offset-2"
        >
          {noun}
        </Link>
      </p>
      {isHalf && <p className={muted}>The other side is missing. Remove it and add it again.</p>}
    </>
  )
}

export function RelationshipRow(props: Props) {
  const { relationship, onEdit } = props
  const { name, schemaName, description } = relationship

  return (
    <li className="flex items-center gap-3 border-b py-3">
      <div className="min-w-0 flex-1 wrap-anywhere">
        <p className="flex flex-wrap items-baseline gap-x-2">
          <span className="font-semibold">{name ?? schemaName}</span>
          <span className={muted}>{schemaName}</span>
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
