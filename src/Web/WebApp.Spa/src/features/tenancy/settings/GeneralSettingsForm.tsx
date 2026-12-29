import { CancelButton } from '@/shared/forms/CancelButton'
import { LeaveGuard } from '@/shared/forms/LeaveGuard'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'
import { useServices } from '@/shared/di/ServicesProvider'

import { GeneralSettingsFields } from './GeneralSettingsFields'
import { OutdatedNotice } from './OutdatedNotice'
import { useGeneralSettingsForm } from './useGeneralSettingsForm'
import type { WorkspaceSettings } from './workspaceSettings'

type Props = {
  latest: WorkspaceSettings
  // Asks the server for the workspace again.
  reload: () => Promise<{ data?: WorkspaceSettings; error: Error | null }>
  isReloading: boolean
  onSaved: () => void
}

export function GeneralSettingsForm({ latest, reload, isReloading, onSaved }: Props) {
  const { notifier } = useServices()
  const form = useGeneralSettingsForm(latest, onSaved)

  async function loadLatest() {
    const { data, error } = await reload()
    if (error) {
      notifier.error('The latest version was not loaded', error.message)
      return
    }

    if (data) {
      form.moveTo(data)
    }
  }

  return (
    <>
      <LockableForm
        eyebrow="Workspace"
        title="General"
        intro="Keep the name and description up to date, so that your team knows what this workspace is for."
        className="max-w-[560px]"
        onSubmit={form.submit}
        isLocked={form.isSending}
        isSlow={form.canCancel}
        ifCancelled="the changes may still be saved"
        actions={
          <>
            {form.canCancel && <CancelButton className="max-md:h-11" onClick={form.cancel} />}
            <LoadingButton
              type="submit"
              className="max-md:h-11"
              isLoading={form.isSending}
              isUnavailable={form.canSave === false && form.isSending === false}
              loadingLabel="Saving"
            >
              Save changes
            </LoadingButton>
          </>
        }
      >
        {form.isOutdated && (
          <OutdatedNotice isLoading={isReloading} onLoad={() => void loadLatest()} />
        )}
        <GeneralSettingsFields
          values={form.values}
          errors={form.errors}
          change={form.change}
          systemName={latest.systemName}
        />
      </LockableForm>
      <LeaveGuard isDirty={form.isDirty} />
    </>
  )
}
