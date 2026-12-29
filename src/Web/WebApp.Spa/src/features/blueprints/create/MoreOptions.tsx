import { ChevronDown, ChevronRight } from 'lucide-react'
import { useId, useState } from 'react'

import { Button } from '@/shared/ui/button'

import { BasedOnField } from './BasedOnField'
import type { CreateEntityFormState } from './useCreateEntityForm'

type Props = { workspace: string; form: CreateEntityFormState }

function BaseOnly({ form }: { form: CreateEntityFormState }) {
  const id = useId()

  return (
    <div className="flex gap-3">
      <input
        id={id}
        type="checkbox"
        className="mt-1 size-4 accent-primary"
        aria-describedby={`${id}-hint`}
        checked={form.values.baseOnly === 'yes'}
        onChange={(event) => form.change('baseOnly', event.target.checked ? 'yes' : '')}
      />
      <div>
        <label htmlFor={id} className="text-sm font-medium">
          Use only as a base for other entities
        </label>
        <p id={`${id}-hint`} className="text-[13px] text-muted-foreground">
          It will never have records of its own.
        </p>
      </div>
    </div>
  )
}

export function MoreOptions({ workspace, form }: Props) {
  const [isOpen, setOpen] = useState(false)
  const id = useId()
  const Chevron = isOpen ? ChevronDown : ChevronRight

  return (
    <>
      <Button
        type="button"
        variant="ghost"
        className="justify-self-start"
        aria-expanded={isOpen}
        aria-controls={id}
        onClick={() => setOpen(!isOpen)}
      >
        <Chevron />
        More options
      </Button>
      <div id={id} className="grid gap-4 empty:hidden">
        {isOpen && (
          <>
            <BasedOnField
              workspace={workspace}
              value={form.values.basedOn}
              errors={form.errors.basedOn}
              onChange={(basis) => form.change('basedOn', basis)}
            />
            <BaseOnly form={form} />
          </>
        )}
      </div>
    </>
  )
}
