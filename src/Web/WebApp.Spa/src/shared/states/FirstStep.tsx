import type { ReactNode } from 'react'

import { NoRecordsPicture } from './pictures'

type Props = {
  // What to do, not the name of the list.
  title: string
  // One sentence that says what it is for, or who can do it.
  description: string
  // The first step: a short form, things to pick from, or one button that leads to it. Leave it
  // out for a person who may not create anything, who gets a picture instead.
  children?: ReactNode
}

function Heading({ title, description }: Omit<Props, 'children'>) {
  return (
    <div className="grid gap-1">
      <h1 className="text-2xl font-semibold">{title}</h1>
      <p className="text-muted-foreground">{description}</p>
    </div>
  )
}

// Takes the place of a page whose list is empty, in the middle of it.
export function FirstStep({ children, ...texts }: Props) {
  if (children) {
    return (
      <div className="m-auto grid w-full max-w-md grid-cols-1 gap-6">
        <Heading {...texts} />
        {children}
      </div>
    )
  }

  return (
    <div className="m-auto flex max-w-md flex-col items-center gap-4 text-center">
      <NoRecordsPicture />
      <Heading {...texts} />
    </div>
  )
}
