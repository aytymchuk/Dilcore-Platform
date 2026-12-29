import type { AppError } from '@/shared/result/result'

export type RequestKind = 'query' | 'command'

export type RequestType<TInput, TOutput> = {
  readonly kind: RequestKind
  readonly name: string
  // The form shows the field errors next to its fields, so they get no toast.
  readonly showsFieldErrors?: boolean
  // What did not happen when a command fails, as the title of its toast.
  readonly failureTitle?: string
  // A failure that the form explains itself, so it gets no toast either.
  readonly isShownByForm?: (error: AppError) => boolean
  // Never set. It carries the input and output types from the definition to `send`.
  readonly types?: (input: TInput) => TOutput
}

export function defineQuery<TInput, TOutput>(name: string): RequestType<TInput, TOutput> {
  return { kind: 'query', name }
}

export function defineCommand<TInput, TOutput>(
  name: string,
  options: Pick<
    RequestType<TInput, TOutput>,
    'showsFieldErrors' | 'failureTitle' | 'isShownByForm'
  > = {},
): RequestType<TInput, TOutput> {
  return { kind: 'command', name, showsFieldErrors: false, ...options }
}
