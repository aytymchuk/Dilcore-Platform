import { expect, test } from 'vitest'
import { z } from 'zod'

import './configureZod'

test('configureZod_WhenImported_TurnsOffCodeGeneration', () => {
  expect(z.config().jitless).toBe(true)
})
