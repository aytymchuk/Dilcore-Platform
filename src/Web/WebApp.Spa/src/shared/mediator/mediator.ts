import type { Result } from '@/shared/result/result'

import type { RequestType } from './requestType'

export type Handler<TInput, TOutput> = (
  input: TInput,
  signal?: AbortSignal,
) => Promise<Result<TOutput>>

export type BehaviorContext = {
  type: Pick<
    RequestType<unknown, unknown>,
    'kind' | 'name' | 'showsFieldErrors' | 'failureTitle' | 'isShownByForm'
  >
  input: unknown
  signal?: AbortSignal
}

export type Behavior = (
  context: BehaviorContext,
  next: () => Promise<Result<unknown>>,
) => Promise<Result<unknown>>

export class Mediator {
  readonly #handlers = new Map<string, Handler<unknown, unknown>>()
  readonly #behaviors: Behavior[]

  // The first behavior is the outermost one.
  constructor(behaviors: Behavior[] = []) {
    this.#behaviors = behaviors
  }

  register<TInput, TOutput>(type: RequestType<TInput, TOutput>, handler: Handler<TInput, TOutput>) {
    if (this.#handlers.has(type.name)) {
      throw new Error(`A handler for "${type.name}" is already registered.`)
    }

    this.#handlers.set(type.name, handler as Handler<unknown, unknown>)
  }

  async send<TInput, TOutput>(
    type: RequestType<TInput, TOutput>,
    input: TInput,
    signal?: AbortSignal,
  ): Promise<Result<TOutput>> {
    const handler = this.#handlers.get(type.name)

    if (!handler) {
      throw new Error(`No handler for "${type.name}".`)
    }

    const context = { type, input, signal }
    const pipeline = this.#behaviors.reduceRight<() => Promise<Result<unknown>>>(
      (next, behavior) => () => behavior(context, next),
      () => handler(input, signal),
    )

    return (await pipeline()) as Result<TOutput>
  }
}
