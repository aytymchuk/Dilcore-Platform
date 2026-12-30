import type { ReactNode } from 'react'

import { FirstStepArea } from './FirstStepArea'
import { NoRecordsPicture } from './pictures'

type Props = {
  // What to do, not the name of the list.
  title: string
  // One sentence that says what it is for, or who can do it.
  description: string
  // The first step: things to pick from, or one button that leads to it. Leave it out for a person
  // who may not create anything, who gets a picture instead. A form goes in `FirstStepArea`.
  children?: ReactNode
  // The one button of a first step that keeps the picture.
  action?: ReactNode
  // It stands in a page that has its own title, so its title is a heading below that one.
  isSection?: boolean
}

function Heading({
  title,
  description,
  isSection,
}: Pick<Props, 'title' | 'description' | 'isSection'>) {
  const Title = isSection ? 'h2' : 'h1'

  return (
    <div className="grid gap-1">
      <Title className="text-2xl font-semibold">{title}</Title>
      <p className="wrap-anywhere text-muted-foreground">{description}</p>
    </div>
  )
}

// Takes the place of a page whose list is empty, in the middle of it.
export function FirstStep({ children, action, ...texts }: Props) {
  if (children) {
    return (
      <FirstStepArea>
        <Heading {...texts} />
        {children}
      </FirstStepArea>
    )
  }

  return (
    <div data-first-step className="m-auto flex max-w-md flex-col items-center gap-4 text-center">
      <NoRecordsPicture />
      <Heading {...texts} />
      {action}
    </div>
  )
}
