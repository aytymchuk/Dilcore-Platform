import { createMemoryRouter } from 'react-router'
import { afterEach, expect, test } from 'vitest'
import { render } from 'vitest-browser-react'

import '@/shared/styles/global.css'
import { bootLoaderTimes } from '@/shared/loading/bootLoader'
import { createThemeStore } from '@/shared/theme/themeStore'

import themeScript from '../../public/theme.js?raw'
import indexHtml from '../../index.html?raw'
import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const index = new DOMParser().parseFromString(indexHtml, 'text/html')
const added: Element[] = []

// Puts the static loader and its styles on the test page, as the browser does before the app.
function openPage() {
  const nodes = [index.querySelector('style')!, index.getElementById('boot-loader')!]
  added.push(...nodes.map((node) => document.body.appendChild(document.importNode(node, true))))

  return document.getElementById('boot-loader')!
}

afterEach(() => {
  added.splice(0).forEach((node) => node.remove())
  document.documentElement.classList.remove('dark')
})

function applyTheme(saved: string | null, prefersDark: boolean) {
  const storage = { getItem: () => saved }
  const matchMedia = () => ({ matches: prefersDark })
  new Function('localStorage', 'matchMedia', themeScript)(storage, matchMedia)

  return document.documentElement.classList.contains('dark')
}

const pause = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

test('BootLoader_JustOpened_IsNotVisibleYet', () => {
  // Act
  const loader = openPage()

  // Assert
  expect(getComputedStyle(loader).visibility).toBe('hidden')
})

test('BootLoader_AfterTheDelay_ShowsTheProductName', async () => {
  // Arrange
  const loader = openPage()

  // Act
  await pause(300)

  // Assert
  expect(getComputedStyle(loader).visibility).toBe('visible')
  expect(loader.textContent).toContain('Dilcore')
})

test.each([
  ['light', 'rgb(255, 255, 255)'],
  ['dark', 'rgb(9, 9, 11)'],
])('BootLoader_In%sTheme_HasTheBackgroundOfTheApp', (theme, colour) => {
  // Arrange
  document.documentElement.classList.toggle('dark', theme === 'dark')

  // Act
  const loader = openPage()

  // Assert
  expect(getComputedStyle(loader).backgroundColor).toBe(colour)
})

test.each([
  ['dark', false, true],
  ['light', true, false],
  [null, true, true],
  [null, false, false],
  ['blue', true, true],
])('ThemeScript_Saved%sSystemDark%s_AppliesDark%s', (saved, prefersDark, isDark) => {
  // Act
  const applied = applyTheme(saved, prefersDark)

  // Assert
  expect(applied).toBe(isDark)
})

test('ThemeScript_StorageKey_IsTheOneTheAppSaves', () => {
  // Arrange
  const keys: string[] = []
  const store = createThemeStore(() => ({
    getItem: () => null,
    setItem: (key) => void keys.push(key),
  }))

  // Act
  store.save('dark')

  // Assert
  expect(themeScript).toContain(`'${keys[0]}'`)
})

test('BootLoaderTimes_WithoutTheStaticLoader_LoadsNothing', () => {
  // Act & Assert
  expect(bootLoaderTimes(document, 5000)).toEqual({})
})

test('BootLoaderTimes_OpenedUnderTheDelay_IsNotShownYet', () => {
  // Arrange
  openPage()

  // Act
  const times = bootLoaderTimes(document, 50)

  // Assert
  expect(times.since).toBeDefined()
  expect(times.shownAt).toBeUndefined()
})

test('App_OverAShownStaticLoader_TakesItsPlaceAtOnce', async () => {
  // Arrange
  openPage()
  await pause(300)
  const fetch = () => new Promise<Response>(() => {})
  const router = createMemoryRouter(routes)

  // Act
  await render(<App services={createServices({ fetch })} router={router} />)

  // Assert
  expect(document.getElementById('boot-loader')).toBeNull()
  expect(document.querySelector('[data-slot="full-screen-loader"]')).not.toBeNull()
})
