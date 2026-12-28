import 'vitest/browser'

// Defined in vitest.config.ts.
declare module 'vitest/browser' {
  interface BrowserCommands {
    setReducedMotion(reducedMotion: 'reduce' | 'no-preference'): Promise<void>
  }
}
