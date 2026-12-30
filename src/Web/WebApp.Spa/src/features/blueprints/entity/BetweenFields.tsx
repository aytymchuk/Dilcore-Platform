import { useId } from 'react'

import { Field } from '@/shared/forms/Field'
import { Input } from '@/shared/ui/input'

import { manyExplanation, type Pair } from './relationshipNames'
import { SchemaNameLine } from './SchemaNameLine'
import type { Between } from './useBetween'

function Explanation({ pair, between }: { pair: Pair; between: string }) {
  const { why, after } = manyExplanation(pair, between)

  return (
    <div className="grid gap-1 rounded-md border bg-primary/10 p-3 wrap-anywhere">
      <p className="font-semibold">We will create an entity in between</p>
      <p>{why}</p>
      <p>{after} You can add fields to it later, such as Quantity or Price.</p>
    </div>
  )
}

// Says that there will be an entity in between, and what it is called.
export function BetweenFields({ pair, between }: { pair: Pair; between: Between }) {
  const id = useId()
  const { name, errors, isSuggested, schemaName, change } = between

  return (
    <>
      <Explanation pair={pair} between={name} />
      <Field
        id={id}
        label="Name of the entity in between"
        mark={isSuggested ? 'Suggested' : undefined}
        errors={errors.name}
      >
        {(control) => (
          <Input
            {...control}
            required
            autoComplete="off"
            className="max-md:h-11"
            value={name}
            onChange={(event) => change({ name: event.target.value })}
          />
        )}
      </Field>
      <SchemaNameLine
        {...schemaName}
        errors={errors.schemaName}
        onType={(value) => change({ schemaName: value })}
      />
    </>
  )
}
