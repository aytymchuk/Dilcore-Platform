import { useMutation, useQuery } from '@tanstack/react-query'

import { useServices } from '@/shared/di/ServicesProvider'
import type { RequestType } from '@/shared/mediator/requestType'
import type { Result } from '@/shared/result/result'

import { RequestError } from './RequestError'

// TanStack Query reports failures as thrown errors.
function unwrap<T>(result: Result<T>): T {
  if (!result.ok) {
    throw new RequestError(result.errors)
  }

  return result.value
}

export function useRequestQuery<TInput, TOutput>(
  type: RequestType<TInput, TOutput>,
  input: TInput,
  { sharedByTenants = false } = {},
) {
  const { mediator, getTenant } = useServices()
  const tenant = sharedByTenants ? null : (getTenant() ?? null)

  return useQuery({
    // The tenant is part of the key, so that one workspace never shows another's data.
    queryKey: [type.name, tenant, input],
    queryFn: async ({ signal }) => unwrap(await mediator.send(type, input, signal)),
  })
}

export function useRequestCommand<TInput, TOutput>(type: RequestType<TInput, TOutput>) {
  const { mediator } = useServices()

  return useMutation({
    mutationFn: async (input: TInput) => unwrap(await mediator.send(type, input)),
  })
}
