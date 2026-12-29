import { useRequestQuery } from '@/shared/data/useRequest'
import { Field } from '@/shared/forms/Field'
import { QueryState } from '@/shared/states/QueryState'

import { getEntityBases } from './createEntity'

type Props = {
  workspace: string
  value: string
  errors?: string[]
  onChange: (id: string) => void
}

function comesWith(count: number, name: string) {
  const fields = count === 1 ? '1 field' : `${count} fields`

  return `It gets the ${fields} of ${name}. This cannot be changed later.`
}

export function BasedOnField({ workspace, value, errors, onChange }: Props) {
  const bases = useRequestQuery(getEntityBases, workspace)

  return (
    <QueryState query={bases}>
      {({ items }) => {
        const chosen = items.find((basis) => basis.id === value)

        return (
          <Field
            id="basedOn"
            label="Based on"
            hint={
              chosen
                ? comesWith(chosen.fieldCount, chosen.name)
                : 'Optional. Start with the fields of another entity.'
            }
            errors={errors}
          >
            {(control) => (
              <select
                {...control}
                className="h-9 w-full rounded-md border border-input bg-background px-3 text-base outline-none focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 max-md:h-11 md:text-sm"
                value={value}
                onChange={(event) => onChange(event.target.value)}
              >
                <option value="">Nothing</option>
                {items.map((basis) => (
                  <option key={basis.id} value={basis.id}>
                    {basis.name}
                  </option>
                ))}
              </select>
            )}
          </Field>
        )
      }}
    </QueryState>
  )
}
