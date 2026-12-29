import { useContext } from 'react'

import { DialogDescription, DialogTitle } from '@/shared/ui/dialog'
import { InDialogContext } from '@/shared/ui/dialogContext'

export type FormHeading = {
  title: string
  // One or two short sentences: what to do, or why it matters.
  intro: string
  // Where a page belongs, above its title. A popup has none.
  eyebrow?: string
  // The form is one part of a page that has its own title.
  isSection?: boolean
}

type Props = FormHeading & { titleId: string; introId: string }

// The title and intro of a form. In a popup they name and describe the popup, and on a page the
// form points at them by their ids.
export function FormHeader(props: Props) {
  const { eyebrow, title, intro, titleId, introId, isSection = false } = props
  const Heading = isSection ? 'h2' : 'h1'
  const isInDialog = useContext(InDialogContext)
  if (isInDialog) {
    return (
      // The space on the right is for the popup's close button.
      <div className="shrink-0 border-b py-3 pr-16 pl-4 md:pr-14 md:pl-6">
        <div className="grid gap-1 py-[9px] md:py-[5px]">
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{intro}</DialogDescription>
        </div>
      </div>
    )
  }

  return (
    <div className="grid gap-1">
      {eyebrow && <p className="text-[13px] text-muted-foreground">{eyebrow}</p>}
      <Heading
        id={titleId}
        className={isSection ? 'text-lg font-semibold' : 'text-2xl font-semibold'}
      >
        {title}
      </Heading>
      <p id={introId} className="text-muted-foreground">
        {intro}
      </p>
    </div>
  )
}
