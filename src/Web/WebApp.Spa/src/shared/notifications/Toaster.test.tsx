import { expect, test } from 'vitest'

import { ThemeProvider } from '@/shared/theme/ThemeProvider'
import { renderWithServices } from '@/shared/testing/services'

import { toastNotifier } from './toastNotifier'
import { Toaster } from './Toaster'

test('Error_SameMessageTwice_ShowsOneToast', async () => {
  // Arrange
  const screen = await renderWithServices(
    <ThemeProvider>
      <Toaster />
    </ThemeProvider>,
  )

  // Act
  toastNotifier.error('Could not save')
  toastNotifier.error('Could not save')

  // Assert
  await expect.element(screen.getByText('Could not save')).toBeVisible()
  expect(screen.getByText('Could not save').elements()).toHaveLength(1)
})
