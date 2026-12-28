import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'

import { genericErrorMessage, isRefused, RequestError } from '@/shared/data/RequestError'
import { ErrorCodes } from '@/shared/result/result'

import { AccessDeniedState } from './AccessDeniedState'
import { CancelledState } from './CancelledState'
import { ErrorState } from './ErrorState'
import { LoadingState } from './LoadingState'

// Only request failures have a message written for users.
function userMessage(error: Error) {
  return error instanceof RequestError ? error.message : genericErrorMessage
}

// The browser is about to leave for the sign-in page.
function isSigningIn(error: Error | null) {
  return error instanceof RequestError && error.errors.some((e) => e.code === ErrorCodes.signingIn)
}

export function QueryState<T>({
  query,
  children,
}: {
  query: UseQueryResult<T> & { cancel?: () => void }
  children: (data: T) => ReactNode
}) {
  // Cancelling leaves a query with no data and nothing under way.
  const isCancelled = query.isPending && query.fetchStatus === 'idle'
  if (isCancelled) {
    return <CancelledState onRetry={() => void query.refetch()} />
  }

  if (query.isPending) {
    return <LoadingState onCancel={query.cancel} />
  }

  if (isSigningIn(query.error)) {
    return <LoadingState />
  }

  if (isRefused(query.error)) {
    return <AccessDeniedState />
  }

  if (query.isError) {
    return <ErrorState message={userMessage(query.error)} onRetry={() => void query.refetch()} />
  }

  return children(query.data)
}
