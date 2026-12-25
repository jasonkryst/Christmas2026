import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// In dev, the .NET API runs on :5080; proxy API + SignalR (WebSockets) to it.
const api = process.env.API_URL ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  server: {
    host: true,
    port: 5173,
    proxy: {
      '/api': api,
      '/hub': { target: api, ws: true },
    },
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    chunkSizeWarningLimit: 800,
  },
})
