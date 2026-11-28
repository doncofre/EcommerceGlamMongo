import { useState, useEffect, useCallback } from 'react'
import {
  getProductosMasVendidos,
  getClientesRanking,
  getEstadisticas,
  getVentasAnuales,
  getGastosAnuales,
  type ProductoVendido,
  type PaginaClientes,
  type EstadisticasVentas,
  type VentaPorMes,
  type GastosResumen,
} from '../../api/reportes.api'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Button } from '../../components/ui/Button'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// REPORTES ADMIN PAGE
// Tabs: Estadísticas | Productos | Clientes | Ventas anuales | Gastos
// =============================================

type Tab = 'estadisticas' | 'productos' | 'clientes' | 'ventas-anuales' | 'gastos'

const hoy = new Date()
const primerDiaMes = new Date(hoy.getFullYear(), hoy.getMonth(), 1).toISOString().split('T')[0]
const hoyStr = hoy.toISOString().split('T')[0]
const añoActual = hoy.getFullYear()

export function AdminReportes() {
  const [tab, setTab] = useState<Tab>('estadisticas')
  const [cargando, setCargando] = useState(false)
  const [error, setError] = useState('')

  // Estadísticas
  const [desde, setDesde] = useState(primerDiaMes)
  const [hasta, setHasta] = useState(hoyStr)
  const [stats, setStats] = useState<EstadisticasVentas | null>(null)

  // Productos más vendidos
  const [productosDDesde, setProductosDDesde] = useState(primerDiaMes)
  const [productosDHasta, setProductosDHasta] = useState(hoyStr)
  const [productos, setProductos] = useState<ProductoVendido[]>([])

  // Clientes ranking
  const [paginaClientes, setPaginaClientes] = useState(1)
  const [ranking, setRanking] = useState<PaginaClientes | null>(null)

  // Ventas anuales
  const [añoVentas, setAñoVentas] = useState(añoActual)
  const [ventasAnuales, setVentasAnuales] = useState<VentaPorMes[]>([])

  // Gastos anuales
  const [añoGastos, setAñoGastos] = useState(añoActual)
  const [gastos, setGastos] = useState<GastosResumen | null>(null)

  const cargar = useCallback(async () => {
    setCargando(true)
    setError('')
    try {
      if (tab === 'estadisticas') {
        const data = await getEstadisticas(desde, hasta)
        setStats(data)
      } else if (tab === 'productos') {
        const data = await getProductosMasVendidos(productosDDesde, productosDHasta, 20)
        setProductos(data)
      } else if (tab === 'clientes') {
        const data = await getClientesRanking(paginaClientes, 25)
        setRanking(data)
      } else if (tab === 'ventas-anuales') {
        const data = await getVentasAnuales(añoVentas)
        setVentasAnuales(data)
      } else if (tab === 'gastos') {
        const data = await getGastosAnuales(añoGastos)
        setGastos(data)
      }
    } catch {
      setError('No se pudieron cargar los datos.')
    } finally {
      setCargando(false)
    }
  }, [tab, desde, hasta, productosDDesde, productosDHasta, paginaClientes, añoVentas, añoGastos])

  useEffect(() => { cargar() }, [cargar])

  const tabs: { id: Tab; label: string }[] = [
    { id: 'estadisticas', label: 'Estadísticas' },
    { id: 'productos', label: 'Productos top' },
    { id: 'clientes', label: 'Ranking clientes' },
    { id: 'ventas-anuales', label: 'Ventas anuales' },
    { id: 'gastos', label: 'Gastos anuales' },
  ]

  const maxBarVentas = ventasAnuales.length ? Math.max(...ventasAnuales.map(v => v.montoTotal), 1) : 1
  const maxBarGastos = gastos?.porMes.length ? Math.max(...gastos.porMes.map(g => g.total), 1) : 1

  return (
    <div className="p-4 sm:p-6 max-w-6xl">
      <h1 className="text-xl sm:text-2xl font-bold text-gray-900 mb-6">Reportes</h1>

      {/* Tabs */}
      {/* Celular: botones en varias filas (todos visibles). Desde sm: pestañas subrayadas */}
      <div className="flex flex-wrap gap-2 mb-6 sm:flex-nowrap sm:gap-1 sm:border-b sm:border-gray-100">
        {tabs.map((t) => (
          <button key={t.id} onClick={() => { setTab(t.id); setPaginaClientes(1) }}
            className={`px-3 py-1.5 rounded-full border text-sm font-medium whitespace-nowrap transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-glam-200
              sm:px-4 sm:py-2 sm:rounded-none sm:border-0 sm:border-b-2 sm:-mb-px sm:bg-transparent ${
              tab === t.id
                ? 'bg-glam-50 border-glam-200 text-glam-700 sm:border-glam-500'
                : 'border-gray-200 text-gray-500 hover:text-gray-700 sm:border-transparent'
            }`}>
            {t.label}
          </button>
        ))}
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}
      {cargando && <div className="flex justify-center py-16"><Spinner /></div>}

      {/* ─── ESTADÍSTICAS ─── */}
      {tab === 'estadisticas' && !cargando && (
        <div className="flex flex-col gap-6">
          {/* Filtros de fecha */}
          <div className="flex items-center gap-3 flex-wrap">
            <label className="text-sm text-gray-600">Desde</label>
            <input type="date" value={desde} onChange={(e) => setDesde(e.target.value)} className="input text-sm w-auto" />
            <label className="text-sm text-gray-600">Hasta</label>
            <input type="date" value={hasta} onChange={(e) => setHasta(e.target.value)} className="input text-sm w-auto" />
            <Button tamaño="sm" onClick={cargar}>Aplicar</Button>
          </div>

          {stats && (
            <>
              {/* Métricas principales */}
              <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
                {[
                  { label: 'Total ventas', valor: stats.totalVentas.toString(), sub: 'en el período' },
                  { label: 'Ingresos', valor: formatearPrecio(stats.montoTotal), sub: 'completadas' },
                  { label: 'Ticket promedio', valor: formatearPrecio(stats.ticketPromedio), sub: '' },
                  { label: 'Pendientes', valor: stats.ventasPendientes.toString(), sub: 'sin completar' },
                ].map((m) => (
                  <div key={m.label} className="card p-4">
                    <p className="text-xs text-gray-400 mb-1">{m.label}</p>
                    <p className="text-2xl font-bold text-gray-900">{m.valor}</p>
                    {m.sub && <p className="text-xs text-gray-400 mt-0.5">{m.sub}</p>}
                  </div>
                ))}
              </div>

              {/* Por estado */}
              <div className="card p-4">
                <p className="text-sm font-semibold text-gray-700 mb-3">Por estado</p>
                <div className="flex gap-6 text-sm">
                  <div><span className="text-green-600 font-bold">{stats.ventasCompletadas}</span> <span className="text-gray-500">completadas</span></div>
                  <div><span className="text-yellow-600 font-bold">{stats.ventasPendientes}</span> <span className="text-gray-500">pendientes</span></div>
                  <div><span className="text-red-500 font-bold">{stats.ventasCanceladas}</span> <span className="text-gray-500">canceladas</span></div>
                </div>
              </div>

              {/* Por método de pago */}
              {stats.porMetodoPago.length > 0 && (
                <div className="card p-0 overflow-x-auto">
                  <p className="text-sm font-semibold text-gray-700 p-4 border-b border-gray-50">Por método de pago</p>
                  <table className="w-full text-sm">
                    <thead className="bg-gray-50">
                      <tr>
                        <th className="text-left px-2.5 sm:px-4 py-2 text-xs font-medium text-gray-500 uppercase">Método</th>
                        <th className="text-right px-2.5 sm:px-4 py-2 text-xs font-medium text-gray-500 uppercase">Transacciones</th>
                        <th className="text-right px-2.5 sm:px-4 py-2 text-xs font-medium text-gray-500 uppercase">Monto</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-gray-50">
                      {stats.porMetodoPago.map((mp) => (
                        <tr key={mp.metodoPago} className="hover:bg-gray-50">
                          <td className="px-2.5 sm:px-4 py-3 font-medium text-gray-700">{mp.metodoPago}</td>
                          <td className="px-2.5 sm:px-4 py-3 text-right text-gray-600">{mp.cantidadVentas}</td>
                          <td className="px-2.5 sm:px-4 py-3 text-right font-semibold text-glam-700">{formatearPrecio(mp.monto)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {/* Ventas por mes en el período */}
              {stats.porMes.length > 1 && (
                <div className="card p-4">
                  <p className="text-sm font-semibold text-gray-700 mb-4">Evolución por mes</p>
                  <div className="flex items-end gap-2 h-40">
                    {stats.porMes.map((m) => {
                      const max = Math.max(...stats.porMes.map(x => x.montoTotal), 1)
                      const h = (m.montoTotal / max) * 100
                      return (
                        <div key={`${m.año}-${m.mes}`} className="flex-1 flex flex-col items-center gap-1">
                          <span className="text-xs text-gray-400">{formatearPrecio(m.montoTotal)}</span>
                          <div className="w-full bg-glam-500 rounded-t" style={{ height: `${h}%` }} />
                          <span className="text-xs text-gray-400">{m.nombreMes}</span>
                        </div>
                      )
                    })}
                  </div>
                </div>
              )}
            </>
          )}
        </div>
      )}

      {/* ─── PRODUCTOS MÁS VENDIDOS ─── */}
      {tab === 'productos' && !cargando && (
        <div className="flex flex-col gap-4">
          <div className="flex items-center gap-3 flex-wrap">
            <label className="text-sm text-gray-600">Desde</label>
            <input type="date" value={productosDDesde} onChange={(e) => setProductosDDesde(e.target.value)} className="input text-sm" />
            <label className="text-sm text-gray-600">Hasta</label>
            <input type="date" value={productosDHasta} onChange={(e) => setProductosDHasta(e.target.value)} className="input text-sm" />
            <Button tamaño="sm" onClick={cargar}>Aplicar</Button>
          </div>
          <div className="card p-0 overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b">
                <tr>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">#</th>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Producto</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Unidades</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Total generado</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {productos.map((p, i) => (
                  <tr key={p.productoId} className="hover:bg-gray-50">
                    <td className="px-2.5 sm:px-4 py-3 text-gray-400 text-xs">{i + 1}</td>
                    <td className="px-2.5 sm:px-4 py-3 font-medium text-gray-800">{p.nombre}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-right text-gray-600">{p.cantidadVendida}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-right font-semibold text-glam-700">{formatearPrecio(p.totalGenerado)}</td>
                  </tr>
                ))}
                {productos.length === 0 && (
                  <tr><td colSpan={4} className="px-2.5 sm:px-4 py-10 text-center text-gray-400">Sin datos en el período.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* ─── RANKING DE CLIENTES ─── */}
      {tab === 'clientes' && !cargando && ranking && (
        <div className="flex flex-col gap-4">
          <div className="flex items-center justify-between">
            <p className="text-sm text-gray-500">{ranking.totalItems} clientes con compras registradas</p>
          </div>
          <div className="card p-0 overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b">
                <tr>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">#</th>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Cliente</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Compras</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Total gastado</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {ranking.items.map((c, i) => {
                  const pos = (paginaClientes - 1) * 25 + i + 1
                  return (
                    <tr key={c.usuarioId} className="hover:bg-gray-50">
                      <td className="px-2.5 sm:px-4 py-3">
                        <span className={`text-sm font-bold ${pos <= 3 ? 'text-glam-600' : 'text-gray-400'}`}>
                          {pos <= 3 ? ['🥇', '🥈', '🥉'][pos - 1] : `#${pos}`}
                        </span>
                      </td>
                      <td className="px-2.5 sm:px-4 py-3">
                        <p className="font-medium text-gray-800">{c.nombre}</p>
                        <p className="text-xs text-gray-400">{c.email}</p>
                      </td>
                      <td className="px-2.5 sm:px-4 py-3 text-right text-gray-600">{c.cantidadCompras}</td>
                      <td className="px-2.5 sm:px-4 py-3 text-right font-bold text-glam-700">{formatearPrecio(c.totalGastado)}</td>
                    </tr>
                  )
                })}
                {ranking.items.length === 0 && (
                  <tr><td colSpan={4} className="px-2.5 sm:px-4 py-10 text-center text-gray-400">Sin datos.</td></tr>
                )}
              </tbody>
            </table>
          </div>
          {/* Paginación */}
          {ranking.totalPaginas > 1 && (
            <div className="flex justify-center gap-2">
              <Button variante="secondary" tamaño="sm" disabled={paginaClientes === 1}
                onClick={() => setPaginaClientes((p) => p - 1)}>← Anterior</Button>
              <span className="flex items-center text-sm text-gray-500 px-3">
                {paginaClientes} / {ranking.totalPaginas}
              </span>
              <Button variante="secondary" tamaño="sm" disabled={paginaClientes === ranking.totalPaginas}
                onClick={() => setPaginaClientes((p) => p + 1)}>Siguiente →</Button>
            </div>
          )}
        </div>
      )}

      {/* ─── VENTAS ANUALES ─── */}
      {tab === 'ventas-anuales' && !cargando && (
        <div className="flex flex-col gap-4">
          <div className="flex items-center gap-3">
            <label className="text-sm text-gray-600">Año</label>
            <select value={añoVentas} onChange={(e) => setAñoVentas(Number(e.target.value))} className="input text-sm w-28">
              {[añoActual, añoActual - 1, añoActual - 2].map((a) => <option key={a} value={a}>{a}</option>)}
            </select>
            <Button tamaño="sm" onClick={cargar}>Actualizar</Button>
            <span className="text-sm text-gray-500 ml-auto">
              Total: <strong>{formatearPrecio(ventasAnuales.reduce((a, v) => a + v.montoTotal, 0))}</strong>
            </span>
          </div>
          {/* Gráfico de barras */}
          <div className="card p-4">
            <p className="text-sm font-semibold text-gray-700 mb-4">Ventas mensuales {añoVentas}</p>
            <div className="flex items-end gap-2 h-48">
              {ventasAnuales.map((m) => {
                const h = maxBarVentas > 0 ? (m.montoTotal / maxBarVentas) * 100 : 0
                return (
                  <div key={m.mes} className="flex-1 flex flex-col items-center gap-1 group">
                    <div className="relative w-full">
                      <span className="absolute -top-5 left-1/2 -translate-x-1/2 text-xs text-gray-400 opacity-0 group-hover:opacity-100 whitespace-nowrap">
                        {formatearPrecio(m.montoTotal)}
                      </span>
                    </div>
                    <div className={`w-full rounded-t transition-all ${m.montoTotal > 0 ? 'bg-glam-500' : 'bg-gray-100'}`}
                      style={{ height: `${Math.max(h, m.montoTotal > 0 ? 4 : 0)}%` }} />
                    <span className="text-xs text-gray-400">{m.nombreMes.slice(0, 3)}</span>
                  </div>
                )
              })}
            </div>
          </div>
          {/* Tabla */}
          <div className="card p-0 overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b">
                <tr>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Mes</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Ventas</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Total</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {ventasAnuales.map((m) => (
                  <tr key={m.mes} className={`hover:bg-gray-50 ${m.montoTotal === 0 ? 'opacity-40' : ''}`}>
                    <td className="px-2.5 sm:px-4 py-3 text-gray-700">{m.nombreMes}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-right text-gray-600">{m.cantidadVentas}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-right font-semibold text-glam-700">{formatearPrecio(m.montoTotal)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* ─── GASTOS ANUALES ─── */}
      {tab === 'gastos' && !cargando && gastos && (
        <div className="flex flex-col gap-4">
          <div className="flex items-center gap-3">
            <label className="text-sm text-gray-600">Año</label>
            <select value={añoGastos} onChange={(e) => setAñoGastos(Number(e.target.value))} className="input text-sm w-28">
              {[añoActual, añoActual - 1, añoActual - 2].map((a) => <option key={a} value={a}>{a}</option>)}
            </select>
            <Button tamaño="sm" onClick={cargar}>Actualizar</Button>
            <span className="text-sm text-gray-500 ml-auto">
              Gasto total {gastos.año}: <strong>{formatearPrecio(gastos.totalAnual)}</strong>
            </span>
          </div>
          {/* Gráfico */}
          <div className="card p-4">
            <p className="text-sm font-semibold text-gray-700 mb-4">Gastos en compras {gastos.año}</p>
            <div className="flex items-end gap-2 h-48">
              {gastos.porMes.map((m) => {
                const h = maxBarGastos > 0 ? (m.total / maxBarGastos) * 100 : 0
                return (
                  <div key={m.mes} className="flex-1 flex flex-col items-center gap-1 group">
                    <div className={`w-full rounded-t transition-all ${m.total > 0 ? 'bg-orange-400' : 'bg-gray-100'}`}
                      style={{ height: `${Math.max(h, m.total > 0 ? 4 : 0)}%` }} />
                    <span className="text-xs text-gray-400">{m.nombreMes.slice(0, 3)}</span>
                  </div>
                )
              })}
            </div>
          </div>
          {/* Tabla */}
          <div className="card p-0 overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b">
                <tr>
                  <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Mes</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Compras</th>
                  <th className="text-right px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Total gastado</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-50">
                {gastos.porMes.map((m) => (
                  <tr key={m.mes} className={`hover:bg-gray-50 ${m.total === 0 ? 'opacity-40' : ''}`}>
                    <td className="px-2.5 sm:px-4 py-3 text-gray-700">{m.nombreMes}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-right text-gray-600">{m.cantidadCompras}</td>
                    <td className="px-2.5 sm:px-4 py-3 text-right font-semibold text-orange-600">{formatearPrecio(m.total)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  )
}
