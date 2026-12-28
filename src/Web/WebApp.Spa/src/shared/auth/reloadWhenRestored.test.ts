import { describe, expect, it, vi } from 'vitest'

import { reloadWhenRestored } from './reloadWhenRestored'

function showPage(page: EventTarget, persisted: boolean) {
  page.dispatchEvent(Object.assign(new Event('pageshow'), { persisted }))
}

describe('reloadWhenRestored', () => {
  it('ReloadWhenRestored_PageRestoredFromCache_Reloads', () => {
    // Arrange
    const page = new EventTarget()
    const reload = vi.fn()
    reloadWhenRestored(page, reload)

    // Act
    showPage(page, true)

    // Assert
    expect(reload).toHaveBeenCalledOnce()
  })

  it('ReloadWhenRestored_PageLoadedNormally_DoesNotReload', () => {
    // Arrange
    const page = new EventTarget()
    const reload = vi.fn()
    reloadWhenRestored(page, reload)

    // Act
    showPage(page, false)

    // Assert
    expect(reload).not.toHaveBeenCalled()
  })
})
