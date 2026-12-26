import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'

import '../shared/styles/global.css'
import { App } from './App'

const container = document.getElementById('root')

if (!container) {
  throw new Error('The page has no #root element.')
}

createRoot(container).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
