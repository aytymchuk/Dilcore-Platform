import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'

import { genericErrorMessage, RequestError } from '@/shared/data/RequestError'

import { ErrorState } from './ErrorState'
import { LoadingState } from './LoadingState'

// Only request failures have a message written for users.
function userMessage(error: Error) {
  return error instanceof RequestError ? error.message : genericErrorMessage
}

export function QueryState<T>({
  query,
  children,
}: {
  query: UseQueryResult<T>
  children: (data: T) => ReactNode
}) {
  if (query.isPending) {
    return <LoadingState />
  }

  if (query.isError) {
    return <ErrorState message={userMessage(query.error)} onRetry={() => void query.refetch()} />
  }

  return children(query.data)
}
