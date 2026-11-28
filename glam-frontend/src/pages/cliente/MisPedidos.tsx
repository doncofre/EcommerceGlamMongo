import { useState, useEffect } from 'react'
import { Link } from 'react-router-dom'
import { getMisVentas } from '../../api/ventas.api'
import type { VentaListado } from '../../types/venta.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Badge, badgeDeEstadoVenta } from '../../components/ui/Badge'
import { formatearPrecio, formatearFecha } from '../../helpers/formato.helpers'

// =============================================
// MIS PEDIDOS PAGE
// Historial de compras del usuario autenticado.
// =============================================

// Nombres de los estados de venta
const estadosVenta: Record<number, string> = {
  1: 'Pendiente',
  2: 'Completada',
  3: 'Cancelada',
  4: 'Reembolsada',
}

export function MisPedidos() {
  const [ventas, setVentas] = useState<VentaListado[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    getMisVentas()
      .then(setVentas)
      .catch(() => setError('No se pudo cargar el historial de pedidos.'))
      .finally(() => setCargando(false))
  }, [])

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <h1 className="text-2xl font-bold text-gray-900 mb-6">Mis pedidos</h1>

      {error && <AlertaMensaje tipo="error">{error}</AlertaMensaje>}

      {!error && ventas.length === 0 && (
        <div className="text-center py-16 text-gray-400">
          <p className="mb-4">Todavía no hiciste ningún pedido.</p>
          <Link to="/catalogo" className="text-glam-600 hover:underline text-sm">
            Ver productos →
          </Link>
        </div>
      )}

      <div className="flex flex-col gap-3">
        {ventas.map((venta) => (
          <Link
            key={venta.id}
            to={`/mis-pedidos/${venta.id}`}
            className="card p-4 flex items-center gap-4 hover:border-glam-300 transition-colors"
          >
            <div className="flex-1 min-w-0">
              <div className="flex items-center gap-2 mb-1">
                <span className="text-sm font-medium text-gray-800">Pedido #{venta.id}</span>
                <Badge variante={badgeDeEstadoVenta(venta.estadoVentaId)}>
                  {estadosVenta[venta.estadoVentaId] ?? 'Desconocido'}
                </Badge>
              </div>
              <p className="text-xs text-gray-400">{formatearFecha(venta.fechaVenta)}</p>
              <p className="text-xs text-gray-500 mt-0.5">
                {venta.cantidadItems} producto{venta.cantidadItems !== 1 ? 's' : ''}
              </p>
            </div>
            <div className="text-right shrink-0">
              <p className="font-bold text-glam-700">{formatearPrecio(venta.total)}</p>
              <p className="text-xs text-glam-500 mt-0.5">Ver detalle →</p>
            </div>
          </Link>
        ))}
      </div>
    </div>
  )
}
