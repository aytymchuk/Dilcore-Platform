import type { ComponentProps, ReactNode } from 'react'

import { useKeptFocus } from './useKeptFocus'

type Props = ComponentProps<'form'> & { isLocked: boolean; actions: ReactNode }

// Locks the fields while the form is being sent. The buttons in `actions` look after themselves,
// so that the submit button keeps the focus and Cancel can become available again.
export function LockableForm({ isLocked, actions, children, ...props }: Props) {
  const { formRef, remember } = useKeptFocus(isLocked)

  return (
    <form noValidate {...props} ref={formRef} onFocus={remember}>
      <fieldset disabled={isLocked} className="contents">
        {children}
      </fieldset>
      {actions}
    </form>
  )
}
