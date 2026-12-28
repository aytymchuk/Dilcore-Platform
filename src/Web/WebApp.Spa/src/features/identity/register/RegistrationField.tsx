import type { ComponentProps } from 'react'

import { Input } from '@/shared/ui/input'
import { Label } from '@/shared/ui/label'

type Props = ComponentProps<typeof Input> & { id: string; label: string; errors?: string[] }

export function RegistrationField({ id, label, errors, ...input }: Props) {
  const errorId = errors ? `${id}-error` : undefined

  return (
    <div className="grid gap-2">
      <Label htmlFor={id}>{label}</Label>
      <Input
        id={id}
        aria-invalid={errors !== undefined}
        aria-describedby={errorId}
        required
        {...input}
      />
      {errors && (
        <p id={errorId} className="text-sm text-destructive">
          {errors.join(' ')}
        </p>
      )}
    </div>
  )
}
