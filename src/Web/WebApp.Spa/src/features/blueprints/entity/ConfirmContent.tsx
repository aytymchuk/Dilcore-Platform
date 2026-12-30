import { useId } from 'react'

import { FormHeader } from '@/shared/forms/FormHeader'
import { Button } from '@/shared/ui/button'

type Props = {
  title: string
  intro: string
  keep: string
  confirm: string
  onKeep: () => void
  onConfirm: () => void
}

// What a popup shows that asks before something typed or saved is lost.
export function ConfirmContent({ title, intro, keep, confirm, onKeep, onConfirm }: Props) {
  const titleId = useId()
  const introId = useId()

  return (
    <>
      <FormHeader title={title} intro={intro} titleId={titleId} introId={introId} />
      <div className="flex justify-end gap-2 px-4 py-3 md:px-6">
        <Button type="button" variant="outline" className="max-md:h-11" autoFocus onClick={onKeep}>
          {keep}
        </Button>
        <Button type="button" variant="destructive" className="max-md:h-11" onClick={onConfirm}>
          {confirm}
        </Button>
      </div>
    </>
  )
}
