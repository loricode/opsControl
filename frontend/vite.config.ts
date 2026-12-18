import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// En desarrollo, Vite reenvía /api y /health a la API .NET: así no hay problemas de CORS
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
      '/health': 'http://localhost:5080',
    },
  },
  test: {
    environment: 'jsdom', // un navegador simulado, sin ventana
    setupFiles: './src/test/setup.ts',
  },
})
