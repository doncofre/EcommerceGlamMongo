import { useState } from 'react'
import { Link, NavLink, useNavigate } from 'react-router-dom'
import { ShoppingCart, User, Menu, X, LogOut, Settings } from 'lucide-react'
import { useAuth } from '../../hooks/useAuth'
import { useCarrito } from '../../hooks/useCarrito'
import { BotonIngresarGoogle } from '../auth/BotonIngresarGoogle'

// =============================================
// HEADER / NAVBAR PRINCIPAL
// Visible en todas las páginas públicas y de cliente.
// =============================================

export function Header() {
  const { usuario, estaAutenticado, esAdmin, esEmpleado, logout } = useAuth()
  const { totalItems } = useCarrito()
  const navigate = useNavigate()
  const [menuAbierto, setMenuAbierto] = useState(false)

  const handleLogout = async () => {
    await logout()
    // Al cerrar sesión se vuelve a la página de inicio
    navigate('/', { replace: true })
  }

  const esPersonalInterno = esAdmin || esEmpleado

  return (
    <header className="bg-white border-b border-glam-100 shadow-sm sticky top-0 z-40">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="flex items-center justify-between h-16">

          {/* Logo */}
          <Link to="/" className="flex items-center gap-2">
            <span className="text-2xl font-bold text-glam-600 tracking-tight">✨ Glam</span>
          </Link>

          {/* Navegación central (desktop) */}
          <nav className="hidden md:flex items-center gap-6">
            <NavLink
              to="/catalogo"
              className={({ isActive }) =>
                isActive
                  ? 'text-glam-600 font-semibold text-sm'
                  : 'text-gray-600 hover:text-glam-600 text-sm transition-colors'
              }
            >
              Productos
            </NavLink>
            <NavLink
              to="/cursos"
              className={({ isActive }) =>
                isActive
                  ? 'text-glam-600 font-semibold text-sm'
                  : 'text-gray-600 hover:text-glam-600 text-sm transition-colors'
              }
            >
              Cursos
            </NavLink>
            {/* Link a administración solo para admin/empleado */}
            {esPersonalInterno && (
              <NavLink
                to="/admin"
                className={({ isActive }) =>
                  isActive
                    ? 'text-glam-600 font-semibold text-sm'
                    : 'text-gray-600 hover:text-glam-600 text-sm transition-colors'
                }
              >
                Administración
              </NavLink>
            )}
          </nav>

          {/* Acciones (desktop) */}
          <div className="hidden md:flex items-center gap-3">
            {/* Carrito */}
            <Link
              to="/carrito"
              className="relative p-2 text-gray-600 hover:text-glam-600 transition-colors"
              aria-label="Ver carrito"
            >
              <ShoppingCart className="w-5 h-5" />
              {totalItems > 0 && (
                <span className="absolute -top-1 -right-1 bg-glam-500 text-white text-xs rounded-full w-4 h-4 flex items-center justify-center font-bold">
                  {totalItems > 9 ? '9+' : totalItems}
                </span>
              )}
            </Link>

            {estaAutenticado ? (
              // Usuario logueado: menú desplegable
              <div className="relative group">
                <button className="flex items-center gap-2 text-sm text-gray-700 hover:text-glam-600 transition-colors">
                  <User className="w-5 h-5" />
                  <span className="font-medium">{usuario?.nombre}</span>
                </button>
                {/* Dropdown */}
                <div className="absolute right-0 mt-2 w-48 bg-white rounded-lg shadow-lg border border-gray-100 py-1 opacity-0 invisible group-hover:opacity-100 group-hover:visible transition-all duration-150">
                  <Link to="/mi-cuenta" className="flex items-center gap-2 px-4 py-2 text-sm text-gray-700 hover:bg-glam-50">
                    <User className="w-4 h-4" /> Mi cuenta
                  </Link>
                  {esPersonalInterno && (
                    <Link to="/admin" className="flex items-center gap-2 px-4 py-2 text-sm text-gray-700 hover:bg-glam-50">
                      <Settings className="w-4 h-4" /> Administración
                    </Link>
                  )}
                  <hr className="my-1 border-gray-100" />
                  <button
                    onClick={handleLogout}
                    className="flex items-center gap-2 w-full px-4 py-2 text-sm text-red-600 hover:bg-red-50"
                  >
                    <LogOut className="w-4 h-4" /> Cerrar sesión
                  </button>
                </div>
              </div>
            ) : (
              // Sin sesión: Google + login/registro
              <div className="flex items-center gap-2">
                <BotonIngresarGoogle />
                <Link to="/login" className="btn-secondary text-sm px-4 py-2 rounded-lg">
                  Iniciar sesión
                </Link>
                <Link to="/registro" className="btn-primary text-sm px-4 py-2 rounded-lg">
                  Registrarse
                </Link>
              </div>
            )}
          </div>

          {/* Mobile: carrito + botón menú */}
          <div className="md:hidden flex items-center gap-1">
            {!estaAutenticado && <BotonIngresarGoogle compacto className="mr-1" />}
            <Link
              to="/carrito"
              className="relative p-2 text-gray-600 hover:text-glam-600 transition-colors"
              aria-label="Ver carrito"
              onClick={() => setMenuAbierto(false)}
            >
              <ShoppingCart className="w-6 h-6" />
              {totalItems > 0 && (
                <span className="absolute top-0 right-0 bg-glam-500 text-white text-[10px] rounded-full min-w-4 h-4 px-0.5 flex items-center justify-center font-bold">
                  {totalItems > 9 ? '9+' : totalItems}
                </span>
              )}
            </Link>
            <button
              className="p-2 text-gray-600"
              onClick={() => setMenuAbierto(!menuAbierto)}
              aria-label="Abrir menú"
            >
              {menuAbierto ? <X className="w-6 h-6" /> : <Menu className="w-6 h-6" />}
            </button>
          </div>
        </div>
      </div>

      {/* Menú mobile */}
      {menuAbierto && (
        <div className="md:hidden border-t border-gray-100 bg-white px-4 py-3 flex flex-col gap-3">
          <NavLink to="/catalogo" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
            Productos
          </NavLink>
          <NavLink to="/cursos" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
            Cursos
          </NavLink>
          <NavLink to="/carrito" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
            Carrito {totalItems > 0 && `(${totalItems})`}
          </NavLink>
          {estaAutenticado ? (
            <>
              <NavLink to="/mi-cuenta" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
                Mi cuenta
              </NavLink>
              {esPersonalInterno && (
                <NavLink to="/admin" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
                  Administración
                </NavLink>
              )}
              <button onClick={handleLogout} className="text-red-600 text-sm py-1 text-left">
                Cerrar sesión
              </button>
            </>
          ) : (
            <>
              <NavLink to="/login" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
                Iniciar sesión
              </NavLink>
              <NavLink to="/registro" className="text-gray-700 text-sm py-1" onClick={() => setMenuAbierto(false)}>
                Registrarse
              </NavLink>
            </>
          )}
        </div>
      )}
    </header>
  )
}
