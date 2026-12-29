import type { ReactNode } from 'react'

// The middle of the page, where a first step stands. A form brings its own title and intro, so it
// goes here as it is; anything else uses `FirstStep`.
export function FirstStepArea({ children }: { children: ReactNode }) {
  return (
    <div data-first-step className="m-auto grid w-full max-w-md grid-cols-1 gap-6">
      {children}
    </div>
  )
}
