import { useState, useEffect } from 'react'
import { useParams, Link } from 'react-router-dom'
import { ArrowLeft, Package, MapPin, Truck, CheckCircle, Clock, XCircle } from 'lucide-react'
import { getMiVenta } from '../../api/ventas.api'
import type { Venta } from '../../types/venta.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Badge, badgeDeEstadoVenta } from '../../components/ui/Badge'
import { formatearPrecio, formatearFecha, formatearFechaHora } from '../../helpers/formato.helpers'

// =============================================
// DETALLE DE PEDIDO — CLIENTE
// Vista de solo lectura del pedido del usuario.
// =============================================

// Timeline de pasos del envío
const PASOS_ENVIO = [
  { id: 1, label: 'Preparando' },
  { id: 2, label: 'Despachado' },
  { id: 3, label: 'Entregado' },
]

export function DetallePedido() {
  const { id } = useParams<{ id: string }>()
  const [venta, setVenta] = useState<Venta | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!id) return
    getMiVenta(Number(id))
      .then(setVenta)
      .catch(() => setError('No se pudo cargar el pedido.'))
      .finally(() => setCargando(false))
  }, [id])

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  if (error || !venta) return (
    <div className="max-w-2xl mx-auto px-4 py-8">
      <AlertaMensaje tipo="error">{error || 'Pedido no encontrado.'}</AlertaMensaje>
      <Link to="/mis-pedidos" className="text-glam-500 hover:underline text-sm mt-4 inline-block">
        ← Volver a mis pedidos
      </Link>
    </div>
  )

  const estadoId = venta.estadoVentaId ?? 1
  const envio = venta.envio

  return (
    <div className="max-w-2xl mx-auto px-4 sm:px-6 lg:px-8 py-8">

      {/* Encabezado */}
      <div className="flex items-center gap-3 mb-6">
        <Link to="/mis-pedidos" className="p-2 rounded-lg hover:bg-gray-100 text-gray-500 transition-colors">
          <ArrowLeft className="w-5 h-5" />
        </Link>
        <div className="flex-1">
          <h1 className="text-xl font-bold text-gray-900">Pedido #{venta.id}</h1>
          <p className="text-sm text-gray-400 mt-0.5">{formatearFechaHora(venta.fechaVenta)}</p>
        </div>
        <Badge variante={badgeDeEstadoVenta(estadoId)} className="text-sm px-3 py-1">
          {venta.estadoVenta}
        </Badge>
      </div>

      {/* Timeline de envío (solo ventas online con envío) */}
      {envio && envio.estadoEnvioId !== 4 && (
        <div className="card p-5 mb-4">
          <p className="text-xs text-gray-400 uppercase font-medium mb-4">Estado del envío</p>

          {/* Pasos */}
          <div className="flex items-center gap-0 mb-4">
            {PASOS_ENVIO.map((paso, i) => {
              const activo = envio.estadoEnvioId >= paso.id
              const esCurrent = envio.estadoEnvioId === paso.id
              return (
                <div key={paso.id} className="flex items-center flex-1">
                  <div className="flex flex-col items-center">
                    <div className={`w-8 h-8 rounded-full flex items-center justify-center text-xs font-bold border-2 transition-colors
                      ${activo ? 'bg-glam-500 border-glam-500 text-white' : 'bg-white border-gray-200 text-gray-400'}
                      ${esCurrent ? 'ring-2 ring-glam-200' : ''}`}>
                      {activo ? '✓' : paso.id}
                    </div>
                    <p className={`text-xs mt-1 font-medium ${activo ? 'text-glam-600' : 'text-gray-400'}`}>
                      {paso.label}
                    </p>
                  </div>
                  {i < PASOS_ENVIO.length - 1 && (
                    <div className={`flex-1 h-0.5 mb-4 mx-1 ${envio.estadoEnvioId > paso.id ? 'bg-glam-400' : 'bg-gray-200'}`} />
                  )}
                </div>
              )
            })}
          </div>

          {/* Info adicional del envío */}
          <div className="flex flex-col gap-1.5 text-sm">
            {envio.nroSeguimiento && (
              <div className="flex items-center gap-2 text-gray-600">
                <Truck className="w-3.5 h-3.5 text-gray-400 shrink-0" />
                <span>Nº de seguimiento: <strong>{envio.nroSeguimiento}</strong></span>
              </div>
            )}
            {envio.fechaEstimada && (
              <div className="flex items-center gap-2 text-gray-600">
                <Clock className="w-3.5 h-3.5 text-gray-400 shrink-0" />
                <span>Entrega estimada: <strong>{formatearFecha(envio.fechaEstimada)}</strong></span>
              </div>
            )}
            {envio.fechaEntrega && (
              <div className="flex items-center gap-2 text-green-600">
                <CheckCircle className="w-3.5 h-3.5 shrink-0" />
                <span>Entregado el {formatearFecha(envio.fechaEntrega)}</span>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Estado cancelado */}
      {envio && envio.estadoEnvioId === 4 && (
        <div className="flex items-center gap-2 p-3 rounded-lg bg-red-50 border border-red-100 text-red-600 text-sm mb-4">
          <XCircle className="w-4 h-4 shrink-0" />
          Envío cancelado
        </div>
      )}

      {/* Dirección de envío */}
      {envio && (
        <div className="card p-5 mb-4">
          <div className="flex items-center gap-2 mb-3">
            <MapPin className="w-4 h-4 text-gray-400" />
            <p className="text-xs text-gray-400 uppercase font-medium">Dirección de entrega</p>
          </div>
          <p className="text-sm text-gray-700">
            {envio.calle}{envio.piso ? `, ${envio.piso}` : ''}
          </p>
          <p className="text-sm text-gray-500">
            {envio.ciudad}, {envio.provincia} ({envio.codigoPostal})
          </p>
        </div>
      )}

      {/* Productos */}
      <div className="card p-5 mb-4">
        <div className="flex items-center gap-2 mb-3">
          <Package className="w-4 h-4 text-gray-400" />
          <p className="text-xs text-gray-400 uppercase font-medium">Productos</p>
        </div>
        <div className="divide-y divide-gray-50">
          {venta.detalles.map((item, i) => (
            <div key={i} className="flex items-center justify-between py-2.5">
              <div>
                <p className="text-sm font-medium text-gray-800">{item.nombreProducto ?? `Producto #${item.productoId}`}</p>
                <p className="text-xs text-gray-400">
                  {item.cantidad} × {formatearPrecio(item.precioVenta)}
                  {(item.descuento ?? 0) > 0 && (
                    <span className="text-green-600 ml-1">(-{item.descuento}%)</span>
                  )}
                </p>
              </div>
              <span className="text-sm font-semibold text-gray-700">{formatearPrecio(item.subtotal)}</span>
            </div>
          ))}
        </div>
      </div>

      {/* Resumen financiero */}
      <div className="card p-5 mb-4">
        <p className="text-xs text-gray-400 uppercase font-medium mb-3">Resumen</p>
        <div className="flex flex-col gap-1.5 text-sm">
          <div className="flex justify-between text-gray-600">
            <span>Subtotal</span>
            <span>{formatearPrecio(venta.subtotal)}</span>
          </div>
          {(venta.descuentoPrincipal ?? 0) > 0 && (
            <div className="flex justify-between text-green-600">
              <span>Descuento</span>
              <span>- {venta.descuentoPrincipal}%</span>
            </div>
          )}
          {(venta.descuentoCupon ?? 0) > 0 && (
            <div className="flex justify-between text-green-600">
              <span>Cupón {venta.codigoCupon}</span>
              <span>- {venta.descuentoCupon}%</span>
            </div>
          )}
          <div className="flex justify-between font-bold text-base border-t border-gray-100 pt-2 mt-1">
            <span>Total</span>
            <span className="text-glam-700">{formatearPrecio(venta.total)}</span>
          </div>
        </div>
      </div>

      {/* Pagos */}
      {venta.pagos.length > 0 && (
        <div className="card p-5">
          <p className="text-xs text-gray-400 uppercase font-medium mb-3">Pago</p>
          {venta.pagos.map((pago) => (
            <div key={pago.id} className="flex items-center justify-between text-sm">
              <div>
                <p className="font-medium text-gray-800">{pago.metodoPago}</p>
                <p className="text-xs text-gray-400">{pago.estadoPago}</p>
              </div>
              <span className="font-semibold text-gray-700">{formatearPrecio(pago.monto)}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
