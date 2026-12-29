import type { QueryClient } from '@tanstack/react-query'

import { getPermissions, reloadPermissions } from '@/features/identity/permissions'
import { createLoginRedirect } from '@/shared/auth/loginRedirect'
import { createQueryClient } from '@/shared/data/queryClient'
import type { RegisterFeature, Services } from '@/shared/di/services'
import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { forbiddenBehavior } from '@/shared/mediator/forbiddenBehavior'
import { loginBehavior } from '@/shared/mediator/loginBehavior'
import { Mediator } from '@/shared/mediator/mediator'
import { retryBehavior } from '@/shared/mediator/retryBehavior'
import { createMenuStore } from '@/shared/navigation/menuStore'
import { quietWhileLeaving } from '@/shared/notifications/quietWhileLeaving'
import { toastNotifier } from '@/shared/notifications/toastNotifier'
import { tenantFromPath } from '@/shared/tenancy/tenantFromPath'
import { createSystemTheme } from '@/shared/theme/systemTheme'
import { createThemeStore } from '@/shared/theme/themeStore'

import { featureRegistrations } from './features'

export type ServiceOverrides = Partial<Services> & {
  fetch?: typeof fetch
  getPath?: () => string
  features?: RegisterFeature[]
}

function browserLogin() {
  return createLoginRedirect({
    assign: (url) => window.location.assign(url),
    getPath: () => window.location.pathname + window.location.search + window.location.hash,
    getStorage: () => window.sessionStorage,
    now: () => Date.now(),
  })
}

function permissionsReload(queryClient: QueryClient, getTenant: Services['getTenant']) {
  const reload = (tenant: string) => reloadPermissions(queryClient, tenant)

  return forbiddenBehavior({ permissions: getPermissions, getTenant, reload })
}

// The composition root: every service is created here, and tests replace the ones they need.
export function createServices(overrides: ServiceOverrides = {}): Services {
  const {
    fetch = (input, init) => window.fetch(input, init),
    getPath = () => window.location.pathname,
    features = featureRegistrations,
  } = overrides

  const getTenant = overrides.getTenant ?? (() => tenantFromPath(getPath()))
  const api = overrides.api ?? createApiClient({ fetch, getTenant })
  // The BFF's own endpoints belong to no tenant.
  const bff = createApiClient({ fetch, getTenant: () => undefined, basePath: '/bff' })
  const notifier = overrides.notifier ?? quietWhileLeaving(window, toastNotifier)
  const login = overrides.login ?? browserLogin()
  const queryClient = overrides.queryClient ?? createQueryClient()
  // The login behavior runs inside the toast one, so a redirect shows no error. Retries are
  // innermost, so that only the last attempt is reported.
  const mediator =
    overrides.mediator ??
    new Mediator([
      errorToastBehavior(notifier),
      loginBehavior(login),
      permissionsReload(queryClient, getTenant),
      retryBehavior(),
    ])

  features.forEach((register) => register(mediator, { api, bff }))

  return {
    api,
    mediator,
    notifier,
    login,
    getTenant,
    queryClient,
    themeStore: overrides.themeStore ?? createThemeStore(() => window.localStorage),
    systemTheme: overrides.systemTheme ?? createSystemTheme((query) => window.matchMedia(query)),
    menuStore: overrides.menuStore ?? createMenuStore(() => window.localStorage),
    reloadPage: overrides.reloadPage ?? (() => window.location.reload()),
  }
}
