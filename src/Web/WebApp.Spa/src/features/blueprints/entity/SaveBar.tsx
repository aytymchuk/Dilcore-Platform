import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { SlowNote } from '@/shared/forms/SlowNote'
import { Button } from '@/shared/ui/button'

import { countText } from './fieldChanges'
import type { FieldsDraft } from './useFieldsDraft'

type Props = { draft: FieldsDraft; isViewOnly: boolean; onDiscard: () => void }

function Buttons({ draft, isViewOnly, onDiscard }: Props) {
  const { isSending, canCancel, cancel, isOutdated } = draft
  // A person who may only look still sees how a save that was already sent goes.
  const showsSave = isViewOnly === false || isSending

  return (
    <>
      <Button
        type="button"
        variant="outline"
        className="max-md:h-11"
        disabled={isSending}
        onClick={onDiscard}
      >
        Discard
      </Button>
      {canCancel && <CancelButton className="max-md:h-11" onClick={cancel} />}
      {showsSave && (
        <LoadingButton
          type="submit"
          className="max-md:h-11"
          isLoading={isSending}
          isUnavailable={isOutdated && isSending === false}
          loadingLabel="Saving"
        >
          Save changes
        </LoadingButton>
      )}
    </>
  )
}

// Stays at the bottom while something is not saved.
export function SaveBar(props: Props) {
  const { draft } = props

  return (
    <div className="sticky bottom-0 z-10 -mx-4 mt-auto -mb-6 border-t bg-card px-4 py-3 md:-mx-8 md:-mb-8 md:px-8">
      <SlowNote
        isSlow={draft.canCancel}
        ifCancelled="the changes may still be saved"
        className="not-empty:pb-3"
      />
      <div className="flex flex-wrap items-center justify-end gap-2">
        <p role="status" className="flex-[1_1_100%] font-medium md:flex-[1_1_200px]">
          {draft.isDirty && countText(draft.counts)}
        </p>
        <Buttons {...props} />
      </div>
    </div>
  )
}
