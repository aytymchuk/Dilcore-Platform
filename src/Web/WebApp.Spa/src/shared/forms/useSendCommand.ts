import { useRef } from 'react'

import { useRequestCommand } from '@/shared/data/useRequest'
import { useServices } from '@/shared/di/ServicesProvider'
import { useIsSlow } from '@/shared/loading/useIsSlow'
import { mayBeDone } from '@/shared/mediator/errorToastBehavior'
import type { RequestType } from '@/shared/mediator/requestType'
import type { ToastAction } from '@/shared/notifications/notifier'

type Options<TInput, TOutput> = {
  successMessage: string
  successDetail?: (input: TInput) => string
  // Offered on the success toast.
  successAction?: (output: TOutput) => ToastAction
  onSuccess?: (output: TOutput) => void
  // The mediator has told the person already. This is for what the page does about it.
  onError?: (error: Error) => void
  onSettled?: () => void
}

// What a form and a button that changes data have in common: it is sent once at a time, success
// gets a toast, and after a while the wait can be given up. Failures get theirs from the mediator.
export function useSendCommand<TInput, TOutput>(
  type: RequestType<TInput, TOutput>,
  options: Options<TInput, TOutput>,
) {
  const { successMessage, successDetail, successAction, onSuccess, onError, onSettled } = options
  const { notifier } = useServices()
  const command = useRequestCommand(type)
  // Known at once, also for a second click before the next render.
  const sending = useRef(false)
  const canCancel = useIsSlow(command.isPending ? command.submittedAt : undefined)

  function succeed(input: TInput, output: TOutput) {
    const action = successAction?.(output)
    notifier.success(successMessage, successDetail?.(input), ...(action ? [action] : []))
    onSuccess?.(output)
  }

  function settle() {
    sending.current = false
    onSettled?.()
  }

  function send(input: TInput) {
    if (sending.current) {
      return
    }

    sending.current = true
    command.mutate(input, {
      onSuccess: (output) => succeed(input, output),
      onError,
      onSettled: settle,
    })
  }

  // Forgets the last attempt, and gives up one that is under way.
  function reset() {
    sending.current = false
    command.cancel()
  }

  function cancel() {
    reset()
    notifier.error(mayBeDone)
  }

  return { send, cancel, reset, canCancel, isSending: command.isPending, error: command.error }
}
