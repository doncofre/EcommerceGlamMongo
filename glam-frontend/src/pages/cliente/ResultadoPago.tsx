import { useEffect, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { CheckCircle, Clock, XCircle, Package } from 'lucide-react'
import {
  confirmarPagoMercadoPago,
  crearPreferenciaMercadoPago,
  type EstadoPagoMercadoPago,
} from '../../api/ventas.api'
import { Button } from '../../components/ui/Button'
import { Spinner } from '../../components/ui/Spinner'

// =============================================
// RESULTADO DEL PAGO CON MERCADO PAGO
// Mercado Pago redirige a /pago/exito, /pago/error o /pago/pendiente
// con ?ventaId=...&payment_id=...&status=...
// La página le pide al backend que verifique el pago en Mercado Pago
// (no confía en los parámetros de la URL) y muestra el resultado.
// =============================================

const ESTADO_POR_RUTA: Record<string, EstadoPagoMercadoPago> = {
  exito: 'approved',
  pendiente: 'pending',
  error: 'rejected',
}

const CONTENIDO: Record<EstadoPagoMercadoPago, { titulo: string; texto: string; icono: JSX.Element; color: string }> = {
  approved: {
    titulo: '¡Pago aprobado!',
    texto: 'Recibimos tu pago. Ya estamos preparando tu pedido.',
    icono: <CheckCircle className="w-10 h-10 text-green-500" strokeWidth={1.5} />,
    color: 'bg-green-100',
  },
  pending: {
    titulo: 'Pago pendiente',
    texto: 'Mercado Pago todavía está procesando el pago. Te avisamos cuando se acredite.',
    icono: <Clock className="w-10 h-10 text-amber-500" strokeWidth={1.5} />,
    color: 'bg-amber-100',
  },
  rejected: {
    titulo: 'El pago no se completó',
    texto: 'El pago fue rechazado o se canceló. Tu pedido sigue pendiente: podés intentarlo de nuevo.',
    icono: <XCircle className="w-10 h-10 text-red-500" strokeWidth={1.5} />,
    color: 'bg-red-100',
  },
}

export function ResultadoPago() {
  const { resultado = 'error' } = useParams()
  const [params] = useSearchParams()
  const paymentId = params.get('payment_id') ?? params.get('collection_id')
  const ventaIdUrl = Number(params.get('ventaId')) || null

  const [estado, setEstado] = useState<EstadoPagoMercadoPago>(ESTADO_POR_RUTA[resultado] ?? 'rejected')
  const [ventaId, setVentaId] = useState<number | null>(ventaIdUrl)
  const [verificando, setVerificando] = useState(Boolean(paymentId && paymentId !== 'null'))
  const [reintentando, setReintentando] = useState(false)
  const [error, setError] = useState('')

  // Verificar el pago real en Mercado Pago a través del backend
  useEffect(() => {
    if (!paymentId || paymentId === 'null') return
    confirmarPagoMercadoPago(paymentId)
      .then((r) => { setEstado(r.estado); setVentaId(r.ventaId) })
      .catch(() => { /* si falla, se muestra el estado que indica la URL */ })
      .finally(() => setVerificando(false))
  }, [paymentId])

  const reintentar = async () => {
    if (!ventaId) return
    setReintentando(true)
    setError('')
    try {
      const { urlPago } = await crearPreferenciaMercadoPago(ventaId)
      window.location.href = urlPago
    } catch {
      setError('No se pudo iniciar el pago. Intentá de nuevo en unos minutos.')
      setReintentando(false)
    }
  }

  if (verificando) {
    return (
      <div className="flex flex-col items-center justify-center py-24 gap-3 text-gray-500">
        <Spinner tamaño="lg" />
        <p className="text-sm">Verificando el pago con Mercado Pago...</p>
      </div>
    )
  }

  const c = CONTENIDO[estado]

  return (
    <div className="max-w-lg mx-auto px-4 py-16 text-center">
      <div className="flex justify-center mb-6">
        <div className={`w-20 h-20 rounded-full flex items-center justify-center ${c.color}`}>{c.icono}</div>
      </div>

      <h1 className="text-2xl font-bold text-gray-900 mb-2">{c.titulo}</h1>
      <p className="text-gray-500 mb-1">{c.texto}</p>
      {ventaId && (
        <p className="text-sm text-gray-400 mb-8">
          Número de pedido: <span className="font-semibold text-gray-600">#{ventaId}</span>
        </p>
      )}
      {error && <p className="text-sm text-red-600 mb-4">{error}</p>}

      <div className="flex flex-col sm:flex-row gap-3 justify-center">
        {estado === 'rejected' && ventaId && (
          <Button onClick={reintentar} cargando={reintentando}>Reintentar pago</Button>
        )}
        {ventaId ? (
          <Link to={`/mis-pedidos/${ventaId}`}>
            <Button variante={estado === 'rejected' ? 'secondary' : 'primary'} className="w-full sm:w-auto flex items-center gap-2">
              <Package className="w-4 h-4" />
              Ver mi pedido
            </Button>
          </Link>
        ) : (
          <Link to="/mis-pedidos"><Button variante="secondary">Mis pedidos</Button></Link>
        )}
        <Link to="/catalogo"><Button variante="ghost">Seguir comprando</Button></Link>
      </div>
    </div>
  )
}
