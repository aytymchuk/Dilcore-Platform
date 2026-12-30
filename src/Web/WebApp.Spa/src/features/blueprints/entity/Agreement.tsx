import { useId } from 'react'

type Props = { isAgreed: boolean; onChange: (isAgreed: boolean) => void }

// The tick box of a removal that cannot be undone.
export function Agreement({ isAgreed, onChange }: Props) {
  const id = useId()

  return (
    <div className="flex items-center gap-3">
      <input
        id={id}
        type="checkbox"
        required
        className="size-4 accent-primary"
        checked={isAgreed}
        onChange={(event) => onChange(event.target.checked)}
      />
      <label htmlFor={id} className="text-sm font-medium">
        I understand that this cannot be undone
      </label>
    </div>
  )
}
