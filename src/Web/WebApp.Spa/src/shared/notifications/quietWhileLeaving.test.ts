import { expect, test, vi } from 'vitest'

import { quietWhileLeaving } from './quietWhileLeaving'

function setup() {
  const page = new EventTarget()
  const notifier = { error: vi.fn(), success: vi.fn() }

  return { page, notifier, quiet: quietWhileLeaving(page, notifier) }
}

test('QuietWhileLeaving_OpenPage_PassesMessagesOn', () => {
  // Arrange
  const { notifier, quiet } = setup()

  // Act
  quiet.error('Broken')

  // Assert
  expect(notifier.error).toHaveBeenCalledWith('Broken')
})

test('QuietWhileLeaving_PageBeingLeft_ShowsNothing', () => {
  // Arrange
  const { page, notifier, quiet } = setup()
  page.dispatchEvent(new Event('pagehide'))

  // Act
  quiet.error('Broken')

  // Assert
  expect(notifier.error).not.toHaveBeenCalled()
})

test('QuietWhileLeaving_PageShownAgain_PassesMessagesOn', () => {
  // Arrange
  const { page, notifier, quiet } = setup()
  page.dispatchEvent(new Event('pagehide'))
  page.dispatchEvent(new Event('pageshow'))

  // Act
  quiet.error('Broken')

  // Assert
  expect(notifier.error).toHaveBeenCalledWith('Broken')
})

test('QuietWhileLeaving_PageBeingLeft_StillReportsSuccess', () => {
  // Arrange
  const { page, notifier, quiet } = setup()
  page.dispatchEvent(new Event('pagehide'))

  // Act
  quiet.success('Saved')

  // Assert
  expect(notifier.success).toHaveBeenCalledWith('Saved')
})
