import { cn } from 'cn'
import { type ComponentProps, type ReactNode, useContext, useId } from 'react'

import { InDialogContext } from '@/shared/ui/dialogContext'

import { FormHeader, type FormHeading } from './FormHeader'
import { SlowNote } from './SlowNote'
import { useKeptFocus } from './useKeptFocus'

type Props = Omit<ComponentProps<'form'>, 'title'> &
  FormHeading & {
    isLocked: boolean
    actions: ReactNode
    // The server has taken long enough for Cancel to be offered.
    isSlow: boolean
    // What may still happen after a Cancel.
    ifCancelled?: string
  }

// In a popup the fields scroll between the title and the buttons, which stay in view.
const popupLayout = {
  form: 'flex min-h-0 flex-col',
  fields: 'grid min-h-0 gap-4 overflow-y-auto px-4 py-4 md:px-6 md:py-5',
  note: 'shrink-0 not-empty:px-4 not-empty:pb-3 md:not-empty:px-6',
  actions: 'flex shrink-0 justify-end gap-2 border-t px-4 py-3 md:px-6',
}

const pageLayout = {
  form: 'grid gap-6',
  fields: 'grid gap-4',
  note: undefined,
  actions: 'flex flex-col gap-2 md:flex-row',
}

// A form with its title and intro. The fields are locked while it is being sent. The buttons in
// `actions` look after themselves, so that the submit button keeps the focus and Cancel can
// become available again.
export function LockableForm({ title, intro, isLocked, actions, children, ...props }: Props) {
  const {
    eyebrow,
    isSection,
    isSlow,
    ifCancelled = 'the change may still be saved',
    className,
    ...rest
  } = props
  const { formRef, remember } = useKeptFocus(isLocked)
  const layout = useContext(InDialogContext) ? popupLayout : pageLayout
  const titleId = useId()
  const introId = useId()

  return (
    <form
      noValidate
      aria-labelledby={titleId}
      aria-describedby={introId}
      {...rest}
      className={cn(layout.form, className)}
      ref={formRef}
      onFocus={remember}
    >
      <FormHeader
        eyebrow={eyebrow}
        isSection={isSection}
        title={title}
        intro={intro}
        titleId={titleId}
        introId={introId}
      />
      <div className={layout.fields}>
        <fieldset disabled={isLocked} className="contents">
          {children}
        </fieldset>
      </div>
      <SlowNote isSlow={isSlow} ifCancelled={ifCancelled} className={layout.note} />
      <div className={layout.actions}>{actions}</div>
    </form>
  )
}
