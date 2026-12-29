import { useServices } from '@/shared/di/ServicesProvider'
import { CancelButton } from '@/shared/forms/CancelButton'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { LockableForm } from '@/shared/forms/LockableForm'

import type { Entity } from './entity'
import { OutdatedNotice } from './OutdatedNotice'
import { SettingsFields } from './SettingsFields'
import type { SettingsFormState } from './useSettingsForm'

type Props = {
  form: SettingsFormState
  entity: Entity
  // Asks the server for the entity again.
  reload: () => Promise<{ data?: Entity; error: Error | null }>
  isReloading: boolean
}

function Actions({ canCancel, cancel, isSending, canSave }: SettingsFormState) {
  return (
    <>
      {canCancel && <CancelButton className="max-md:h-11" onClick={cancel} />}
      <LoadingButton
        type="submit"
        className="max-md:h-11"
        isLoading={isSending}
        isUnavailable={canSave === false && isSending === false}
        loadingLabel="Saving"
      >
        Save changes
      </LoadingButton>
    </>
  )
}

export function SettingsForm({ form, entity, reload, isReloading }: Props) {
  const { notifier } = useServices()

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
    <LockableForm
      isSection
      title="Settings"
      intro="Keep the name and description clear, so that everyone knows what belongs here."
      className="max-w-[560px]"
      onSubmit={form.submit}
      isLocked={form.isSending}
      isSlow={form.canCancel}
      ifCancelled="the changes may still be saved"
      actions={<Actions {...form} />}
    >
      {form.isOutdated && (
        <OutdatedNotice isLoading={isReloading} onLoad={() => void loadLatest()} />
      )}
      <SettingsFields form={form} entity={entity} />
    </LockableForm>
  )
}
