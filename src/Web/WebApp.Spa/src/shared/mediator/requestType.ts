export type RequestKind = 'query' | 'command'

export type RequestType<TInput, TOutput> = {
  readonly kind: RequestKind
  readonly name: string
  // The form shows the field errors next to its fields, so they get no toast.
  readonly showsFieldErrors?: boolean
  // Never set. It carries the input and output types from the definition to `send`.
  readonly types?: (input: TInput) => TOutput
}

export function defineQuery<TInput, TOutput>(name: string): RequestType<TInput, TOutput> {
  return { kind: 'query', name }
}

export function defineCommand<TInput, TOutput>(
  name: string,
  { showsFieldErrors = false } = {},
): RequestType<TInput, TOutput> {
  return { kind: 'command', name, showsFieldErrors }
}
