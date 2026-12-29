import { LoadingButton } from '@/shared/forms/LoadingButton'

type Props = { isLoading: boolean; onLoad: () => void }

export function OutdatedNotice({ isLoading, onLoad }: Props) {
  return (
    <div
      role="alert"
      className="flex flex-wrap items-center gap-3 rounded-md border bg-primary/10 p-3"
    >
      <p className="flex-[1_1_16rem]">
        <strong>Not saved.</strong> Someone else changed these settings. Load the latest version to
        continue. We keep what you typed.
      </p>
      <LoadingButton
        type="button"
        className="max-md:h-11"
        isLoading={isLoading}
        loadingLabel="Loading…"
        onClick={onLoad}
      >
        Load latest
      </LoadingButton>
    </div>
  )
}
