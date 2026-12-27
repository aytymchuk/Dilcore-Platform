import { QueryClient } from '@tanstack/react-query'

export function createQueryClient() {
  // Retrying is left to the user, so that each failure shows one toast.
  // 'always' turns being offline into an error instead of a request that waits forever.
  return new QueryClient({
    defaultOptions: {
      queries: { retry: false, refetchOnWindowFocus: false, networkMode: 'always' },
      mutations: { networkMode: 'always' },
    },
  })
}
