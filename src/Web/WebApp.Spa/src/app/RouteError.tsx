import { useLocation, useNavigate } from 'react-router'

import { ErrorState } from '@/shared/states/ErrorState'

export function RouteError() {
  const location = useLocation()
  const navigate = useNavigate()

  // Navigating to the same address clears the router's error and renders the page again.
  const retry = () => void navigate(location, { replace: true })

  return <ErrorState message="This page could not be shown." onRetry={retry} />
}
