import { expect, test, vi } from 'vitest'

import { failure, type Result, success } from '@/shared/result/result'

import { forbiddenBehavior } from './forbiddenBehavior'
import { Mediator } from './mediator'
import { defineCommand, defineQuery, type RequestType } from './requestType'

const permissions = defineQuery<void, string>('test/permissions')
const load = defineQuery<void, string>('test/load')
const save = defineCommand<void, string>('test/save')

const answer = (status: number) => failure({ code: 'X', message: 'No.', status })

async function sendThrough(
  type: RequestType<void, string>,
  result: Result<string>,
  tenant: string | undefined = 'acme',
) {
  const reload = vi.fn()
  const behavior = forbiddenBehavior({ permissions, getTenant: () => tenant, reload })
  const mediator = new Mediator([behavior])
  mediator.register(type, async () => result)
  const sent = await mediator.send(type, undefined)

  return { reload, sent }
}

test.each([load, save])('Forbidden_Refused%#_ReloadsThePermissions', async (type) => {
  // Arrange
  const refused = answer(403)

  // Act
  const { reload, sent } = await sendThrough(type, refused)

  // Assert
  expect(reload).toHaveBeenCalledExactlyOnceWith('acme')
  expect(sent).toBe(refused)
})

test.each([success('done'), answer(401), answer(500)])(
  'Forbidden_OtherAnswer%#_ReloadsNothing',
  async (result) => {
    // Act
    const { reload } = await sendThrough(load, result)

    // Assert
    expect(reload).not.toHaveBeenCalled()
  },
)

test('Forbidden_RefusedOutsideAWorkspace_ReloadsNothing', async () => {
  // Act
  const { reload } = await sendThrough(load, answer(403), '')

  // Assert
  expect(reload).not.toHaveBeenCalled()
})

test('Forbidden_RefusedPermissions_DoesNotAskForThemAgain', async () => {
  // Act
  const { reload } = await sendThrough(permissions, answer(403))

  // Assert
  expect(reload).not.toHaveBeenCalled()
})
