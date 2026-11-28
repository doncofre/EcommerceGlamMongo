import { useState, useEffect, useCallback } from 'react'
import { Link } from 'react-router-dom'
import { getVentas, type FiltrosVenta, type PaginaVentas } from '../../api/ventas.api'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Badge, badgeDeEstadoVenta } from '../../components/ui/Badge'
import { Button } from '../../components/ui/Button'
import { formatearPrecio, formatearFechaHora } from '../../helpers/formato.helpers'

// =============================================
// VENTAS ADMIN PAGE
// Lista de todas las ventas con filtros y paginación.
// =============================================

const estadosVenta = [
  { id: 1, nombre: 'Pendiente' },
  { id: 2, nombre: 'Completada' },
  { id: 3, nombre: 'Cancelada' },
  { id: 4, nombre: 'Reembolsada' },
]

export function AdminVentas() {
  const [pagina, setPagina] = useState<PaginaVentas | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  const [estadoId, setEstadoId] = useState<number | undefined>()
  const [fechaDesde, setFechaDesde] = useState('')
  const [fechaHasta, setFechaHasta] = useState('')
  const [paginaActual, setPaginaActual] = useState(1)

  const cargar = useCallback(async () => {
    setCargando(true)
    setError('')
    const filtros: FiltrosVenta = {
      estadoId,
      fechaDesde: fechaDesde || undefined,
      fechaHasta: fechaHasta || undefined,
      pagina: paginaActual,
      porPagina: 25,
    }
    try {
      const resultado = await getVentas(filtros)
      setPagina(resultado)
    } catch {
      setError('No se pudieron cargar las ventas.')
    } finally {
      setCargando(false)
    }
  }, [estadoId, fechaDesde, fechaHasta, paginaActual])

  useEffect(() => { cargar() }, [cargar])

  return (
    <div className="p-4 sm:p-6">
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Ventas</h1>
        <Link to="/admin/ventas/nueva">
          <Button tamaño="sm">+ Nueva venta</Button>
        </Link>
      </div>

      {/* Filtros */}
      <div className="card p-4 flex flex-wrap gap-3 mb-4">
        <select
          value={estadoId ?? ''}
          onChange={(e) => { setEstadoId(e.target.value ? Number(e.target.value) : undefined); setPaginaActual(1) }}
          className="input text-sm"
        >
          <option value="">Todos los estados</option>
          {estadosVenta.map((e) => (
            <option key={e.id} value={e.id}>{e.nombre}</option>
          ))}
        </select>

        <input
          type="date"
          value={fechaDesde}
          onChange={(e) => { setFechaDesde(e.target.value); setPaginaActual(1) }}
          className="input text-sm"
        />
        <input
          type="date"
          value={fechaHasta}
          onChange={(e) => { setFechaHasta(e.target.value); setPaginaActual(1) }}
          className="input text-sm"
        />
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      {cargando ? (
        <div className="flex justify-center py-16"><Spinner /></div>
      ) : (
        <>
          <div className="card p-0 overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b border-gray-100">
                <tr>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">ID</th>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Fecha</th>
                  <th className="hidden md:table-cell text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Cliente</th>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Total</th>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Estado</th>
                  <th className="px-2.5 sm:px-4 py-3" />
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {pagina?.items.map((venta) => (
                  <tr key={venta.id} className="hover:bg-gray-50">
                    <td className="px-2.5 sm:px-4 py-3 font-medium text-gray-700">#{venta.id}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-gray-500 text-xs sm:text-sm">{formatearFechaHora(venta.fechaVenta)}</td>
                    <td className="hidden md:table-cell px-2.5 sm:px-4 py-3 text-gray-600">
                      {venta.nombreCliente ?? <span className="text-gray-400 italic">Venta local</span>}
                    </td>
                    <td className="px-2.5 sm:px-4 py-3 font-semibold text-glam-700">{formatearPrecio(venta.total)}</td>
                    <td className="px-2.5 sm:px-4 py-3">
                      <Badge variante={badgeDeEstadoVenta(venta.estadoVentaId)}>
                        {venta.estadoVenta}
                      </Badge>
                    </td>
                    <td className="px-2.5 sm:px-4 py-3">
                      <Link to={`/admin/ventas/${venta.id}`} className="text-glam-500 hover:underline text-xs">
                        Ver
                      </Link>
                    </td>
                  </tr>
                ))}
                {pagina?.items.length === 0 && (
                  <tr>
                    <td colSpan={6} className="px-2.5 sm:px-4 py-10 text-center text-gray-400">
                      No hay ventas con los filtros seleccionados.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          {/* Paginación */}
          {pagina && pagina.totalPaginas > 1 && (
            <div className="flex justify-center gap-2 mt-4">
              <Button variante="secondary" tamaño="sm" disabled={paginaActual === 1} onClick={() => setPaginaActual((p) => p - 1)}>
                ← Anterior
              </Button>
              <span className="flex items-center text-sm text-gray-500 px-3">
                {paginaActual} / {pagina.totalPaginas}
              </span>
              <Button variante="secondary" tamaño="sm" disabled={paginaActual === pagina.totalPaginas} onClick={() => setPaginaActual((p) => p + 1)}>
                Siguiente →
              </Button>
            </div>
          )}
        </>
      )}
    </div>
  )
}
