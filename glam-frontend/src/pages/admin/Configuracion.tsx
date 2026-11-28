import { useState, useEffect } from 'react'
import { CreditCard, Wifi, WifiOff, Landmark, Save } from 'lucide-react'
import { api } from '../../api/axiosConfig'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'

// =============================================
// CONFIGURACIÓN ADMIN
// Dos secciones:
//   1. Métodos de pago online (toggle)
//   2. Cuenta bancaria para transferencias
// =============================================

interface MetodoPagoAdmin {
  id: number
  descripcion: string
  habilitadoOnline: boolean
}

interface CuentaBancaria {
  banco: string
  titular: string
  cbu: string
  alias: string
  cuit: string
}

const iconoMetodo = (id: number): string => {
  if (id === 4) return '🟡'
  if (id === 1) return '💵'
  if (id === 5) return '🏦'
  return '💳'
}

export function AdminConfiguracion() {
  // --- estado: métodos de pago ---
  const [metodos, setMetodos]   = useState<MetodoPagoAdmin[]>([])
  const [cargandoMP, setCargandoMP] = useState(true)
  const [toggling, setToggling] = useState<number | null>(null)

  // --- estado: cuenta bancaria ---
  const [cuenta, setCuenta]         = useState<CuentaBancaria>({ banco: '', titular: '', cbu: '', alias: '', cuit: '' })
  const [cargandoCB, setCargandoCB] = useState(true)
  const [guardando, setGuardando]   = useState(false)

  // --- mensajes globales ---
  const [error, setError] = useState('')
  const [exito, setExito] = useState('')

  // Carga inicial de ambas secciones
  useEffect(() => {
    api.get<MetodoPagoAdmin[]>('/pagos/metodos/admin')
      .then(r => setMetodos(r.data))
      .catch(() => setError('No se pudieron cargar los métodos de pago.'))
      .finally(() => setCargandoMP(false))

    api.get<CuentaBancaria>('/configuracion/cuenta-bancaria')
      .then(r => setCuenta(r.data))
      .catch(() => setError('No se pudieron cargar los datos bancarios.'))
      .finally(() => setCargandoCB(false))
  }, [])

  // Toggle método de pago
  const handleToggle = async (id: number) => {
    setToggling(id)
    setError('')
    try {
      const { data } = await api.patch<MetodoPagoAdmin>(`/pagos/metodos/${id}/toggle`)
      setMetodos(prev => prev.map(m => m.id === id ? { ...m, habilitadoOnline: data.habilitadoOnline } : m))
      const metodo = metodos.find(m => m.id === id)
      mostrarExito(`"${metodo?.descripcion}" ${data.habilitadoOnline ? 'habilitado' : 'deshabilitado'} para compras online.`)
    } catch {
      setError('No se pudo cambiar el estado del método de pago.')
    } finally {
      setToggling(null)
    }
  }

  // Guardar cuenta bancaria
  const handleGuardarCuenta = async () => {
    setGuardando(true)
    setError('')
    try {
      await api.put('/configuracion/cuenta-bancaria', cuenta)
      mostrarExito('Datos bancarios guardados correctamente.')
    } catch {
      setError('No se pudieron guardar los datos bancarios.')
    } finally {
      setGuardando(false)
    }
  }

  const mostrarExito = (msg: string) => {
    setExito(msg)
    setTimeout(() => setExito(''), 3500)
  }

  return (
    <div className="p-4 sm:p-6 max-w-2xl flex flex-col gap-6">
      <div>
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900 mb-1">Configuración</h1>
        <p className="text-sm text-gray-400">Ajustes generales del sistema GLAM.</p>
      </div>

      {exito && <AlertaMensaje tipo="exito">{exito}</AlertaMensaje>}
      {error  && <AlertaMensaje tipo="error">{error}</AlertaMensaje>}

      {/* ── Sección 1: Métodos de pago online ─────────────────── */}
      <section className="card p-6">
        <div className="flex items-center gap-3 mb-1">
          <CreditCard className="w-5 h-5 text-glam-500" />
          <h2 className="text-base font-semibold text-gray-800">Métodos de pago — Compras online</h2>
        </div>
        <p className="text-sm text-gray-500 mb-5">
          Los métodos deshabilitados no aparecen en el checkout del sitio web ni en la app.
          Las ventas presenciales en el local no se ven afectadas.
        </p>

        {cargandoMP ? (
          <div className="flex justify-center py-8"><Spinner tamaño="md" /></div>
        ) : (
          <div className="flex flex-col divide-y divide-gray-50">
            {metodos.map((m) => (
              <div key={m.id} className="flex items-center justify-between py-3.5">
                <div className="flex items-center gap-3">
                  <span className="text-xl w-7 text-center">{iconoMetodo(m.id)}</span>
                  <div>
                    <p className="text-sm font-medium text-gray-800">{m.descripcion}</p>
                    <p className={`text-xs flex items-center gap-1 mt-0.5 ${m.habilitadoOnline ? 'text-green-600' : 'text-gray-400'}`}>
                      {m.habilitadoOnline
                        ? <><Wifi className="w-3 h-3" /> Habilitado online</>
                        : <><WifiOff className="w-3 h-3" /> Deshabilitado online</>
                      }
                    </p>
                  </div>
                </div>
                <button
                  role="switch"
                  aria-checked={m.habilitadoOnline}
                  aria-label={`${m.habilitadoOnline ? 'Deshabilitar' : 'Habilitar'} ${m.descripcion}`}
                  onClick={() => handleToggle(m.id)}
                  disabled={toggling === m.id}
                  className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent
                    transition-colors duration-200 ease-in-out focus:outline-none focus:ring-2 focus:ring-glam-400 focus:ring-offset-2
                    disabled:opacity-50 disabled:cursor-not-allowed
                    ${m.habilitadoOnline ? 'bg-glam-500' : 'bg-gray-200'}`}
                >
                  <span className={`pointer-events-none inline-block h-5 w-5 rounded-full bg-white shadow-lg
                    transform transition duration-200 ease-in-out
                    ${m.habilitadoOnline ? 'translate-x-5' : 'translate-x-0'}`}
                  />
                </button>
              </div>
            ))}
          </div>
        )}

        <p className="text-xs text-gray-400 mt-4 border-t border-gray-50 pt-3">
          💡 Tip: si temporariamente no podés procesar pagos con tarjeta o Mercado Pago,
          deshabilitá esos métodos para que los clientes no los vean disponibles.
        </p>
      </section>

      {/* ── Sección 2: Cuenta bancaria ─────────────────────────── */}
      <section className="card p-6">
        <div className="flex items-center gap-3 mb-1">
          <Landmark className="w-5 h-5 text-glam-500" />
          <h2 className="text-base font-semibold text-gray-800">Cuenta bancaria — Transferencias</h2>
        </div>
        <p className="text-sm text-gray-500 mb-5">
          Estos datos se muestran al cliente cuando elige "Transferencia Bancaria" en el checkout.
        </p>

        {cargandoCB ? (
          <div className="flex justify-center py-8"><Spinner tamaño="md" /></div>
        ) : (
          <div className="flex flex-col gap-4">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-xs font-medium text-gray-600 mb-1">Banco</label>
                <Input
                  name="banco"
                  value={cuenta.banco}
                  onChange={e => setCuenta(p => ({ ...p, banco: e.target.value }))}
                  placeholder="Ej: Banco Galicia"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-gray-600 mb-1">Titular de la cuenta</label>
                <Input
                  name="titular"
                  value={cuenta.titular}
                  onChange={e => setCuenta(p => ({ ...p, titular: e.target.value }))}
                  placeholder="Nombre completo o razón social"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-gray-600 mb-1">CBU / CVU</label>
                <Input
                  name="cbu"
                  value={cuenta.cbu}
                  onChange={e => setCuenta(p => ({ ...p, cbu: e.target.value }))}
                  placeholder="22 dígitos"
                  maxLength={22}
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-gray-600 mb-1">Alias</label>
                <Input
                  name="alias"
                  value={cuenta.alias}
                  onChange={e => setCuenta(p => ({ ...p, alias: e.target.value }))}
                  placeholder="Ej: glam.cosmeticos"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-gray-600 mb-1">CUIT / CUIL <span className="text-gray-400">(opcional)</span></label>
                <Input
                  name="cuit"
                  value={cuenta.cuit}
                  onChange={e => setCuenta(p => ({ ...p, cuit: e.target.value }))}
                  placeholder="Ej: 20-12345678-9"
                />
              </div>
            </div>

            <div className="flex justify-end mt-2">
              <Button onClick={handleGuardarCuenta} cargando={guardando} className="flex items-center gap-2">
                <Save className="w-4 h-4" />
                Guardar datos bancarios
              </Button>
            </div>
          </div>
        )}
      </section>
    </div>
  )
}
