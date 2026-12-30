import { useMutation, useQuery } from '@tanstack/react-query'
import { useState } from 'react'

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
  // `keepPrevious` shows the last answer while one for another input is on its way.
  { sharedByTenants = false, staleTime = 0, keepPrevious = false } = {},
) {
  const { mediator, getTenant, queryClient } = useServices()
  const tenant = sharedByTenants ? null : (getTenant() ?? null)
  // The tenant is part of the key, so that one workspace never shows another's data.
  const queryKey = [type.name, tenant, input]

  // Never the answer of another workspace.
  function previous<T>(data: T, last?: { queryKey: readonly unknown[] }) {
    const isSameTenant = last?.queryKey[1] === tenant

    return isSameTenant ? data : undefined
  }

  const query = useQuery({
    queryKey,
    staleTime,
    placeholderData: keepPrevious ? previous : undefined,
    queryFn: async ({ signal }) => unwrap(await mediator.send(type, input, signal)),
  })
  const cancel = () => void queryClient.cancelQueries({ queryKey, exact: true })

  return Object.assign(query, { cancel })
}

export function useRequestCommand<TInput, TOutput>(type: RequestType<TInput, TOutput>) {
  const { mediator, queryClient } = useServices()
  const [running] = useState(() => new Set<AbortController>())

  async function send(input: TInput) {
    const controller = new AbortController()
    running.add(controller)
    const result = await mediator.send(type, input, controller.signal)
    running.delete(controller)
    // The server may have done it before it heard of the cancel.
    if (controller.signal.aborted) {
      void queryClient.invalidateQueries()
    }

    return unwrap(result)
  }

  const command = useMutation({ mutationFn: send })
  // Stops waiting. It does not undo what the server has already done.
  const cancel = () => {
    running.forEach((controller) => controller.abort())
    command.reset()
  }

  return Object.assign(command, { cancel })
}
