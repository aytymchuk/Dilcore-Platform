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
  errors?: string[]
  // One short line of advice, below the control.
  hint?: string
  children: (control: ControlProps) => ReactNode
}

// A label, the control and its messages, tied together for screen readers.
export function Field({ id, label, errors, hint, children }: Props) {
  const errorId = errors ? `${id}-error` : undefined
  const hintId = hint ? `${id}-hint` : undefined
  // The error is read first.
  const describedBy = [errorId, hintId].filter(Boolean).join(' ') || undefined

  return (
    <div className="grid gap-2">
      <Label htmlFor={id}>{label}</Label>
      {children({ id, 'aria-invalid': errors !== undefined, 'aria-describedby': describedBy })}
      {hint && (
        <p id={hintId} className="text-sm text-muted-foreground">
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
