import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    // Calls to /api go to Parking.Api over HTTPS, so the browser sees one address (no CORS setup needed).
    // secure: false accepts the local ASP.NET Core development certificate.
    proxy: {
      '/api': {
        target: 'https://localhost:7174',
        secure: false,
      },
    },
  },
})
