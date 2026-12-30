import { expect, test, vi } from 'vitest'

import { renderWithServices, testServices, fakeSystemTheme } from '@/shared/testing/services'
import { ThemeProvider } from '@/shared/theme/ThemeProvider'
import { Toaster } from '@/shared/ui/sonner'

import { toastNotifier } from './toastNotifier'

test('Error_SameMessageTwice_ShowsOneToastInTheAppTheme', async () => {
  // Arrange
  const screen = await renderWithServices(
    <ThemeProvider>
      <Toaster />
    </ThemeProvider>,
    testServices({ systemTheme: fakeSystemTheme('dark') }),
  )

  // Act
  toastNotifier.error('Could not save')
  toastNotifier.error('Could not save')

  // Assert
  await expect.element(screen.getByText('Could not save')).toBeVisible()
  expect(screen.getByText('Could not save').elements()).toHaveLength(1)
  expect(document.querySelector('[data-sonner-toaster]')?.getAttribute('data-sonner-theme')).toBe(
    'dark',
  )
})

test('Success_Message_ShowsASuccessToast', async () => {
  // Arrange
  const screen = await renderWithServices(
    <ThemeProvider>
      <Toaster />
    </ThemeProvider>,
  )

  // Act
  toastNotifier.success('Saved')

  // Assert
  await expect.element(screen.getByText('Saved')).toBeVisible()
  expect(document.querySelector('[data-sonner-toast]')?.getAttribute('data-type')).toBe('success')
})

test('Success_WithAnAction_ShowsItsButtonAndRunsIt', async () => {
  // Arrange
  const onClick = vi.fn()
  const screen = await renderWithServices(
    <ThemeProvider>
      <Toaster />
    </ThemeProvider>,
  )
  toastNotifier.success('Relationship added', 'Add fields to it.', { label: 'Add fields', onClick })

  // Act
  await screen.getByRole('button', { name: 'Add fields' }).click()

  // Assert
  expect(onClick).toHaveBeenCalled()
})
