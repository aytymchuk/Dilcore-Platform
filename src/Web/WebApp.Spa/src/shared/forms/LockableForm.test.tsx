import { expect, test, vi } from 'vitest'
import { page, userEvent } from 'vitest/browser'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { Dialog, DialogContent } from '@/shared/ui/dialog'
import { Input } from '@/shared/ui/input'

import { LockableForm } from './LockableForm'

const title = 'Add a field'
const intro = 'A field is one thing you want to know.'

type FormProps = { isLocked?: boolean; isSlow?: boolean; fields?: number }

function Form({ isLocked = false, isSlow = false, fields = 1 }: FormProps) {
  const names = Array.from({ length: fields }, (_, index) => `Field ${index + 1}`)

  return (
    <LockableForm
      title={title}
      intro={intro}
      isLocked={isLocked}
      isSlow={isSlow}
      actions={<button type="submit">Save</button>}
    >
      {names.map((name) => (
        <Input key={name} aria-label={name} />
      ))}
    </LockableForm>
  )
}

async function renderPopup(props: FormProps = {}) {
  const onOpenChange = vi.fn()
  const screen = await render(
    <Dialog defaultOpen onOpenChange={onOpenChange}>
      <DialogContent isLocked={props.isLocked}>
        <Form {...props} />
      </DialogContent>
    </Dialog>,
  )
  const dialog = screen.getByRole('dialog')
  const close = screen.getByRole('button', { name: 'Close' })

  return { screen, dialog, close, onOpenChange }
}

function box(locator: { element: () => Element }) {
  return locator.element().getBoundingClientRect()
}

test('LockableForm_InAPopup_NamesAndDescribesItAndFocusesTheFirstField', async () => {
  // Act
  const { screen, dialog } = await renderPopup()

  // Assert
  await expect.element(dialog).toHaveAccessibleName(title)
  await expect.element(dialog).toHaveAccessibleDescription(intro)
  await expect.element(screen.getByLabelText('Field 1')).toHaveFocus()
})

test('LockableForm_OnAPage_NamesAndDescribesTheForm', async () => {
  // Act
  const screen = await render(<Form />)

  // Assert
  const form = screen.getByRole('form', { name: title })
  await expect.element(form).toHaveAccessibleDescription(intro)
  await expect.element(screen.getByRole('heading', { level: 1, name: title })).toBeVisible()
})

test('LockableForm_Locked_KeepsTheIntroReadable', async () => {
  // Act
  const { screen, dialog, close } = await renderPopup({ isLocked: true })

  // Assert
  await expect.element(screen.getByLabelText('Field 1')).toBeDisabled()
  await expect.element(close).toBeDisabled()
  await expect.element(screen.getByText(intro)).toBeVisible()
  await expect.element(dialog).toHaveAccessibleDescription(intro)
  expect(screen.getByText(intro).element().closest('fieldset')).toBeNull()
})

test('LockableForm_WithoutAnIntro_DoesNotCompile', () => {
  // Arrange & Act & Assert: the type check fails when the next line compiles.
  // @ts-expect-error The intro is required.
  const form = <LockableForm title={title} isLocked={false} isSlow={false} actions={null} />
  expect(form.props).not.toHaveProperty('intro')
})

test('Popup_TallerThanTheScreen_ScrollsTheFieldsOnly', async () => {
  // Arrange
  await page.viewport(1280, 500)
  const { screen, dialog } = await renderPopup({ fields: 30, isSlow: true })
  const heading = screen.getByRole('heading', { name: title })
  const save = screen.getByRole('button', { name: 'Save' })
  const headingTop = box(heading).top

  // Act
  screen.getByLabelText('Field 30').element().scrollIntoView()

  // Assert
  expect(box(dialog).height).toBeLessThanOrEqual(500)
  expect(box(heading).top).toBe(headingTop)
  expect(box(save).bottom).toBeLessThanOrEqual(box(dialog).bottom)
  expect(
    box(screen.getByText('The server is waking up.', { exact: false })).bottom,
  ).toBeLessThanOrEqual(box(save).top)
  expect(box(screen.getByLabelText('Field 30')).bottom).toBeLessThanOrEqual(box(save).top)
})

test('Popup_CloseButton_Closes', async () => {
  // Arrange
  const { close, onOpenChange } = await renderPopup()

  // Act
  await close.click()

  // Assert
  expect(onOpenChange).toHaveBeenLastCalledWith(false)
})

test('Popup_Escape_Closes', async () => {
  // Arrange
  const { onOpenChange } = await renderPopup()

  // Act
  await userEvent.keyboard('{Escape}')

  // Assert
  expect(onOpenChange).toHaveBeenLastCalledWith(false)
})

test('Popup_OnAWideScreen_IsCentredWithASmallCloseArea', async () => {
  // Arrange
  await page.viewport(1280, 800)

  // Act
  const { dialog, close } = await renderPopup()

  // Assert
  expect(box(dialog).width).toBe(520)
  expect(box(dialog).left).toBe(380)
  expect(box(dialog).bottom).toBeLessThan(800)
  expect([box(close).width, box(close).height]).toEqual([36, 36])
})

test('Popup_OnAPhone_IsASheetAtTheBottomWithALargerCloseArea', async () => {
  // Arrange
  await page.viewport(390, 844)

  // Act
  const { dialog, close } = await renderPopup()

  // Assert
  expect(box(dialog).width).toBe(390)
  expect(box(dialog).bottom).toBe(844)
  expect([box(close).width, box(close).height]).toEqual([44, 44])
})
