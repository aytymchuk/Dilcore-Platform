import type { UseQueryResult } from '@tanstack/react-query'
import { type ComponentType, Fragment, type ReactNode } from 'react'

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

type Props<T> = {
  query: UseQueryResult<T> & { cancel?: () => void }
  children: (data: T) => ReactNode
  // What shows while the answer is on its way.
  loading?: (onCancel?: () => void) => ReactNode
  // What surrounds a message that takes the data's place.
  Frame?: ComponentType<{ children: ReactNode }>
  // Says what could not be shown, when that is more than a part of a page.
  errorTitle?: string
  // A list with nothing in it shows this in place of the page.
  empty?: { when: (data: T) => boolean; show: ReactNode }
}

// Kept from before and being asked for again, so it may not be what the server has now.
function isFromBefore({ isFetching, isFetchedAfterMount }: UseQueryResult) {
  return isFetching && isFetchedAfterMount === false
}

function placeholders(onCancel?: () => void) {
  return <LoadingState onCancel={onCancel} />
}

export function QueryState<T>({
  query,
  children,
  loading = placeholders,
  Frame = Fragment,
  errorTitle,
  empty,
}: Props<T>) {
  // Cancelling leaves a query with no data and nothing under way.
  const isCancelled = query.isPending && query.fetchStatus === 'idle'
  if (isCancelled) {
    return (
      <Frame>
        <CancelledState onRetry={() => void query.refetch()} />
      </Frame>
    )
  }

  if (query.isPending) {
    return loading(query.cancel)
  }

  if (isSigningIn(query.error)) {
    return loading()
  }

  if (isRefused(query.error)) {
    return (
      <Frame>
        <AccessDeniedState />
      </Frame>
    )
  }

  if (query.isError) {
    return (
      <Frame>
        <ErrorState
          title={errorTitle}
          message={userMessage(query.error)}
          onRetry={() => void query.refetch()}
        />
      </Frame>
    )
  }

  if (empty?.when(query.data)) {
    // An empty page must not flash before the list.
    return isFromBefore(query) ? loading(query.cancel) : empty.show
  }

  return children(query.data)
}
