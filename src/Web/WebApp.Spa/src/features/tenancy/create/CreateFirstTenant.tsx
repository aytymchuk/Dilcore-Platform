import { CancelButton } from '@/shared/forms/CancelButton'
import { hasFinePointer } from '@/shared/forms/hasFinePointer'
import { LoadingButton } from '@/shared/forms/LoadingButton'
import { FirstStepArea } from '@/shared/states/FirstStepArea'

import { CreateTenantForm } from './CreateTenantForm'
import { useCreateTenantForm } from './useCreateTenantForm'

type Props = { onCreated: (systemName: string) => void; onSettled: () => void }

function FirstTenantActions({ form }: { form: ReturnType<typeof useCreateTenantForm> }) {
  return (
    <>
      <LoadingButton
        type="submit"
        className="max-md:h-11 md:flex-1"
        isLoading={form.isSending}
        loadingLabel="Creating"
      >
        Create workspace
      </LoadingButton>
      {form.canCancel && <CancelButton onClick={form.cancel} />}
    </>
  )
}

// The page of a person without any workspace: the form itself, without a popup.
export function CreateFirstTenant({ onCreated, onSettled }: Props) {
  const form = useCreateTenantForm({
    onSuccess: ({ systemName }) => onCreated(systemName),
    onSettled,
  })

  return (
    <FirstStepArea>
      <CreateTenantForm
        title="Create your first workspace"
        form={form}
        startsInName={hasFinePointer()}
        actions={<FirstTenantActions form={form} />}
      />
    </FirstStepArea>
  )
}
