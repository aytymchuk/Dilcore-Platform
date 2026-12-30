import type { LoaderTimes } from './bootLoader'
import type { ScreenRequest } from './loaderContext'
import { showAfter, staysFor } from './timings'

export type LoaderState = LoaderTimes & {
  requests: ScreenRequest[]
  title?: string
  hasOpened?: boolean
}

export function initialState(times: LoaderTimes): LoaderState {
  return { ...times, requests: [] }
}

export function withRequest(state: LoaderState, request: ScreenRequest): LoaderState {
  const requests = [...state.requests, request]

  // A request without a title keeps the one that shows, so that a workspace's name stays.
  const title = request.title ?? state.title

  return { ...state, requests, title, since: state.since ?? Date.now() }
}

export function withoutRequest(state: LoaderState, request: ScreenRequest): LoaderState {
  return { ...state, requests: state.requests.filter((other) => other !== request) }
}

function show(state: LoaderState): LoaderState {
  return { ...state, shownAt: Date.now() }
}

// The next loading starts afresh, without the title of this one. Nothing left to wait for also
// means that the app has opened.
function hide(state: LoaderState): LoaderState {
  return { requests: state.requests, hasOpened: true }
}

function left(from: number, duration: number) {
  return Math.max(0, from + duration - Date.now())
}

// What has to happen to the loader next, and in how many milliseconds.
export function nextStep({ requests, since, shownAt }: LoaderState) {
  const isWanted = requests.length > 0

  if (shownAt !== undefined) {
    return isWanted ? undefined : { delay: left(shownAt, staysFor), apply: hide }
  }

  if (since === undefined) {
    return undefined
  }

  return isWanted ? { delay: left(since, showAfter), apply: show } : { delay: 0, apply: hide }
}
