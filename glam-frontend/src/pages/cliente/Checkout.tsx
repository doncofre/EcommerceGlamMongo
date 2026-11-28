import { useState, useEffect } from 'react'
import { useNavigate, Link } from 'react-router-dom'
import { CheckCircle, ShoppingBag, Package, MapPin, AlertTriangle } from 'lucide-react'
import { useCarrito } from '../../hooks/useCarrito'
import { useAuth } from '../../hooks/useAuth'
import { useDescuento } from '../../hooks/useDescuento'
import { crearVenta, getMetodosPago, crearPreferenciaMercadoPago } from '../../api/ventas.api'
import { getMisDirecciones } from '../../api/auth.api'
import { api } from '../../api/axiosConfig'
import type { MetodoPago } from '../../types/venta.types'
import type { DireccionEnvio } from '../../types/auth.types'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Spinner } from '../../components/ui/Spinner'
import { formatearPrecio } from '../../helpers/formato.helpers'
import { formatearPorcentaje as fmtPct } from '../../helpers/descuento.helpers'

// =============================================
// CHECKOUT PAGE
// Requiere sesión. Toda la lógica de descuentos
// está centralizada en el hook useDescuento.
// =============================================

interface VentaConfirmada {
  id: number
  total: number
}

interface CuentaBancaria {
  banco: string
  titular: string
  cbu: string
  alias: string
  cuit: string
}

export function Checkout() {
  const { items, subtotal, vaciarCarrito } = useCarrito()
  const { usuario } = useAuth()
  const navigate = useNavigate()

  const [metodosPago, setMetodosPago] = useState<MetodoPago[]>([])
  const [direcciones, setDirecciones] = useState<DireccionEnvio[]>([])
  const [cuentaBancaria, setCuentaBancaria] = useState<CuentaBancaria | null>(null)
  const [cargando, setCargando] = useState(true)
  const [procesando, setProcesando] = useState(false)
  const [error, setError] = useState('')
  const [direccionId, setDireccionId] = useState<number | undefined>()
  const [ventaConfirmada, setVentaConfirmada] = useState<VentaConfirmada | null>(null)

  const {
    metodoPagoId, setMetodoPagoId,
    codigoCupon, setCodigoCupon,
    descuentoCalculado,
    totalFinal, descuentoAplicado,
  } = useDescuento({ montoBase: subtotal, tipoUsuarioId: usuario?.tipoUsuarioId })

  useEffect(() => {
    if (items.length === 0 && !ventaConfirmada) {
      navigate('/catalogo')
      return
    }
    Promise.all([
      getMetodosPago(),
      getMisDirecciones(),
      api.get<CuentaBancaria>('/configuracion/cuenta-bancaria'),
    ])
      .then(([pagos, dirs, cuentaRes]) => {
        setMetodosPago(pagos)
        setDirecciones(dirs)
        setCuentaBancaria(cuentaRes.data)
        // Seleccionar automáticamente el primer método de pago habilitado online.
        // El hook useDescuento arranca con id=1 (Efectivo) que no está en la lista
        // online, por lo que sin esto ningún radio quedaría marcado al abrir el checkout.
        if (pagos.length > 0) setMetodoPagoId(pagos[0].id)
        const principal = dirs.find((d) => d.esPrincipal)
        if (principal) setDireccionId(principal.id)
      })
      .catch(() => setError('Error al cargar datos del checkout.'))
      .finally(() => setCargando(false))
  }, []) // eslint-disable-line react-hooks/exhaustive-deps

  // Un método de pago es válido si está en la lista que devolvió la API
  const metodoPagoValido = metodosPago.some((m) => m.id === metodoPagoId)

  const handleConfirmar = async () => {
    // Validar dirección
    if (!direccionId) {
      setError('Necesitás agregar una dirección de envío antes de confirmar la compra.')
      return
    }
    // Validar método de pago
    if (!metodoPagoValido) {
      setError('Seleccioná un método de pago para continuar.')
      return
    }

    setProcesando(true)
    setError('')
    try {
      const venta = await crearVenta({
        items: items.map((i) => ({ productoId: i.productoId, cantidad: i.cantidad })),
        metodoPagoId,
        direccionEnvioId: direccionId,
        codigoCupon: codigoCupon.trim().toUpperCase() || undefined,
        esVentaLocal: false,
      })

      if (metodoPagoId === 4) {
        const { urlPago } = await crearPreferenciaMercadoPago(venta.id)
        vaciarCarrito()
        window.location.href = urlPago
        return
      }

      vaciarCarrito()
      setVentaConfirmada({ id: venta.id, total: totalFinal })
    } catch {
      setError('No se pudo procesar la compra. Verificá los datos e intentá de nuevo.')
    } finally {
      setProcesando(false)
    }
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  // ── Pantalla de éxito ──────────────────────────────────────
  if (ventaConfirmada) {
    return (
      <div className="max-w-lg mx-auto px-4 py-16 text-center">
        {/* Ícono animado */}
        <div className="flex justify-center mb-6">
          <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center">
            <CheckCircle className="w-10 h-10 text-green-500" strokeWidth={1.5} />
          </div>
        </div>

        <h1 className="text-2xl font-bold text-gray-900 mb-2">¡Compra confirmada!</h1>
        <p className="text-gray-500 mb-1">Tu pedido fue registrado exitosamente.</p>
        <p className="text-sm text-gray-400 mb-6">
          Número de pedido: <span className="font-semibold text-gray-600">#{ventaConfirmada.id}</span>
        </p>

        {/* Total pagado */}
        <div className="bg-glam-50 border border-glam-100 rounded-2xl px-6 py-5 mb-8">
          <p className="text-sm text-glam-600 mb-1">Total cobrado</p>
          <p className="text-3xl font-bold text-glam-700">{formatearPrecio(ventaConfirmada.total)}</p>
          {descuentoAplicado > 0 && (
            <p className="text-xs text-green-600 mt-1">Ahorraste {formatearPrecio(descuentoAplicado)}</p>
          )}
        </div>

        {/* Acciones */}
        <div className="flex flex-col sm:flex-row gap-3 justify-center">
          <Link to={`/mis-pedidos/${ventaConfirmada.id}`}>
            <Button className="w-full sm:w-auto flex items-center gap-2">
              <Package className="w-4 h-4" />
              Ver mi pedido
            </Button>
          </Link>
          <Link to="/catalogo">
            <Button variante="secondary" className="w-full sm:w-auto flex items-center gap-2">
              <ShoppingBag className="w-4 h-4" />
              Seguir comprando
            </Button>
          </Link>
        </div>
      </div>
    )
  }

  // ── Formulario de checkout ─────────────────────────────────
  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <h1 className="text-2xl font-bold text-gray-900 mb-6">Finalizar compra</h1>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 flex flex-col gap-6">

          {/* Dirección de envío */}
          {direcciones.length === 0 ? (
            <div className="card p-5 border-2 border-amber-200 bg-amber-50">
              <div className="flex items-start gap-3">
                <AlertTriangle className="w-5 h-5 text-amber-500 shrink-0 mt-0.5" />
                <div>
                  <h2 className="font-semibold text-amber-800 mb-1">Dirección de envío requerida</h2>
                  <p className="text-sm text-amber-700 mb-3">
                    Para finalizar tu compra necesitás tener al menos una dirección de envío cargada.
                  </p>
                  <Link
                    to="/mis-direcciones"
                    className="inline-flex items-center gap-2 text-sm font-medium text-amber-700 underline hover:text-amber-900"
                  >
                    <MapPin className="w-4 h-4" />
                    Ir a Mis direcciones →
                  </Link>
                </div>
              </div>
            </div>
          ) : (
            <div className="card p-5">
              <h2 className="font-semibold text-gray-800 mb-4">Dirección de envío</h2>
              <div className="flex flex-col gap-2 mb-4">
                {direcciones.map((dir) => (
                  <label key={dir.id} className="flex items-start gap-3 cursor-pointer">
                    <input type="radio" name="direccion" value={dir.id}
                      checked={direccionId === dir.id}
                      onChange={() => setDireccionId(dir.id)}
                      className="mt-0.5"
                    />
                    <span className="text-sm text-gray-700">
                      {dir.calle}, {dir.ciudad}, {dir.provincia} ({dir.codigoPostal})
                      {dir.esPrincipal && <span className="text-glam-500 ml-1 text-xs">• Principal</span>}
                    </span>
                  </label>
                ))}
              </div>
              {/* Disclaimer de envío */}
              <div className="flex items-start gap-2 px-3 py-2.5 bg-blue-50 border border-blue-100 rounded-lg text-xs text-blue-700">
                <span className="text-base leading-none shrink-0">🛵</span>
                <p>
                  <strong>Envío a través de Uber Envíos.</strong> El costo del envío se cobra por separado y varía según la distancia. Te lo coordinamos una vez confirmada la compra.
                </p>
              </div>
            </div>
          )}

          {/* Método de pago */}
          <div className="card p-5">
            <h2 className="font-semibold text-gray-800 mb-4">Método de pago</h2>
            <div className="flex flex-col gap-2">
              {metodosPago.map((mp) => (
                <label key={mp.id} className="flex items-center gap-3 cursor-pointer">
                  <input type="radio" name="metodoPago" value={mp.id}
                    checked={metodoPagoId === mp.id}
                    onChange={() => setMetodoPagoId(mp.id)}
                  />
                  <span className="text-sm text-gray-700">{mp.descripcion}</span>
                </label>
              ))}
            </div>
            {descuentoCalculado && descuentoCalculado.porcentajeDescuentoPrincipal > 0 &&
              descuentoCalculado.origenDescuento === 'MetodoPago' && (
              <div className="mt-3 px-3 py-2 bg-green-50 rounded-lg border border-green-100 text-xs text-green-700">
                ✓ {fmtPct(descuentoCalculado.porcentajeDescuentoPrincipal)} de descuento por pagar con este método
              </div>
            )}

            {/* Datos bancarios — se muestran solo cuando se elige Transferencia (id=5) */}
            {metodoPagoId === 5 && cuentaBancaria && (
              cuentaBancaria.cbu || cuentaBancaria.alias ? (
                <div className="mt-4 p-4 bg-indigo-50 border border-indigo-100 rounded-xl">
                  <p className="text-xs font-semibold text-indigo-700 mb-3 flex items-center gap-1.5">
                    🏦 Datos para la transferencia
                  </p>
                  <div className="flex flex-col gap-1.5">
                    {cuentaBancaria.banco && (
                      <DatoBancario label="Banco" valor={cuentaBancaria.banco} />
                    )}
                    {cuentaBancaria.titular && (
                      <DatoBancario label="Titular" valor={cuentaBancaria.titular} />
                    )}
                    {cuentaBancaria.cbu && (
                      <DatoBancario label="CBU / CVU" valor={cuentaBancaria.cbu} copiable />
                    )}
                    {cuentaBancaria.alias && (
                      <DatoBancario label="Alias" valor={cuentaBancaria.alias} copiable />
                    )}
                    {cuentaBancaria.cuit && (
                      <DatoBancario label="CUIT / CUIL" valor={cuentaBancaria.cuit} />
                    )}
                  </div>
                  <p className="text-xs text-indigo-500 mt-3">
                    Una vez que realices la transferencia te confirmaremos el pedido.
                  </p>
                </div>
              ) : (
                <div className="mt-4 px-3 py-2.5 bg-amber-50 border border-amber-100 rounded-lg text-xs text-amber-700">
                  ⚠️ Los datos bancarios aún no están configurados. Contactanos para coordinar el pago.
                </div>
              )
            )}
          </div>

          {/* Cupón de descuento */}
          <div className="card p-5">
            <h2 className="font-semibold text-gray-800 mb-4">Cupón de descuento</h2>
            <div className="flex gap-2">
              <Input name="cupon" value={codigoCupon}
                onChange={(e) => setCodigoCupon(e.target.value.toUpperCase())}
                placeholder="Ingresá tu código"
                className="flex-1"
              />
            </div>
            {descuentoCalculado && descuentoCalculado.porcentajeCupon > 0 && (
              <p className="text-sm text-green-600 mt-2">
                ✓ Cupón {descuentoCalculado.codigoCupon} aplicado: {fmtPct(descuentoCalculado.porcentajeCupon)} extra
              </p>
            )}
            <p className="text-xs text-gray-400 mt-1">Se suma al descuento automático</p>
          </div>
        </div>

        {/* Resumen */}
        <div className="card p-5 h-fit">
          <h2 className="font-semibold text-gray-800 mb-4">Resumen</h2>

          <div className="flex flex-col gap-1 mb-4">
            {items.map((item) => (
              <div key={item.productoId} className="flex justify-between text-xs text-gray-500">
                <span className="truncate max-w-[140px]">{item.nombre}{item.variante ? ` (${item.variante})` : ''} x{item.cantidad}</span>
                <span>{formatearPrecio(item.precioUnitario * item.cantidad)}</span>
              </div>
            ))}
          </div>

          <div className="border-t border-gray-100 pt-3 flex flex-col gap-1">
            <div className="flex justify-between text-sm text-gray-600">
              <span>Subtotal</span>
              <span>{formatearPrecio(subtotal)}</span>
            </div>
            {descuentoCalculado && descuentoCalculado.porcentajeDescuentoPrincipal > 0 && (
              <div className="flex justify-between text-sm text-green-600">
                <span>
                  {descuentoCalculado.origenDescuento === 'MetodoPago'
                    ? `Desc. método de pago (${fmtPct(descuentoCalculado.porcentajeDescuentoPrincipal)})`
                    : descuentoCalculado.origenDescuento === 'TipoCliente'
                    ? `Desc. cliente (${fmtPct(descuentoCalculado.porcentajeDescuentoPrincipal)})`
                    : `Descuento (${fmtPct(descuentoCalculado.porcentajeDescuentoPrincipal)})`}
                </span>
                <span>− {formatearPrecio(subtotal * descuentoCalculado.porcentajeDescuentoPrincipal / 100)}</span>
              </div>
            )}
            {descuentoCalculado && descuentoCalculado.porcentajeCupon > 0 && (
              <div className="flex justify-between text-sm text-blue-600">
                <span>Cupón {descuentoCalculado.codigoCupon} ({fmtPct(descuentoCalculado.porcentajeCupon)})</span>
                <span>− {formatearPrecio(subtotal * descuentoCalculado.porcentajeCupon / 100)}</span>
              </div>
            )}
            {descuentoAplicado > 0 && (
              <div className="flex justify-between text-xs text-gray-400 mt-1">
                <span>Ahorrás</span>
                <span>{formatearPrecio(descuentoAplicado)}</span>
              </div>
            )}
          </div>

          <div className="border-t border-gray-100 mt-3 pt-3">
            <div className="flex justify-between font-bold text-gray-900 text-lg">
              <span>Total</span>
              <span>{formatearPrecio(totalFinal)}</span>
            </div>
          </div>

          <Button
            className="w-full mt-5"
            onClick={handleConfirmar}
            cargando={procesando}
            disabled={!direccionId || !metodoPagoValido}
            title={
              !direccionId
                ? 'Agregá una dirección de envío para continuar'
                : !metodoPagoValido
                ? 'Seleccioná un método de pago para continuar'
                : undefined
            }
          >
            {metodoPagoId === 4 ? 'Ir a MercadoPago' : 'Confirmar compra'}
          </Button>
          {(!direccionId || !metodoPagoValido) && (
            <p className="text-xs text-amber-600 text-center mt-2 flex items-center justify-center gap-1">
              <AlertTriangle className="w-3 h-3" />
              {!direccionId
                ? 'Agregá una dirección de envío para continuar'
                : 'Seleccioná un método de pago para continuar'}
            </p>
          )}
        </div>
      </div>
    </div>
  )
}

// --- Componente auxiliar para cada dato bancario ---
function DatoBancario({ label, valor, copiable }: { label: string; valor: string; copiable?: boolean }) {
  const [copiado, setCopiado] = useState(false)

  const copiar = () => {
    navigator.clipboard.writeText(valor)
    setCopiado(true)
    setTimeout(() => setCopiado(false), 2000)
  }

  return (
    <div className="flex items-center justify-between gap-2">
      <div>
        <span className="text-xs text-indigo-500">{label}: </span>
        <span className="text-xs font-semibold text-indigo-800">{valor}</span>
      </div>
      {copiable && (
        <button
          onClick={copiar}
          className="text-[10px] px-2 py-0.5 rounded border border-indigo-200 text-indigo-600 hover:bg-indigo-100 transition-colors shrink-0"
        >
          {copiado ? '✓ Copiado' : 'Copiar'}
        </button>
      )}
    </div>
  )
}
