import type { Entity } from './entity'

type Props = { entity: Entity; isViewOnly: boolean }

function emptyTitle(isViewOnly: boolean) {
  return isViewOnly ? 'No fields yet' : 'Add the first field'
}

// The fields are only counted until they can be edited here.
export function FieldsSection({ entity, isViewOnly }: Props) {
  const { name, fieldCount } = entity
  if (fieldCount > 0) {
    return <p>{fieldCount === 1 ? '1 field' : `${fieldCount} fields`}</p>
  }

  return (
    <div className="grid gap-1">
      <h2 className="text-lg font-semibold">{emptyTitle(isViewOnly)}</h2>
      <p className="break-words text-muted-foreground">
        Fields hold what you want to know about each {name.toLowerCase()}, such as its number, date
        and total.
      </p>
    </div>
  )
}
