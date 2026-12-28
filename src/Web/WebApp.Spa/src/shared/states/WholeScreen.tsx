import type { ReactNode } from 'react'

// Centres a message on a page that has no layout around it yet.
export function WholeScreen({ children }: { children: ReactNode }) {
  return <main className="flex min-h-svh flex-col justify-center px-4">{children}</main>
}
