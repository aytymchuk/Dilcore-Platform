import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// The BFF forwards to this address (SpaDevServerSettings in WebApp.Bff), so the port must not move.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
  },
})
