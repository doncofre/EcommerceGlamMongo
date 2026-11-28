import { useEffect, useState } from 'react'
import { Outlet, Navigate, useLocation } from 'react-router-dom'
import { Menu } from 'lucide-react'
import { AdminSidebar } from './AdminSidebar'
import { useAuth } from '../../hooks/useAuth'
import { PantallaCarga } from '../ui/Spinner'

// =============================================
// ADMIN LAYOUT
// Envuelve todas las páginas del panel de administración.
// Redirige al login si el usuario no es admin ni empleado.
// En celular el menú lateral se abre con el botón ☰ de la barra superior.
// =============================================

export function AdminLayout() {
  const { cargando, estaAutenticado, esRolAdmin } = useAuth()
  const [menuAbierto, setMenuAbierto] = useState(false)
  const { pathname } = useLocation()

  // Cerrar el menú al cambiar de página
  useEffect(() => { setMenuAbierto(false) }, [pathname])

  // Esperar a que el AuthProvider termine de leer localStorage
  if (cargando) return <PantallaCarga />

  // Sin sesión → ir al login
  if (!estaAutenticado) return <Navigate to="/login" replace state={{ from: pathname }} />

  // Con sesión pero con rol "user" → no puede entrar al panel, vuelve al inicio
  if (!esRolAdmin) return <Navigate to="/" replace />

  return (
    <div className="min-h-screen lg:flex bg-gray-50">
      {/* Barra superior (solo mobile) */}
      <header className="lg:hidden sticky top-0 z-30 flex items-center gap-3 h-14 px-4 bg-white border-b border-gray-100">
        <button onClick={() => setMenuAbierto(true)} aria-label="Abrir menú" className="p-1.5 -ml-1.5 text-gray-600">
          <Menu className="w-6 h-6" />
        </button>
        <span className="font-bold text-glam-700">Administración</span>
      </header>

      {/* Fondo oscuro detrás del menú en mobile */}
      {menuAbierto && (
        <div className="lg:hidden fixed inset-0 z-30 bg-black/40" onClick={() => setMenuAbierto(false)} />
      )}

      <AdminSidebar abierto={menuAbierto} onCerrar={() => setMenuAbierto(false)} />

      <main className="flex-1 min-w-0">
        <Outlet />
      </main>
    </div>
  )
}
