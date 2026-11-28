import { useState, useEffect } from 'react'
import { useParams, Link } from 'react-router-dom'
import { ShoppingCart, ArrowLeft } from 'lucide-react'
import { getProducto } from '../../api/productos.api'
import type { Producto } from '../../types/producto.types'
import { useCarrito } from '../../hooks/useCarrito'
import { Button } from '../../components/ui/Button'
import { Badge } from '../../components/ui/Badge'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// DETALLE PRODUCTO PAGE
// Muestra la información completa de un producto.
// =============================================

export function DetalleProducto() {
  const { id } = useParams<{ id: string }>()
  const { agregarItem } = useCarrito()

  const [producto, setProducto] = useState<Producto | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [cantidad, setCantidad] = useState(1)
  const [agregado, setAgregado] = useState(false)

  useEffect(() => {
    if (!id) return
    setCargando(true)
    getProducto(Number(id))
      .then(setProducto)
      .catch(() => setError('No se encontró el producto.'))
      .finally(() => setCargando(false))
  }, [id])

  const handleAgregar = () => {
    if (!producto) return
    agregarItem(
      { ...producto, categoriaNombre: producto.categoria },
      cantidad
    )
    setAgregado(true)
    setTimeout(() => setAgregado(false), 2000)
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>
  if (error) return (
    <div className="max-w-xl mx-auto py-12 px-4">
      <AlertaMensaje tipo="error">{error}</AlertaMensaje>
      <Link to="/catalogo" className="block mt-4 text-glam-600 hover:underline text-sm">
        ← Volver al catálogo
      </Link>
    </div>
  )
  if (!producto) return null

  const sinStock = producto.stock === 0

  return (
    <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Breadcrumb */}
      <Link to="/catalogo" className="inline-flex items-center gap-1 text-sm text-glam-600 hover:underline mb-6">
        <ArrowLeft className="w-4 h-4" />
        Volver al catálogo
      </Link>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-10">
        {/* Imagen */}
        <div className="aspect-square bg-glam-50 rounded-xl overflow-hidden">
          {producto.imagenUrl ? (
            <img src={producto.imagenUrl} alt={producto.nombre} className="w-full h-full object-cover" />
          ) : (
            <div className="w-full h-full flex items-center justify-center text-7xl text-glam-200">
              💅
            </div>
          )}
        </div>

        {/* Info */}
        <div className="flex flex-col gap-4">
          {producto.categoria && (
            <Badge>{producto.categoria}</Badge>
          )}

          <h1 className="text-2xl font-bold text-gray-900">{producto.nombre}</h1>

          {producto.marca && (
            <p className="text-sm text-gray-500">Marca: <span className="font-medium">{producto.marca}</span></p>
          )}

          {producto.variante && (
            <p className="text-sm text-gray-500">Color / Variante: <span className="font-medium text-gray-800">{producto.variante}</span></p>
          )}

          {producto.codigoBarra && (
            <p className="text-xs text-gray-400">Código: {producto.codigoBarra}</p>
          )}

          {producto.descripcion && (
            <p className="text-sm text-gray-600 leading-relaxed">{producto.descripcion}</p>
          )}

          {/* Precio */}
          <div className="flex items-baseline gap-3 mt-2">
            <span className="text-3xl font-bold text-glam-700">
              {formatearPrecio(producto.precioVenta)}
            </span>
            {producto.descuento && producto.descuento > 0 && (
              <Badge variante="success">{producto.descuento}% OFF</Badge>
            )}
          </div>

          {/* Stock */}
          <p className={`text-sm ${sinStock ? 'text-red-600' : 'text-green-600'}`}>
            {sinStock ? '✗ Sin stock disponible' : `✓ Stock disponible (${producto.stock} unidades)`}
          </p>

          {/* Selector de cantidad + botón agregar */}
          {!sinStock && (
            <div className="flex items-center gap-3 mt-2">
              <div className="flex items-center border border-gray-200 rounded-lg overflow-hidden">
                <button
                  onClick={() => setCantidad((c) => Math.max(1, c - 1))}
                  className="px-3 py-2 text-gray-600 hover:bg-gray-100 transition-colors"
                >
                  −
                </button>
                <span className="px-4 py-2 text-sm font-medium w-12 text-center">{cantidad}</span>
                <button
                  onClick={() => setCantidad((c) => Math.min(producto.stock, c + 1))}
                  className="px-3 py-2 text-gray-600 hover:bg-gray-100 transition-colors"
                >
                  +
                </button>
              </div>

              <Button onClick={handleAgregar} tamaño="lg" className="flex-1">
                <ShoppingCart className="w-5 h-5" />
                {agregado ? '¡Agregado!' : 'Agregar al carrito'}
              </Button>
            </div>
          )}
        </div>
      </div>
    </div>
  )
}
