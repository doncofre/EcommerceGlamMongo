import { useState, useEffect } from 'react'
import { Link } from 'react-router-dom'
import { ShoppingCart, Package, TrendingUp, TrendingDown, Clock, Users } from 'lucide-react'
import {
  getResumenDashboard,
  getVentasAnuales,
  getGastosAnuales,
  type ResumenDashboard,
  type VentaPorMes,
  type GastosResumen,
} from '../../api/reportes.api'
import { Card } from '../../components/ui/Card'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// DASHBOARD ADMIN PAGE
// Vista general con métricas clave del negocio.
// Incluye gráficos de ventas y gastos anuales.
// =============================================

const añoActual = new Date().getFullYear()

export function Dashboard() {
  const [resumen, setResumen] = useState<ResumenDashboard | null>(null)
  const [ventasAnuales, setVentasAnuales] = useState<VentaPorMes[]>([])
  const [gastos, setGastos] = useState<GastosResumen | null>(null)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    Promise.all([
      getResumenDashboard(),
      getVentasAnuales(añoActual),
      getGastosAnuales(añoActual),
    ])
      .then(([res, ventas, gasto]) => {
        setResumen(res)
        setVentasAnuales(ventas)
        setGastos(gasto)
      })
      .catch(() => setError('No se pudo cargar el resumen.'))
      .finally(() => setCargando(false))
  }, [])

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  const maxVentas = ventasAnuales.length ? Math.max(...ventasAnuales.map(v => v.montoTotal), 1) : 1
  const maxGastos = gastos?.porMes.length ? Math.max(...gastos.porMes.map(g => g.total), 1) : 1
  const totalVentasAño = ventasAnuales.reduce((a, v) => a + v.montoTotal, 0)

  return (
    <div className="p-4 sm:p-6 max-w-6xl">
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Dashboard</h1>
        <span className="text-sm text-gray-400">Año {añoActual}</span>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      {resumen && (
        <>
          {/* Métricas principales */}
          <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
            <MetricaCard titulo="Ventas hoy" valor={formatearPrecio(resumen.ventasHoy)}
              icono={<TrendingUp className="w-5 h-5" />} color="text-green-600" />
            <MetricaCard titulo="Ventas esta semana" valor={formatearPrecio(resumen.ventasSemana)}
              icono={<ShoppingCart className="w-5 h-5" />} color="text-blue-600" />
            <MetricaCard titulo="Ventas este mes" valor={formatearPrecio(resumen.ventasMes)}
              icono={<TrendingUp className="w-5 h-5" />} color="text-glam-600" />
            <MetricaCard titulo="Ticket promedio" valor={formatearPrecio(resumen.ticketPromedio)}
              icono={<Package className="w-5 h-5" />} color="text-purple-600" />
          </div>

          {/* Métricas secundarias */}
          <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
            <MetricaCard titulo={`Ventas ${añoActual}`} valor={formatearPrecio(totalVentasAño)}
              icono={<TrendingUp className="w-5 h-5" />} color="text-emerald-600" sub="total del año" />
            <MetricaCard titulo="Gasto anual" valor={formatearPrecio(gastos?.totalAnual ?? 0)}
              icono={<TrendingDown className="w-5 h-5" />} color="text-orange-500" sub="compras a proveedores" />
            <MetricaCard titulo="Ventas pendientes" valor={resumen.ventasPendientes.toString()}
              icono={<Clock className="w-5 h-5" />} color="text-yellow-600" sub="sin completar" />
            <MetricaCard titulo="Sin stock" valor={resumen.productosSinStock.toString()}
              icono={<Package className="w-5 h-5" />} color="text-red-500" sub="productos agotados" />
          </div>

          {/* Gráficos lado a lado */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 mb-6">
            {/* Ventas anuales */}
            <div className="card p-4">
              <div className="flex items-center justify-between mb-4">
                <p className="text-sm font-semibold text-gray-700">Ventas mensuales {añoActual}</p>
                <Link to="/admin/reportes" className="text-xs text-glam-500 hover:underline">Ver detalle →</Link>
              </div>
              <div className="flex items-end gap-1.5 h-36">
                {ventasAnuales.map((m) => {
                  const h = (m.montoTotal / maxVentas) * 100
                  return (
                    <div key={m.mes} className="flex-1 flex flex-col items-center gap-0.5 group">
                      <div title={`${m.nombreMes}: ${formatearPrecio(m.montoTotal)}`}
                        className={`w-full rounded-t ${m.montoTotal > 0 ? 'bg-glam-500 hover:bg-glam-600' : 'bg-gray-100'} transition-all`}
                        style={{ height: `${Math.max(h, m.montoTotal > 0 ? 3 : 0)}%` }} />
                      <span className="text-xs text-gray-400">{m.nombreMes.slice(0, 1)}</span>
                    </div>
                  )
                })}
              </div>
            </div>

            {/* Gastos anuales */}
            <div className="card p-4">
              <div className="flex items-center justify-between mb-4">
                <p className="text-sm font-semibold text-gray-700">Gastos en compras {añoActual}</p>
                <Link to="/admin/reportes" className="text-xs text-glam-500 hover:underline">Ver detalle →</Link>
              </div>
              <div className="flex items-end gap-1.5 h-36">
                {(gastos?.porMes ?? []).map((m) => {
                  const h = (m.total / maxGastos) * 100
                  return (
                    <div key={m.mes} className="flex-1 flex flex-col items-center gap-0.5">
                      <div title={`${m.nombreMes}: ${formatearPrecio(m.total)}`}
                        className={`w-full rounded-t ${m.total > 0 ? 'bg-orange-400 hover:bg-orange-500' : 'bg-gray-100'} transition-all`}
                        style={{ height: `${Math.max(h, m.total > 0 ? 3 : 0)}%` }} />
                      <span className="text-xs text-gray-400">{m.nombreMes.slice(0, 1)}</span>
                    </div>
                  )
                })}
              </div>
            </div>
          </div>

          {/* Alertas */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            {resumen.productosSinStock > 0 && (
              <Link to="/admin/stock">
                <Card className="border-red-200 bg-red-50 hover:border-red-300 transition-colors cursor-pointer">
                  <div className="flex items-center gap-3">
                    <Package className="w-6 h-6 text-red-500 shrink-0" />
                    <div>
                      <p className="font-semibold text-red-800">
                        {resumen.productosSinStock} producto{resumen.productosSinStock !== 1 ? 's' : ''} sin stock
                      </p>
                      <p className="text-xs text-red-500">Click para ver el detalle</p>
                    </div>
                  </div>
                </Card>
              </Link>
            )}
            {resumen.ventasPendientes > 0 && (
              <Link to="/admin/ventas">
                <Card className="border-blue-200 bg-blue-50 hover:border-blue-300 transition-colors cursor-pointer">
                  <div className="flex items-center gap-3">
                    <ShoppingCart className="w-6 h-6 text-blue-600 shrink-0" />
                    <div>
                      <p className="font-semibold text-blue-800">
                        {resumen.ventasPendientes} venta{resumen.ventasPendientes !== 1 ? 's' : ''} pendiente{resumen.ventasPendientes !== 1 ? 's' : ''}
                      </p>
                      <p className="text-xs text-blue-600">Click para gestionar</p>
                    </div>
                  </div>
                </Card>
              </Link>
            )}
            <Link to="/admin/reportes">
              <Card className="border-glam-100 bg-glam-50 hover:border-glam-200 transition-colors cursor-pointer">
                <div className="flex items-center gap-3">
                  <Users className="w-6 h-6 text-glam-500 shrink-0" />
                  <div>
                    <p className="font-semibold text-glam-800">Ver ranking de clientes</p>
                    <p className="text-xs text-glam-600">Estadísticas detalladas</p>
                  </div>
                </div>
              </Card>
            </Link>
          </div>
        </>
      )}
    </div>
  )
}

function MetricaCard({
  titulo, valor, icono, color, sub
}: {
  titulo: string; valor: string; icono: React.ReactNode; color: string; sub?: string
}) {
  return (
    <Card padding="md">
      <div className="flex items-start justify-between mb-2">
        <p className="text-xs text-gray-500">{titulo}</p>
        <span className={color}>{icono}</span>
      </div>
      <p className="text-xl font-bold text-gray-900">{valor}</p>
      {sub && <p className="text-xs text-gray-400 mt-0.5">{sub}</p>}
    </Card>
  )
}
