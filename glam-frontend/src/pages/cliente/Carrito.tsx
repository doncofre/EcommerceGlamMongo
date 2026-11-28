import { Link, useNavigate } from 'react-router-dom'
import { Trash2, ShoppingBag } from 'lucide-react'
import { useCarrito } from '../../hooks/useCarrito'
import { useAuth } from '../../hooks/useAuth'
import { Button } from '../../components/ui/Button'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// CARRITO PAGE
// Muestra los ítems del carrito y permite proceder al checkout.
// Cualquier usuario (con o sin sesión) puede ver el carrito,
// pero necesita sesión para finalizar la compra.
// =============================================

export function Carrito() {
  const { items, quitarItem, actualizarCantidad, subtotal } = useCarrito()
  const { estaAutenticado } = useAuth()
  const navigate = useNavigate()

  if (items.length === 0) {
    return (
      <div className="max-w-2xl mx-auto px-4 py-16 text-center">
        <ShoppingBag className="w-16 h-16 text-glam-200 mx-auto mb-4" />
        <h2 className="text-xl font-semibold text-gray-700 mb-2">Tu carrito está vacío</h2>
        <p className="text-gray-400 mb-6">Agregá productos desde el catálogo para comenzar.</p>
        <Link to="/catalogo">
          <Button>Ver productos</Button>
        </Link>
      </div>
    )
  }

  const handleProceder = () => {
    if (!estaAutenticado) {
      navigate('/login', { state: { from: '/checkout' } })
    } else {
      navigate('/checkout')
    }
  }

  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <h1 className="text-2xl font-bold text-gray-900 mb-6">Carrito de compras</h1>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Lista de ítems */}
        <div className="lg:col-span-2 flex flex-col gap-3">
          {items.map((item) => (
            <div key={item.productoId} className="card p-4 flex items-center gap-4">
              {/* Info */}
              <div className="flex-1 min-w-0">
                <p className="font-medium text-gray-800 text-sm truncate">{item.nombre}</p>
                {item.variante && <p className="text-xs text-gray-500 truncate">Color / Variante: {item.variante}</p>}
                <p className="text-sm text-glam-600 font-semibold">
                  {formatearPrecio(item.precioUnitario)}
                </p>
              </div>

              {/* Selector de cantidad */}
              <div className="flex items-center border border-gray-200 rounded-lg overflow-hidden shrink-0">
                <button
                  onClick={() => actualizarCantidad(item.productoId, item.cantidad - 1)}
                  className="px-2 py-1 text-gray-500 hover:bg-gray-100"
                >
                  −
                </button>
                <span className="px-3 py-1 text-sm font-medium w-10 text-center">
                  {item.cantidad}
                </span>
                <button
                  onClick={() => actualizarCantidad(item.productoId, item.cantidad + 1)}
                  className="px-2 py-1 text-gray-500 hover:bg-gray-100"
                >
                  +
                </button>
              </div>

              {/* Subtotal del ítem */}
              <span className="text-sm font-bold text-gray-700 w-20 text-right shrink-0">
                {formatearPrecio(item.precioUnitario * item.cantidad)}
              </span>

              {/* Quitar */}
              <button
                onClick={() => quitarItem(item.productoId)}
                className="text-gray-300 hover:text-red-500 transition-colors shrink-0"
                aria-label="Quitar del carrito"
              >
                <Trash2 className="w-4 h-4" />
              </button>
            </div>
          ))}
        </div>

        {/* Resumen */}
        <div className="card p-5 h-fit">
          <h2 className="font-semibold text-gray-800 mb-4">Resumen</h2>

          <div className="flex justify-between text-sm text-gray-600 mb-2">
            <span>Subtotal</span>
            <span>{formatearPrecio(subtotal)}</span>
          </div>
          <div className="flex justify-between text-sm text-gray-400 mb-4">
            <span>Descuentos</span>
            <span>Se calculan al finalizar</span>
          </div>

          <div className="border-t border-gray-100 pt-4 mb-4">
            <div className="flex justify-between font-bold text-gray-900">
              <span>Subtotal</span>
              <span>{formatearPrecio(subtotal)}</span>
            </div>
          </div>

          <Button className="w-full" onClick={handleProceder}>
            {estaAutenticado ? 'Finalizar compra' : 'Iniciar sesión para comprar'}
          </Button>

          {!estaAutenticado && (
            <p className="text-xs text-center text-gray-400 mt-2">
              Necesitás una cuenta para comprar online.{' '}
              <Link to="/registro" className="text-glam-600 hover:underline">
                Registrate gratis
              </Link>
            </p>
          )}
        </div>
      </div>
    </div>
  )
}
