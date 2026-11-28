import { useState, useEffect, type FormEvent } from 'react'
import { useConfirmacion } from '../../hooks/useConfirmacion'
import { MapPin, Plus, Trash2 } from 'lucide-react'
import { getMisDirecciones, agregarDireccion, eliminarDireccion, setDireccionPrincipal } from '../../api/auth.api'
import type { DireccionEnvio } from '../../types/auth.types'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Modal } from '../../components/ui/Modal'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Badge } from '../../components/ui/Badge'

// =============================================
// MIS DIRECCIONES PAGE
// Gestión de direcciones de envío del usuario.
// =============================================

const formVacio = {
  provincia: '',
  ciudad: '',
  calle: '',
  piso: '',
  codigoPostal: '',
}

export function MisDirecciones() {
  const { confirmar, modalConfirmacion } = useConfirmacion()
  const [direcciones, setDirecciones] = useState<DireccionEnvio[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [modalAbierto, setModalAbierto] = useState(false)
  const [form, setForm] = useState(formVacio)
  const [guardando, setGuardando] = useState(false)

  const cargar = () => {
    setCargando(true)
    getMisDirecciones()
      .then(setDirecciones)
      .catch(() => setError('No se pudieron cargar las direcciones.'))
      .finally(() => setCargando(false))
  }

  useEffect(() => { cargar() }, [])

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setForm({ ...form, [e.target.name]: e.target.value })
  }

  const handleGuardar = async (e: FormEvent) => {
    e.preventDefault()
    setGuardando(true)
    try {
      await agregarDireccion({
        provincia: form.provincia,
        ciudad: form.ciudad,
        calle: form.calle,
        piso: form.piso || undefined,
        codigoPostal: form.codigoPostal,
        esPrincipal: direcciones.length === 0, // primera dirección → principal automáticamente
      })
      setModalAbierto(false)
      setForm(formVacio)
      cargar()
    } catch {
      setError('No se pudo guardar la dirección.')
    } finally {
      setGuardando(false)
    }
  }

  const handleEliminar = async (id: number) => {
    const ok = await confirmar({
      titulo: 'Eliminar dirección',
      mensaje: '¿Eliminar esta dirección de envío?',
    })
    if (!ok) return
    try {
      await eliminarDireccion(id)
      cargar()
    } catch {
      setError('No se pudo eliminar la dirección.')
    }
  }

  const handlePrincipal = async (id: number) => {
    try {
      await setDireccionPrincipal(id)
      cargar()
    } catch {
      setError('No se pudo actualizar la dirección principal.')
    }
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  return (
    <div className="max-w-2xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-gray-900">Mis direcciones</h1>
        <Button tamaño="sm" onClick={() => setModalAbierto(true)}>
          <Plus className="w-4 h-4" />
          Agregar
        </Button>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      {direcciones.length === 0 ? (
        <div className="text-center py-12 text-gray-400">
          <MapPin className="w-10 h-10 mx-auto mb-3 text-glam-200" />
          <p>No tenés direcciones guardadas.</p>
        </div>
      ) : (
        <div className="flex flex-col gap-3">
          {direcciones.map((dir) => (
            <div key={dir.id} className="card p-4 flex items-start gap-3">
              <MapPin className="w-4 h-4 text-glam-400 mt-0.5 shrink-0" />
              <div className="flex-1 min-w-0">
                <p className="text-sm font-medium text-gray-800">
                  {dir.calle}{dir.piso ? `, ${dir.piso}` : ''}
                </p>
                <p className="text-xs text-gray-500">
                  {dir.ciudad}, {dir.provincia} — CP {dir.codigoPostal}
                </p>
                {dir.esPrincipal && (
                  <Badge className="mt-1">Principal</Badge>
                )}
              </div>
              <div className="flex items-center gap-2 shrink-0">
                {!dir.esPrincipal && (
                  <button
                    onClick={() => handlePrincipal(dir.id)}
                    className="text-xs text-glam-500 hover:underline"
                  >
                    Marcar principal
                  </button>
                )}
                <button
                  onClick={() => handleEliminar(dir.id)}
                  className="text-gray-300 hover:text-red-500 transition-colors"
                  aria-label="Eliminar dirección"
                >
                  <Trash2 className="w-4 h-4" />
                </button>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Modal para agregar dirección */}
      <Modal abierto={modalAbierto} onCerrar={() => setModalAbierto(false)} titulo="Nueva dirección">
        <form onSubmit={handleGuardar} className="flex flex-col gap-3">
          <Input label="Calle y número" name="calle" value={form.calle} onChange={handleChange} placeholder="Av. Corrientes 1234" required />
          <Input label="Piso / Departamento" name="piso" value={form.piso} onChange={handleChange} placeholder="3° A (opcional)" />
          <div className="grid grid-cols-2 gap-3">
            <Input label="Ciudad" name="ciudad" value={form.ciudad} onChange={handleChange} placeholder="Buenos Aires" required />
            <Input label="Código postal" name="codigoPostal" value={form.codigoPostal} onChange={handleChange} placeholder="1043" required />
          </div>
          <Input label="Provincia" name="provincia" value={form.provincia} onChange={handleChange} placeholder="Buenos Aires" required />
          <div className="flex gap-2 justify-end mt-2">
            <Button variante="secondary" type="button" onClick={() => setModalAbierto(false)}>
              Cancelar
            </Button>
            <Button type="submit" cargando={guardando}>
              Guardar
            </Button>
          </div>
        </form>
      </Modal>

      {/* Modal de confirmación de eliminación */}
      {modalConfirmacion}
    </div>
  )
}
