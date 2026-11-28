import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import path from 'path'

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      // Permite importar con @/ en vez de rutas relativas largas
      // Ejemplo: import { useAuth } from '@/hooks/useAuth'
      '@': path.resolve(__dirname, './src'),
    },
  },
  server: {
    port: 3000,
    proxy: {
      // Redirige las llamadas a /api al backend durante desarrollo
      '/api': {
        target: 'http://localhost:50742',
        changeOrigin: true,
      },
      // Redirige las imágenes subidas al servidor (wwwroot/imagenes)
      '/imagenes': {
        target: 'http://localhost:50742',
        changeOrigin: true,
      },
    },
  },
})
