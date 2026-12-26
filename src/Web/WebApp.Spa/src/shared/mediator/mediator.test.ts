import { expect, test } from 'vitest'

import { failure, success } from '@/shared/result/result'

import { type Behavior, Mediator } from './mediator'
import { defineCommand, defineQuery } from './requestType'

const double = defineQuery<number, number>('test/double')
const save = defineCommand<string, string>('test/save')

function recordingBehavior(label: string, calls: string[]): Behavior {
  return async ({ type }, next) => {
    calls.push(`${label}:before:${type.kind}:${type.name}`)
    const result = await next()
    calls.push(`${label}:after`)
    return result
  }
}

test('Send_RegisteredQuery_ReturnsHandlerResult', async () => {
  // Arrange
  const mediator = new Mediator()
  mediator.register(double, async (input) => success(input * 2))

  // Act
  const result = await mediator.send(double, 21)

  // Assert
  expect(result).toEqual(success(42))
})

test('Send_WithSignal_PassesItToHandler', async () => {
  // Arrange
  const mediator = new Mediator()
  const { signal } = new AbortController()
  let received: AbortSignal | undefined
  mediator.register(save, async (input, handlerSignal) => {
    received = handlerSignal
    return success(input)
  })

  // Act
  await mediator.send(save, 'name', signal)

  // Assert
  expect(received).toBe(signal)
})

test('Send_WithBehaviors_RunsThemAroundHandlerInOrder', async () => {
  // Arrange
  const calls: string[] = []
  const behaviors = [recordingBehavior('outer', calls), recordingBehavior('inner', calls)]
  const mediator = new Mediator(behaviors)
  mediator.register(save, async (input) => {
    calls.push('handler')
    return success(input)
  })

  // Act
  await mediator.send(save, 'name')

  // Assert
  expect(calls).toEqual([
    'outer:before:command:test/save',
    'inner:before:command:test/save',
    'handler',
    'inner:after',
    'outer:after',
  ])
})

test('Send_FailedHandler_ReturnsItsErrors', async () => {
  // Arrange
  const mediator = new Mediator()
  const error = { code: 'CONFLICT', message: 'Taken' }
  mediator.register(save, async () => failure(error))

  // Act
  const result = await mediator.send(save, 'name')

  // Assert
  expect(result).toEqual({ ok: false, errors: [error] })
})

test('Send_UnregisteredRequest_Throws', async () => {
  // Arrange
  const mediator = new Mediator()

  // Act & Assert
  await expect(mediator.send(double, 1)).rejects.toThrow('No handler for "test/double".')
})

test('Register_SameRequestTwice_Throws', () => {
  // Arrange
  const mediator = new Mediator()
  mediator.register(double, async (input) => success(input))

  // Act & Assert
  expect(() => mediator.register(double, async (input) => success(input))).toThrow(
    'A handler for "test/double" is already registered.',
  )
})
