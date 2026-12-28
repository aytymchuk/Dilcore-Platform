import { type FocusEvent, useLayoutEffect, useRef } from 'react'

// A locked field cannot keep the focus: the submit button holds it until the form is unlocked.
// Then it goes to the first field with an error, or back to where it was.
export function useKeptFocus(isLocked: boolean) {
  const form = useRef<HTMLFormElement>(null)
  const focused = useRef<HTMLElement>(null)
  const returnTo = useRef<HTMLElement>(null)
  const wasLocked = useRef(false)

  useLayoutEffect(() => {
    if (isLocked) {
      wasLocked.current = true
      returnTo.current = focused.current
      form.current?.querySelector<HTMLElement>('[type="submit"]')?.focus()
      return
    }

    if (wasLocked.current) {
      wasLocked.current = false
      const invalid = form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')
      const target = invalid ?? returnTo.current
      target?.focus()
    }
  }, [isLocked])

  function remember(event: FocusEvent) {
    focused.current = event.target as HTMLElement
  }

  return { formRef: form, remember }
}
