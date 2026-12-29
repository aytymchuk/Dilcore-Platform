import type { RouteObject } from 'react-router'

import { LoginFailedPage } from '@/features/identity/login-failed'
import { RequireNoProfile, RequireProfile } from '@/features/identity/profile'
import { RequireSession } from '@/features/identity/session'
import { NotFoundState } from '@/shared/states/NotFoundState'

import { AdminError } from './AdminError'
import { AdminRoute } from './AdminRoute'
import { HomeRoute } from './HomeRoute'
import { MainLayout } from './layouts/MainLayout'
import { WorkspaceLayout } from './layouts/WorkspaceLayout'
import { RegisterRoute } from './RegisterRoute'
import { RouteError } from './RouteError'
import { WorkspaceRoute } from './WorkspaceRoute'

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
      // Outside the guard, so that a failed sign-in cannot start another one.
      { path: '/login-failed', Component: LoginFailedPage },
      {
        Component: RequireSession,
        children: [
          {
            Component: RequireNoProfile,
            children: [{ path: '/register', Component: RegisterRoute }],
          },
          {
            Component: RequireProfile,
            children: [
              {
                Component: MainLayout,
                children: withFallbacks([{ path: '/', Component: HomeRoute }]),
              },
              {
                path: '/workspaces/:tenant',
                Component: WorkspaceLayout,
                children: withFallbacks([
                  { index: true, Component: WorkspaceRoute },
                  { path: 'admin/*', Component: AdminRoute, ErrorBoundary: AdminError },
                ]),
              },
            ],
          },
        ],
      },
    ],
  },
]
