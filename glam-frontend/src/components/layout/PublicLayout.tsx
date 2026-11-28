import { Outlet } from 'react-router-dom'
import { Header } from './Header'
import { Footer } from './Footer'
import { BannerGoogle } from '../auth/BannerGoogle'

// =============================================
// PUBLIC LAYOUT
// Envuelve todas las páginas públicas y de cliente.
// Incluye header y footer.
// =============================================

export function PublicLayout() {
  return (
    <div className="min-h-screen flex flex-col bg-gray-50">
      <Header />
      <main className="flex-1">
        {/* Outlet renderiza la página hija correspondiente a la ruta */}
        <Outlet />
      </main>
      <Footer />
      {/* Banner para entrar con Google (solo sin sesión) */}
      <BannerGoogle />
    </div>
  )
}
