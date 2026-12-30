import { useId } from 'react'

import { bothSentences, type RelationshipType, rulesFor, textOf } from './relationshipSentences'

type Props = {
  entity: string
  other: string
  isSelf: boolean
  value?: RelationshipType
  onChange: (type: RelationshipType) => void
}

type ChoiceProps = Props & { type: RelationshipType; name: string }

// The rule as a sentence, and as it reads from the other end.
function Choice({ type, name, entity, other, isSelf, value, onChange }: ChoiceProps) {
  const id = useId()
  const [forward, reverse] = bothSentences(type, entity, other, isSelf).map(textOf)

  return (
    <label className="flex cursor-pointer gap-3 rounded-md border p-3 has-checked:border-primary has-checked:bg-primary/10">
      <input
        type="radio"
        name={name}
        className="mt-1 size-4 shrink-0 accent-primary"
        aria-labelledby={`${id}-forward`}
        aria-describedby={`${id}-reverse`}
        checked={value === type}
        onChange={() => onChange(type)}
      />
      <span className="min-w-0 wrap-anywhere">
        <span id={`${id}-forward`} className="block font-medium">
          {forward}
        </span>
        {/* Both ends of one to one with itself read the same. */}
        <span id={`${id}-reverse`} className="block text-muted-foreground">
          {reverse === forward ? null : reverse}
        </span>
      </span>
    </label>
  )
}

// The rules to choose from. None is chosen at first.
export function RuleChoices(props: Props) {
  const name = useId()

  return (
    <fieldset className="grid gap-2">
      <legend className="mb-2 text-sm font-medium">How are they connected?</legend>
      {rulesFor(props.isSelf).map((type) => (
        <Choice key={type} {...props} type={type} name={name} />
      ))}
    </fieldset>
  )
}
