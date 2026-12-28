import type { ComponentProps, ReactNode } from 'react'

import { SlowNote } from './SlowNote'
import { useKeptFocus } from './useKeptFocus'

type Props = ComponentProps<'form'> & {
  isLocked: boolean
  actions: ReactNode
  // The server has taken long enough for Cancel to be offered.
  isSlow: boolean
  // What may still happen after a Cancel.
  ifCancelled?: string
}

// Locks the fields while the form is being sent. The buttons in `actions` look after themselves,
// so that the submit button keeps the focus and Cancel can become available again.
export function LockableForm({ isLocked, actions, children, ...props }: Props) {
  const { isSlow, ifCancelled = 'the change may still be saved', ...rest } = props
  const { formRef, remember } = useKeptFocus(isLocked)

  return (
    <form noValidate {...rest} ref={formRef} onFocus={remember}>
      <fieldset disabled={isLocked} className="contents">
        {children}
      </fieldset>
      <SlowNote isSlow={isSlow} ifCancelled={ifCancelled} />
      {actions}
    </form>
  )
}
