import { cn } from 'cn'
import type { ReactNode } from 'react'

import { Label } from '@/shared/ui/label'

export type ControlProps = {
  id: string
  'aria-invalid': boolean
  'aria-describedby': string | undefined
}

type Props = {
  id: string
  label: string
  // A word beside the label about the value, such as "Suggested".
  mark?: string
  // Advice about this field, shown below it.
  hint?: string
  errors?: string[]
  children: (control: ControlProps) => ReactNode
}

// A label, the control, its hint and its messages, tied together for screen readers.
export function Field({ id, label, mark, hint, errors, children }: Props) {
  const markId = mark ? `${id}-mark` : undefined
  const hintId = hint ? `${id}-hint` : undefined
  const errorId = errors ? `${id}-error` : undefined
  const describedBy = cn(markId, hintId, errorId) || undefined

  return (
    <div className="grid gap-2">
      <div className="flex items-center gap-2">
        <Label htmlFor={id}>{label}</Label>
        {mark && (
          <span id={markId} className="text-[13px] text-muted-foreground">
            {mark}
          </span>
        )}
      </div>
      {children({ id, 'aria-invalid': errors !== undefined, 'aria-describedby': describedBy })}
      {hint && (
        <p id={hintId} className="text-[13px] text-muted-foreground">
          {hint}
        </p>
      )}
      {errors && (
        <p id={errorId} className="text-sm text-destructive">
          {errors.join(' ')}
        </p>
      )}
    </div>
  )
}
