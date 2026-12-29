import type { QueryClient } from '@tanstack/react-query'

import type { LoginRedirect } from '@/shared/auth/loginRedirect'
import type { ApiClient } from '@/shared/http/apiClient'
import type { Mediator } from '@/shared/mediator/mediator'
import type { MenuStore } from '@/shared/navigation/menuStore'
import type { Notifier } from '@/shared/notifications/notifier'
import type { SystemTheme } from '@/shared/theme/systemTheme'
import type { ThemeStore } from '@/shared/theme/themeStore'

export type Services = {
  api: ApiClient
  mediator: Mediator
  notifier: Notifier
  login: LoginRedirect
  queryClient: QueryClient
  getTenant: () => string | undefined
  themeStore: ThemeStore
  systemTheme: SystemTheme
  menuStore: MenuStore
  // Starts the app again, as a browser refresh does.
  reloadPage: () => void
}

// A slice exports one of these from its index.ts to register its request handlers.
export type RegisterFeature = (
  mediator: Mediator,
  services: { api: ApiClient; bff: ApiClient },
) => void
