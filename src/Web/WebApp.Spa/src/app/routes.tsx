import type { RouteObject } from 'react-router'

import { HomePage } from '@/features/system/home'
import { NotFoundState } from '@/shared/states/NotFoundState'

import { MainLayout } from './layouts/MainLayout'
import { WorkspaceLayout } from './layouts/WorkspaceLayout'
import { RouteError } from './RouteError'
import { WorkspacePlaceholder } from './WorkspacePlaceholder'

// The inner error boundary keeps the layout on screen when a page fails.
function withFallbacks(pages: RouteObject[]): RouteObject[] {
  return [
    { ErrorBoundary: RouteError, children: [...pages, { path: '*', Component: NotFoundState }] },
  ]
}

export const routes: RouteObject[] = [
  {
    ErrorBoundary: RouteError,
    children: [
      { Component: MainLayout, children: withFallbacks([{ path: '/', Component: HomePage }]) },
      {
        path: '/workspaces/:tenant',
        Component: WorkspaceLayout,
        children: withFallbacks([{ index: true, Component: WorkspacePlaceholder }]),
      },
    ],
  },
]
