import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'

import { genericErrorMessage, RequestError } from '@/shared/data/RequestError'
import { ErrorCodes } from '@/shared/result/result'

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
  query: UseQueryResult<T>
  children: (data: T) => ReactNode
}) {
  if (query.isPending || isSigningIn(query.error)) {
    return <LoadingState />
  }

  if (query.isError) {
    return <ErrorState message={userMessage(query.error)} onRetry={() => void query.refetch()} />
  }

  return children(query.data)
}
