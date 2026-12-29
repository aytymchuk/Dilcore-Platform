import { EmptySection } from '@/shared/states/EmptySection'

import type { Entity } from './entity'

// The fields are only counted until they can be edited here.
export function FieldsSection({ entity }: { entity: Entity }) {
  const { name, fieldCount } = entity
  if (fieldCount > 0) {
    return <p>{fieldCount === 1 ? '1 field' : `${fieldCount} fields`}</p>
  }

  const example = `each ${name.toLowerCase()}, such as its number, date and total`
  return (
    <EmptySection text={`No fields yet. Fields hold what you want to know about ${example}.`} />
  )
}
