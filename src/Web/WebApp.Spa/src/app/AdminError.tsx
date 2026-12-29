import { useServices } from '@/shared/di/ServicesProvider'
import { ErrorState } from '@/shared/states/ErrorState'

// Admin code that did not arrive is remembered as failed, so only a reload asks for it again.
export function AdminError() {
  const { reloadPage } = useServices()

  return <ErrorState message="This page could not be shown." onRetry={reloadPage} />
}
