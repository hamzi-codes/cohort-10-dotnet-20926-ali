import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const apiTarget = process.env.VITE_API_PROXY_TARGET ?? 'http://localhost:5014'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  test: {
    include: ['src/**/*.test.{js,jsx}'],
    environment: 'jsdom',
    environmentOptions: { jsdom: { url: 'http://localhost' } },
    coverage: { include: ['src/**/*.{js,jsx}'], reporter: ['text-summary', 'lcov'] },
  },
  server: {
    port: 5173,
    // Forward API calls and the live update socket to ASP.NET Core during development.
    proxy: {
      '/api': { target: apiTarget, changeOrigin: true },
      '/hubs': { target: apiTarget, changeOrigin: true, ws: true },
    },
  },
})
