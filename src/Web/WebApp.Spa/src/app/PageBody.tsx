import type { ReactNode } from 'react'

export function PageBody({ children }: { children: ReactNode }) {
  return <div className="w-full max-w-4xl px-4 py-6 md:px-8 md:py-8">{children}</div>
}
