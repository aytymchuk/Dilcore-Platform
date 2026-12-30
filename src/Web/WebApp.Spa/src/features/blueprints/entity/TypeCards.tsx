import { cn } from 'cn'

import { type FieldType, fieldTypeNames, fieldTypes, holdsFields, maxDepth } from './fieldTypes'

type Props = {
  value: FieldType
  // The level of the field, from 1. Nothing can be held below the last one.
  depth: number
  onChange: (type: FieldType) => void
}

type CardProps = Omit<Props, 'depth'> & { type: FieldType }

function Card({ type, value, onChange }: CardProps) {
  const { label, explanation, icon: Icon } = fieldTypes[type]

  return (
    <label
      className={cn(
        'flex cursor-pointer items-start gap-2 rounded-md border px-3 py-2',
        value === type && 'border-primary bg-primary/10',
      )}
    >
      <input
        type="radio"
        name="type"
        className="mt-1 accent-primary"
        checked={value === type}
        onChange={() => onChange(type)}
      />
      <Icon aria-hidden="true" className="mt-px size-[18px] shrink-0 text-primary-text" />
      <span>
        <span className="block font-medium">{label}</span>
        <span className="block text-[13px] text-muted-foreground">{explanation}</span>
      </span>
    </label>
  )
}

export function TypeCards({ value, depth, onChange }: Props) {
  const offered = fieldTypeNames.filter((type) => depth < maxDepth || holdsFields(type) === false)

  return (
    <fieldset>
      <legend className="mb-1 font-medium">Type</legend>
      <div className="grid gap-2 md:grid-cols-2">
        {offered.map((type) => (
          <Card key={type} type={type} value={value} onChange={onChange} />
        ))}
      </div>
    </fieldset>
  )
}
