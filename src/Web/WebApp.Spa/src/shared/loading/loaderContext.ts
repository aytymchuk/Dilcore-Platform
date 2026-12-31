import { createContext } from 'react'

export type ScreenRequest = { title?: string; onCancel?: () => void }

// Returns how to withdraw the request.
export type AskForLoader = (request: ScreenRequest) => () => void

export const LoaderContext = createContext<AskForLoader | null>(null)

// Whether the loader covers the screen, so that nothing under it can take the focus.
export const CoveredContext = createContext(false)

// Whether the app is still opening: no page has been ready since it started.
export const OpeningContext = createContext(false)
