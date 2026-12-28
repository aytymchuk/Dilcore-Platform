import { playwright } from '@vitest/browser-playwright'
import type { BrowserCommand } from 'vitest/node'
import { defineConfig, mergeConfig } from 'vitest/config'

import viteConfig from './vite.config.ts'

// Lets a test turn the system's reduced motion setting on.
const setReducedMotion: BrowserCommand<['reduce' | 'no-preference']> = async (
  { page },
  reducedMotion,
) => {
  await page.emulateMedia({ reducedMotion })
}

export default mergeConfig(
  viteConfig,
  defineConfig({
    test: {
      coverage: {
        provider: 'v8',
        include: ['src/**/*.{ts,tsx}'],
        // main.tsx only mounts the app into the page.
        exclude: ['src/app/main.tsx', 'src/**/*.test.{ts,tsx}'],
        thresholds: { statements: 90, functions: 90, lines: 90, branches: 85 },
      },
      projects: [
        {
          extends: true,
          test: {
            name: 'logic',
            environment: 'node',
            include: ['*.test.ts', 'src/**/*.test.ts'],
          },
        },
        {
          extends: true,
          test: {
            name: 'components',
            include: ['src/**/*.test.tsx'],
            browser: {
              enabled: true,
              headless: true,
              provider: playwright(),
              commands: { setReducedMotion },
              instances: [{ browser: 'chromium' }],
            },
          },
        },
      ],
    },
  }),
)
