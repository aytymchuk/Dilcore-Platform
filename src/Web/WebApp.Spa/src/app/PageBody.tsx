import type { ReactNode } from 'react'

// A column as high as the page, so that a first step can stand in the middle of it. It has the
// whole width for that, and the width of a page for everything else.
export function PageBody({ children }: { children: ReactNode }) {
  return (
    <div className="flex min-h-full w-full flex-col px-4 py-6 md:px-8 md:py-8">
      <div className="flex w-full max-w-4xl flex-1 flex-col has-data-first-step:max-w-none">
        {children}
      </div>
    </div>
  )
}
