import { useState, useEffect } from 'react'
import { useParams, useNavigate, Link } from 'react-router-dom'
import {
  ArrowLeft, CheckCircle, XCircle, RefreshCw, Clock,
  Package, MapPin, Truck, ChevronDown,
} from 'lucide-react'
import {
  getVenta, cancelarVenta, reembolsarVenta, actualizarEstadoEnvio,
} from '../../api/ventas.api'
import { api } from '../../api/axiosConfig'
import type { Venta } from '../../types/venta.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Badge, badgeDeEstadoVenta } from '../../components/ui/Badge'
import { Input } from '../../components/ui/Input'
import { formatearPrecio, formatearFechaHora, formatearFecha } from '../../helpers/formato.helpers'

// =============================================
// DETALLE DE VENTA — ADMIN
// Muestra el detalle completo de una venta y
// permite cambiar su estado y gestionar el envío.
// =============================================

// Marcar venta como completada (estado 2)
const completarVenta = async (id: number): Promise<void> => {
  await api.patch(`/ventas/${id}/completar`)
}

// Estados del envío con sus labels y colores
const ESTADOS_ENVIO = [
  { id: 1, label: 'Preparando', color: 'bg-yellow-100 text-yellow-700 border-yellow-300' },
  { id: 2, label: 'Despachado', color: 'bg-blue-100 text-blue-700 border-blue-300' },
  { id: 3, label: 'Entregado', color: 'bg-green-100 text-green-700 border-green-300' },
  { id: 4, label: 'Cancelado', color: 'bg-red-100 text-red-700 border-red-300' },
]

export function DetalleVentaAdmin() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()

  const [venta, setVenta]           = useState<Venta | null>(null)
  const [cargando, setCargando]     = useState(true)
  const [error, setError]           = useState('')
  const [accionando, setAccionando] = useState(false)
  const [exito, setExito]           = useState('')

  const [modalCancelar, setModalCancelar]       = useState(false)
  const [motivoCancelacion, setMotivoCancelacion] = useState('')

  // Panel de envío
  const [panelEnvio, setPanelEnvio]         = useState(false)
  const [nuevoEstadoEnvio, setNuevoEstadoEnvio] = useState<number>(1)
  const [nroSeguimiento, setNroSeguimiento]   = useState('')
  const [fechaEstimada, setFechaEstimada]     = useState('')

  const cargar = async () => {
    if (!id) return
    try {
      const data = await getVenta(Number(id))
      setVenta(data)
      if (data.envio) {
        setNuevoEstadoEnvio(data.envio.estadoEnvioId)
        setNroSeguimiento(data.envio.nroSeguimiento ?? '')
        setFechaEstimada(
          data.envio.fechaEstimada
            ? data.envio.fechaEstimada.split('T')[0]
            : ''
        )
      }
    } catch {
      setError('No se pudo cargar la venta.')
    } finally {
      setCargando(false)
    }
  }

  useEffect(() => { cargar() }, [id])

  const mostrarExito = (msg: string) => {
    setExito(msg)
    setTimeout(() => setExito(''), 3000)
  }

  const handleCompletar = async () => {
    if (!venta) return
    setAccionando(true)
    try {
      await completarVenta(venta.id)
      mostrarExito('Venta marcada como completada.')
      await cargar()
    } catch {
      setError('No se pudo completar la venta.')
    } finally { setAccionando(false) }
  }

  const handleCancelar = async () => {
    if (!venta) return
    setAccionando(true)
    try {
      await cancelarVenta(venta.id, motivoCancelacion || undefined)
      setModalCancelar(false)
      setMotivoCancelacion('')
      mostrarExito('Venta cancelada.')
      await cargar()
    } catch {
      setError('No se pudo cancelar la venta.')
    } finally { setAccionando(false) }
  }

  const handleReembolsar = async () => {
    if (!venta) return
    setAccionando(true)
    try {
      await reembolsarVenta(venta.id)
      mostrarExito('Venta marcada como reembolsada.')
      await cargar()
    } catch {
      setError('No se pudo reembolsar la venta.')
    } finally { setAccionando(false) }
  }

  const handleActualizarEnvio = async () => {
    if (!venta) return
    setAccionando(true)
    try {
      await actualizarEstadoEnvio(venta.id, {
        estadoEnvioId: nuevoEstadoEnvio,
        nroSeguimiento: nroSeguimiento.trim() || undefined,
        fechaEstimada: fechaEstimada || undefined,
      })
      mostrarExito('Estado del envío actualizado.')
      setPanelEnvio(false)
      await cargar()
    } catch {
      setError('No se pudo actualizar el envío.')
    } finally { setAccionando(false) }
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>
  if (error && !venta) return (
    <div className="p-4 sm:p-6">
      <AlertaMensaje tipo="error">{error}</AlertaMensaje>
      <Link to="/admin/ventas" className="text-glam-500 hover:underline text-sm mt-4 inline-block">← Volver a ventas</Link>
    </div>
  )
  if (!venta) return null

  const estadoId = venta.estadoVentaId ?? 1
  const puedeCompletar  = estadoId === 1
  const puedeCancelar   = estadoId === 1
  const puedeReembolsar = estadoId === 2
  const envio = venta.envio

  const estadoEnvioInfo = envio ? ESTADOS_ENVIO.find(e => e.id === envio.estadoEnvioId) : null

  return (
    <div className="p-4 sm:p-6 max-w-3xl">
      {/* Encabezado */}
      <div className="flex items-center gap-3 mb-6">
        <button onClick={() => navigate('/admin/ventas')}
          className="p-2 rounded-lg hover:bg-gray-100 text-gray-500 transition-colors">
          <ArrowLeft className="w-5 h-5" />
        </button>
        <div className="flex-1">
          <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Venta #{venta.id}</h1>
          <p className="text-sm text-gray-400 mt-0.5">{formatearFechaHora(venta.fechaVenta)}</p>
        </div>
        <Badge variante={badgeDeEstadoVenta(estadoId)} className="text-sm px-3 py-1">
          {venta.estadoVenta}
        </Badge>
      </div>

      {exito && <AlertaMensaje tipo="exito" className="mb-4">{exito}</AlertaMensaje>}
      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mb-4">
        {/* Info del cliente */}
        <div className="card md:col-span-2">
          <p className="text-xs text-gray-400 uppercase font-medium mb-3">Información</p>
          <div className="grid grid-cols-2 gap-y-2 text-sm">
            <span className="text-gray-500">Cliente:</span>
            <span className="font-medium text-gray-800">
              {venta.nombreCliente ?? <span className="text-gray-400 italic">Venta local</span>}
            </span>
            <span className="text-gray-500">Tipo:</span>
            <span className="font-medium text-gray-800">
              {venta.esVentaLocal ? 'Venta en local' : 'Venta online'}
            </span>
            {venta.codigoCupon && (
              <>
                <span className="text-gray-500">Cupón:</span>
                <span className="font-medium text-gray-800">{venta.codigoCupon}</span>
              </>
            )}
            {venta.observaciones && (
              <>
                <span className="text-gray-500">Observaciones:</span>
                <span className="font-medium text-gray-800">{venta.observaciones}</span>
              </>
            )}
          </div>
        </div>

        {/* Resumen financiero */}
        <div className="card">
          <p className="text-xs text-gray-400 uppercase font-medium mb-3">Resumen</p>
          <div className="space-y-1.5 text-sm">
            <div className="flex justify-between">
              <span className="text-gray-500">Subtotal</span>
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
                <span>Cupón</span>
                <span>- {venta.descuentoCupon}%</span>
              </div>
            )}
            <div className="flex justify-between font-bold text-base border-t border-gray-100 pt-1.5 mt-1.5">
              <span>Total</span>
              <span className="text-glam-700">{formatearPrecio(venta.total)}</span>
            </div>
          </div>
        </div>
      </div>

      {/* Dirección y estado del envío (solo online con dirección) */}
      {envio && (
        <div className="card mb-4">
          <div className="flex items-center justify-between mb-3">
            <div className="flex items-center gap-2">
              <Truck className="w-4 h-4 text-gray-400" />
              <p className="text-xs text-gray-400 uppercase font-medium">Envío</p>
            </div>
            {estadoEnvioInfo && (
              <span className={`text-xs px-2 py-0.5 rounded-full border font-medium ${estadoEnvioInfo.color}`}>
                {estadoEnvioInfo.label}
              </span>
            )}
          </div>

          {/* Dirección */}
          <div className="flex items-start gap-2 mb-3 text-sm">
            <MapPin className="w-4 h-4 text-gray-400 mt-0.5 shrink-0" />
            <div>
              <p className="text-gray-700">
                {envio.calle}{envio.piso ? `, ${envio.piso}` : ''}
              </p>
              <p className="text-gray-500">
                {envio.ciudad}, {envio.provincia} ({envio.codigoPostal})
              </p>
            </div>
          </div>

          {/* Info de seguimiento si existe */}
          {(envio.nroSeguimiento || envio.fechaEstimada || envio.fechaEntrega) && (
            <div className="flex flex-col gap-1 text-xs text-gray-500 border-t border-gray-50 pt-2 mb-3">
              {envio.nroSeguimiento && (
                <p>Nº seguimiento: <span className="font-medium text-gray-700">{envio.nroSeguimiento}</span></p>
              )}
              {envio.fechaEstimada && (
                <p>Entrega estimada: <span className="font-medium text-gray-700">{formatearFecha(envio.fechaEstimada)}</span></p>
              )}
              {envio.fechaEntrega && (
                <p className="text-green-600">Entregado el {formatearFecha(envio.fechaEntrega)}</p>
              )}
            </div>
          )}

          {/* Botón para abrir panel de gestión */}
          <button
            onClick={() => setPanelEnvio(!panelEnvio)}
            className="flex items-center gap-1.5 text-sm text-glam-600 hover:text-glam-700 font-medium transition-colors"
          >
            <ChevronDown className={`w-4 h-4 transition-transform ${panelEnvio ? 'rotate-180' : ''}`} />
            Gestionar envío
          </button>

          {/* Panel expandible de gestión */}
          {panelEnvio && (
            <div className="mt-3 pt-3 border-t border-gray-100 flex flex-col gap-3">
              {/* Selector de estado */}
              <div>
                <p className="text-xs font-medium text-gray-500 mb-2">Estado del envío</p>
                <div className="grid grid-cols-2 gap-2">
                  {ESTADOS_ENVIO.map((est) => (
                    <label
                      key={est.id}
                      className={`flex items-center gap-2 px-3 py-2 rounded-lg border cursor-pointer text-sm transition-all
                        ${nuevoEstadoEnvio === est.id
                          ? `${est.color} border-current`
                          : 'bg-white border-gray-200 text-gray-600 hover:border-gray-300'
                        }`}
                    >
                      <input
                        type="radio"
                        name="estadoEnvio"
                        value={est.id}
                        checked={nuevoEstadoEnvio === est.id}
                        onChange={() => setNuevoEstadoEnvio(est.id)}
                        className="sr-only"
                      />
                      {est.label}
                    </label>
                  ))}
                </div>
              </div>

              {/* Nro seguimiento */}
              <div>
                <p className="text-xs font-medium text-gray-500 mb-1.5">Nº de seguimiento (opcional)</p>
                <Input
                  name="nroSeguimiento"
                  value={nroSeguimiento}
                  onChange={(e) => setNroSeguimiento(e.target.value)}
                  placeholder="Ej: 123456789"
                />
              </div>

              {/* Fecha estimada */}
              <div>
                <p className="text-xs font-medium text-gray-500 mb-1.5">Fecha estimada de entrega (opcional)</p>
                <input
                  type="date"
                  value={fechaEstimada}
                  onChange={(e) => setFechaEstimada(e.target.value)}
                  className="input w-full"
                />
              </div>

              <button
                onClick={handleActualizarEnvio}
                disabled={accionando}
                className="flex items-center justify-center gap-2 w-full py-2 bg-glam-500 hover:bg-glam-600 text-white text-sm font-medium rounded-lg transition-colors disabled:opacity-50"
              >
                <Truck className="w-4 h-4" />
                {accionando ? 'Guardando...' : 'Actualizar envío'}
              </button>
            </div>
          )}
        </div>
      )}

      {/* Items */}
      <div className="card mb-4">
        <p className="text-xs text-gray-400 uppercase font-medium mb-3">
          <span className="flex items-center gap-2"><Package className="w-4 h-4" /> Productos</span>
        </p>
        <div className="divide-y divide-gray-50">
          {venta.detalles.map((item, i) => (
            <div key={i} className="flex items-center justify-between py-2.5">
              <div className="flex items-center gap-3">
                <div className="w-8 h-8 bg-gray-100 rounded-lg flex items-center justify-center shrink-0">
                  <Package className="w-4 h-4 text-gray-400" />
                </div>
                <div>
                  <p className="text-sm font-medium text-gray-800">{item.nombreProducto ?? `Producto #${item.productoId}`}</p>
                  <p className="text-xs text-gray-400">
                    {item.cantidad} × {formatearPrecio(item.precioVenta)}
                    {(item.descuento ?? 0) > 0 && <span className="text-green-600 ml-1">(-{item.descuento}%)</span>}
                  </p>
                </div>
              </div>
              <span className="text-sm font-semibold text-gray-700">{formatearPrecio(item.subtotal)}</span>
            </div>
          ))}
        </div>
      </div>

      {/* Pagos */}
      {venta.pagos.length > 0 && (
        <div className="card mb-4">
          <p className="text-xs text-gray-400 uppercase font-medium mb-3">Pagos</p>
          <div className="divide-y divide-gray-50">
            {venta.pagos.map((pago) => (
              <div key={pago.id} className="flex items-center justify-between py-2.5 text-sm">
                <div>
                  <p className="font-medium text-gray-800">{pago.metodoPago}</p>
                  <p className="text-xs text-gray-400">{pago.estadoPago} · {formatearFechaHora(pago.fechaPago)}</p>
                </div>
                <span className="font-semibold text-gray-700">{formatearPrecio(pago.monto)}</span>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Acciones de estado de la VENTA */}
      <div className="card">
        <p className="text-xs text-gray-400 uppercase font-medium mb-3">Cambiar estado de la venta</p>
        <div className="flex flex-wrap gap-2">
          {puedeCompletar && (
            <button
              onClick={handleCompletar}
              disabled={accionando}
              className="flex items-center gap-2 px-4 py-2 bg-green-600 hover:bg-green-700 text-white text-sm font-medium rounded-lg transition-colors disabled:opacity-50"
            >
              <CheckCircle className="w-4 h-4" />
              Marcar como completada
            </button>
          )}
          {puedeCancelar && (
            <button
              onClick={() => setModalCancelar(true)}
              disabled={accionando}
              className="flex items-center gap-2 px-4 py-2 bg-red-600 hover:bg-red-700 text-white text-sm font-medium rounded-lg transition-colors disabled:opacity-50"
            >
              <XCircle className="w-4 h-4" />
              Cancelar venta
            </button>
          )}
          {puedeReembolsar && (
            <button
              onClick={handleReembolsar}
              disabled={accionando}
              className="flex items-center gap-2 px-4 py-2 bg-orange-500 hover:bg-orange-600 text-white text-sm font-medium rounded-lg transition-colors disabled:opacity-50"
            >
              <RefreshCw className="w-4 h-4" />
              Marcar como reembolsada
            </button>
          )}
          {!puedeCompletar && !puedeCancelar && !puedeReembolsar && (
            <p className="text-sm text-gray-400 flex items-center gap-2">
              <Clock className="w-4 h-4" />
              Esta venta no puede cambiar de estado ({venta.estadoVenta}).
            </p>
          )}
        </div>
      </div>

      {/* Modal cancelar */}
      {modalCancelar && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-3 sm:p-4 bg-black/40">
          <div className="bg-white rounded-xl shadow-xl p-5 sm:p-6 max-w-sm w-full max-h-[90vh] overflow-y-auto">
            <h3 className="text-lg font-bold text-gray-900 mb-1">Cancelar venta #{venta.id}</h3>
            <p className="text-sm text-gray-500 mb-4">Podés agregar un motivo de cancelación (opcional).</p>
            <textarea
              value={motivoCancelacion}
              onChange={(e) => setMotivoCancelacion(e.target.value)}
              placeholder="Motivo de cancelación..."
              rows={3}
              className="input w-full text-sm mb-4"
            />
            <div className="flex gap-3">
              <button
                onClick={handleCancelar}
                disabled={accionando}
                className="flex-1 bg-red-600 hover:bg-red-700 text-white text-sm font-medium py-2 px-4 rounded-lg transition-colors disabled:opacity-50"
              >
                {accionando ? 'Cancelando...' : 'Confirmar cancelación'}
              </button>
              <button onClick={() => setModalCancelar(false)} className="flex-1 btn-secondary">
                Volver
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
