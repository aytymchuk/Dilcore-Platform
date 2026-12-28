// Must stay the first import.
import './configureZod'

import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { createBrowserRouter } from 'react-router'

import { reloadWhenRestored } from '@/shared/auth/reloadWhenRestored'
import '@/shared/styles/global.css'

import { App } from './App'
import { createServices } from './createServices'
import { routes } from './routes'

const container = document.getElementById('root')

if (!container) {
  throw new Error('The page has no #root element.')
}

reloadWhenRestored(window, () => window.location.reload())

const services = createServices()
const router = createBrowserRouter(routes)

createRoot(container).render(
  <StrictMode>
    <App services={services} router={router} />
  </StrictMode>,
)
