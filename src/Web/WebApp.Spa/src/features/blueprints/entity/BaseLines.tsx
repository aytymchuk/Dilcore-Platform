import { Fragment } from 'react'
import { Link } from 'react-router'

import type { Entity } from './entity'

type Props = { entity: Entity; listPath: string }

function EntityLink({ listPath, id, name }: { listPath: string; id: string; name: string }) {
  return (
    <Link
      to={`${listPath}/${id}/fields`}
      className="text-primary-text underline underline-offset-2"
    >
      {name}
    </Link>
  )
}

// What stands before the name at this place in a list such as "A, B and C".
function separator(index: number, count: number) {
  if (index === 0) {
    return ''
  }

  return index === count - 1 ? ' and ' : ', '
}

// What the entity is based on, and which entities are based on it.
export function BaseLines({ entity, listPath }: Props) {
  const { basedOn, derived } = entity

  return (
    <>
      {basedOn?.name && (
        <p className="text-[13px] wrap-anywhere">
          Based on <EntityLink listPath={listPath} {...basedOn} />
        </p>
      )}
      {derived.length > 0 && (
        <p className="text-[13px] wrap-anywhere">
          Base of{' '}
          {derived.map((other, index) => (
            <Fragment key={other.id}>
              {separator(index, derived.length)}
              <EntityLink listPath={listPath} {...other} />
            </Fragment>
          ))}
        </p>
      )}
    </>
  )
}
