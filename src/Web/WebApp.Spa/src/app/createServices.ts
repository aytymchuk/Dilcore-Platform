import { createQueryClient } from '@/shared/data/queryClient'
import type { RegisterFeature, Services } from '@/shared/di/services'
import { createApiClient } from '@/shared/http/apiClient'
import { errorToastBehavior } from '@/shared/mediator/errorToastBehavior'
import { Mediator } from '@/shared/mediator/mediator'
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

// The composition root: every service is created here, and tests replace the ones they need.
export function createServices(overrides: ServiceOverrides = {}): Services {
  const {
    fetch = (input, init) => window.fetch(input, init),
    getPath = () => window.location.pathname,
    features = featureRegistrations,
  } = overrides

  const getTenant = overrides.getTenant ?? (() => tenantFromPath(getPath()))
  const api = overrides.api ?? createApiClient({ fetch, getTenant })
  const notifier = overrides.notifier ?? toastNotifier
  const mediator = overrides.mediator ?? new Mediator([errorToastBehavior(notifier)])

  features.forEach((register) => register(mediator, { api }))

  return {
    api,
    mediator,
    notifier,
    getTenant,
    queryClient: overrides.queryClient ?? createQueryClient(),
    themeStore: overrides.themeStore ?? createThemeStore(() => window.localStorage),
    systemTheme: overrides.systemTheme ?? createSystemTheme((query) => window.matchMedia(query)),
  }
}
