import { expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import { useServices } from './ServicesProvider'

function Consumer() {
  useServices()
  return null
}

test('UseServices_WithoutProvider_Throws', async () => {
  // Act & Assert
  await expect(render(<Consumer />)).rejects.toThrow('ServicesProvider is missing.')
})
