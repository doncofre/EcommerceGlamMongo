import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { PantallaCarga } from '../ui/Spinner'

// =============================================
// RUTA PROTEGIDA
// Wrappea rutas que requieren sesión iniciada (clientes registrados).
// Si no hay sesión, redirige al login.
// =============================================

export function RutaProtegida() {
  const { cargando, estaAutenticado } = useAuth()
  const { pathname } = useLocation()

  if (cargando) return <PantallaCarga />

  // Después de iniciar sesión vuelve a la página que quería ver
  if (!estaAutenticado) return <Navigate to="/login" replace state={{ from: pathname }} />

  return <Outlet />
}
