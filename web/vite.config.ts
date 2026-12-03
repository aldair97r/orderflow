import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Puerto HTTPS de tu API (launchSettings.json → perfil https).
const API = 'https://localhost:7185'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    // El navegador solo habla con localhost:5173. Mismo origen para la app, la API y el hub:
    // no hace falta CORS y la cookie SameSite=Strict del refresh token viaja sin problemas.
    proxy: {
      '/api': { target: API, changeOrigin: true, secure: false },
      '/hubs': { target: API, changeOrigin: true, secure: false, ws: true },
    },
  },
})