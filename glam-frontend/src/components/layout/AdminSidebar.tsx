import { NavLink, Link, useLocation } from 'react-router-dom'
import {
  LayoutDashboard,
  Package,
  ShoppingBag,
  ShoppingCart,
  Users,
  Tag,
  Video,
  BarChart2,
  Truck,
  FolderTree,
  Home,
  Settings,
  KeyRound,
  X,
} from 'lucide-react'
import { clsx } from 'clsx'

// =============================================
// ADMIN SIDEBAR
// Barra lateral de navegación para el panel de administración.
// =============================================

interface ItemNav {
  etiqueta: string
  ruta: string
  Icono: React.ElementType
}

// Todos los ítems del menú de admin
const itemsNav: ItemNav[] = [
  { etiqueta: 'Dashboard',   ruta: '/admin',              Icono: LayoutDashboard },
  { etiqueta: 'Ventas',      ruta: '/admin/ventas',       Icono: ShoppingCart    },
  { etiqueta: 'Nueva venta', ruta: '/admin/ventas/nueva', Icono: ShoppingBag     },
  { etiqueta: 'Productos',   ruta: '/admin/productos',    Icono: Package         },
  { etiqueta: 'Stock',       ruta: '/admin/stock',        Icono: Truck           },
  { etiqueta: 'Compras',     ruta: '/admin/compras',      Icono: ShoppingBag     },
  { etiqueta: 'Clientes',    ruta: '/admin/clientes',     Icono: Users           },
  { etiqueta: 'Categorías',  ruta: '/admin/categorias',   Icono: FolderTree      },
  { etiqueta: 'Descuentos',  ruta: '/admin/descuentos',   Icono: Tag             },
  { etiqueta: 'Cursos',      ruta: '/admin/cursos',       Icono: Video           },
  { etiqueta: 'Reportes',      ruta: '/admin/reportes',       Icono: BarChart2   },
  { etiqueta: 'Configuración', ruta: '/admin/configuracion',  Icono: Settings    },
  { etiqueta: 'Sesiones',      ruta: '/admin/sesiones',       Icono: KeyRound    },
]

interface Props {
  /** Solo en mobile: si el menú lateral está abierto */
  abierto?: boolean
  onCerrar?: () => void
}

export function AdminSidebar({ abierto = false, onCerrar }: Props) {
  const { pathname } = useLocation()
  // Solo se marca el ítem cuya ruta coincide más específicamente con la URL actual
  // (ej: en /admin/ventas/nueva se marca "Nueva venta" y no también "Ventas";
  //  en /admin/ventas/15 sigue marcándose "Ventas").
  const rutaActiva = itemsNav
    .map((i) => i.ruta)
    .filter((r) => pathname === r || pathname.startsWith(r + '/'))
    .sort((a, b) => b.length - a.length)[0]

  return (
    <aside
      className={clsx(
        'w-64 bg-white border-r border-gray-100 flex flex-col',
        // Mobile: panel deslizable fijo; desktop (lg+): columna fija como siempre
        'fixed inset-y-0 left-0 z-40 h-full overflow-y-auto transition-transform duration-200',
        'lg:sticky lg:top-0 lg:h-screen lg:translate-x-0 lg:z-auto',
        abierto ? 'translate-x-0 shadow-xl' : '-translate-x-full'
      )}
    >
      {/* Logo / Título */}
      <div className="px-6 py-5 border-b border-gray-100 relative">
        <button onClick={onCerrar} aria-label="Cerrar menú"
          className="lg:hidden absolute right-4 top-1/2 -translate-y-1/2 p-1.5 text-gray-400 hover:text-gray-600">
          <X className="w-5 h-5" />
        </button>
        <p className="text-xs text-gray-400 font-medium uppercase tracking-wider">Panel de</p>
        <h2 className="text-lg font-bold text-glam-700">Administración</h2>
      </div>

      {/* Volver al sitio */}
      <div className="px-3 py-3 border-b border-gray-100">
        <Link
          to="/"
          onClick={onCerrar}
          className="flex items-center gap-2 px-3 py-2 rounded-lg text-sm text-gray-500 hover:bg-gray-50 hover:text-gray-800 transition-colors"
        >
          <Home className="w-4 h-4 shrink-0" />
          Volver al sitio
        </Link>
      </div>

      {/* Ítems de navegación */}
      <nav className="flex-1 py-4 px-3">
        <ul className="flex flex-col gap-1">
          {itemsNav.map(({ etiqueta, ruta, Icono }) => (
            <li key={ruta}>
              <NavLink
                to={ruta}
                onClick={onCerrar}
                className={() =>
                  clsx(
                    'flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm transition-colors',
                    ruta === rutaActiva
                      ? 'bg-glam-50 text-glam-700 font-semibold'
                      : 'text-gray-600 hover:bg-gray-50 hover:text-gray-900'
                  )
                }
              >
                <Icono className="w-4 h-4 shrink-0" />
                {etiqueta}
              </NavLink>
            </li>
          ))}
        </ul>
      </nav>
    </aside>
  )
}
