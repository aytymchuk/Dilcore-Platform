import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { Button } from '@/shared/ui/button'

type Props = {
  command: { isSending: boolean; canCancel: boolean; cancel: () => void }
  onBack: () => void
}

// The buttons of the second step.
export function NamesActions({ command, onBack }: Props) {
  const { isSending, canCancel, cancel } = command

  return (
    <>
      <Button
        type="button"
        variant="outline"
        className="max-md:h-11"
        disabled={isSending && canCancel === false}
        onClick={() => {
          if (isSending) {
            cancel()
          }

          onBack()
        }}
      >
        Back
      </Button>
      {canCancel && <CancelButton className="max-md:h-11" onClick={cancel} />}
      <LoadingButton
        type="submit"
        className="max-md:h-11"
        isLoading={isSending}
        loadingLabel="Adding"
      >
        Add relationship
      </LoadingButton>
    </>
  )
}
