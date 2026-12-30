import { useId } from 'react'

import { FormHeader } from '@/shared/forms/FormHeader'
import { Button } from '@/shared/ui/button'
import { Dialog, DialogClose, DialogContent } from '@/shared/ui/dialog'

import type { DraftField } from './fieldDraft'
import { fieldTypes } from './fieldTypes'

type Props = {
  field: DraftField
  schemaName: string
  onClose: () => void
  onCloseAutoFocus: (event: Event) => void
}

function Value({ label, value }: { label: string; value: string }) {
  return (
    <div className="grid gap-1">
      <dt className="text-sm font-medium">{label}</dt>
      <dd className="break-all">{value}</dd>
    </div>
  )
}

// One field, for a person who may look and change nothing.
export function FieldDetails({ field, schemaName, onClose, onCloseAutoFocus }: Props) {
  const titleId = useId()
  const introId = useId()

  return (
    <Dialog open onOpenChange={onClose}>
      <DialogContent className="md:max-w-[620px]" onCloseAutoFocus={onCloseAutoFocus}>
        <FormHeader
          title={field.name}
          intro="You can look around here. Ask the workspace owner if you need to change something."
          titleId={titleId}
          introId={introId}
        />
        <dl className="grid min-h-0 gap-4 overflow-y-auto px-4 py-4 md:px-6">
          <Value label="Schema name" value={schemaName} />
          <Value label="Type" value={fieldTypes[field.type].label} />
          <Value label="Description" value={field.description || 'None'} />
        </dl>
        <div className="flex shrink-0 justify-end border-t px-4 py-3 md:px-6">
          <DialogClose asChild>
            <Button type="button" variant="outline" className="max-md:h-11">
              Close
            </Button>
          </DialogClose>
        </div>
      </DialogContent>
    </Dialog>
  )
}
