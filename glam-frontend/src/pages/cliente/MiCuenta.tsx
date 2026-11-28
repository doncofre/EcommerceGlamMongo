import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { User, MapPin, ShoppingBag, Video, Pencil } from 'lucide-react'
import { useAuth } from '../../hooks/useAuth'
import { actualizarPerfil } from '../../api/auth.api'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Card, CardHeader, CardTitle, CardBody } from '../../components/ui/Card'
import { Badge } from '../../components/ui/Badge'

// =============================================
// MI CUENTA PAGE
// Vista general del perfil del usuario. Acceso rápido a secciones.
// =============================================

// Nombres de los tipos de usuario para mostrar en pantalla
const tiposUsuario: Record<number, string> = {
  1: 'Administrador',
  2: 'Empleado',
  3: 'Mayorista',
  4: 'Minorista',
  5: 'Cliente habitual',
}

export function MiCuenta() {
  const { usuario, actualizarUsuario } = useAuth()
  const [editando, setEditando] = useState(false)
  const [form, setForm] = useState({ nombre: '', apellido: '', dni: '', telefono: '' })
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState('')
  const [ok, setOk] = useState(false)

  if (!usuario) return null

  const abrirEdicion = () => {
    setForm({
      nombre: usuario.nombre ?? '',
      apellido: usuario.apellido ?? '',
      dni: usuario.dni ?? '',
      telefono: usuario.telefono ?? '',
    })
    setError('')
    setOk(false)
    setEditando(true)
  }

  const handleGuardar = async (e: FormEvent) => {
    e.preventDefault()
    if (!form.nombre.trim()) { setError('El nombre es obligatorio.'); return }
    const dniNumeros = form.dni.replace(/\D/g, '')
    if (dniNumeros && (dniNumeros.length < 7 || dniNumeros.length > 8)) {
      setError('El DNI debe tener 7 u 8 números.')
      return
    }
    setGuardando(true)
    setError('')
    try {
      const actualizado = await actualizarPerfil({
        nombre: form.nombre.trim(),
        apellido: form.apellido.trim(),
        dni: dniNumeros,
        telefono: form.telefono.trim(),
      })
      actualizarUsuario({ ...usuario, ...actualizado })
      setEditando(false)
      setOk(true)
    } catch (err: unknown) {
      const m = (err as { response?: { data?: { mensaje?: string } } })?.response?.data?.mensaje
      setError(m || 'No se pudieron guardar los cambios. Intentá de nuevo.')
    } finally {
      setGuardando(false)
    }
  }

  const sinDato = <span className="text-gray-300 font-normal">Sin cargar</span>

  const tipoLabel = tiposUsuario[usuario.tipoUsuarioId] ?? 'Cliente'

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <h1 className="text-2xl font-bold text-gray-900 mb-6">Mi cuenta</h1>

      {/* Datos del perfil */}
      <Card className="mb-6">
        <CardHeader>
          <div className="flex items-center gap-3">
            <div className="w-12 h-12 bg-glam-100 rounded-full flex items-center justify-center">
              <User className="w-6 h-6 text-glam-600" />
            </div>
            <div>
              <CardTitle>{usuario.nombre} {usuario.apellido}</CardTitle>
              <p className="text-sm text-gray-500">{usuario.email}</p>
            </div>
            <Badge className="ml-auto">{tipoLabel}</Badge>
          </div>
        </CardHeader>
        <CardBody>
          {ok && !editando && <AlertaMensaje tipo="exito" className="mb-4">Tus datos se guardaron.</AlertaMensaje>}

          {!editando ? (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
                <div>
                  <p className="text-gray-400">DNI</p>
                  <p className="font-medium text-gray-700">{usuario.dni || sinDato}</p>
                </div>
                <div>
                  <p className="text-gray-400">Teléfono</p>
                  <p className="font-medium text-gray-700">{usuario.telefono || sinDato}</p>
                </div>
              </div>
              <Button variante="secondary" tamaño="sm" className="mt-4" onClick={abrirEdicion}>
                <Pencil className="w-4 h-4" /> Editar mis datos
              </Button>
            </>
          ) : (
            <form onSubmit={handleGuardar} className="flex flex-col gap-3">
              {error && <AlertaMensaje tipo="error">{error}</AlertaMensaje>}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <Input label="Nombre" name="nombre" value={form.nombre} maxLength={100}
                  onChange={(e) => setForm({ ...form, nombre: e.target.value })} required />
                <Input label="Apellido" name="apellido" value={form.apellido} maxLength={100}
                  onChange={(e) => setForm({ ...form, apellido: e.target.value })} />
                <Input label="DNI" name="dni" value={form.dni} inputMode="numeric" maxLength={10} placeholder="Solo números"
                  onChange={(e) => setForm({ ...form, dni: e.target.value })} />
                <Input label="Teléfono" name="telefono" type="tel" value={form.telefono} maxLength={30} placeholder="Ej: 341 555-1234"
                  onChange={(e) => setForm({ ...form, telefono: e.target.value })} />
              </div>
              <p className="text-xs text-gray-400">El email no se puede cambiar.</p>
              <div className="flex gap-2 justify-end">
                <Button type="button" variante="secondary" onClick={() => setEditando(false)}>Cancelar</Button>
                <Button type="submit" cargando={guardando}>Guardar</Button>
              </div>
            </form>
          )}
        </CardBody>
      </Card>

      {/* Accesos rápidos */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <Link
          to="/mis-pedidos"
          className="card p-5 flex flex-col items-center gap-2 hover:border-glam-300 transition-colors text-center group"
        >
          <ShoppingBag className="w-8 h-8 text-glam-500 group-hover:scale-110 transition-transform" />
          <span className="font-medium text-gray-800">Mis pedidos</span>
          <span className="text-xs text-gray-400">Ver historial de compras</span>
        </Link>

        <Link
          to="/mis-direcciones"
          className="card p-5 flex flex-col items-center gap-2 hover:border-glam-300 transition-colors text-center group"
        >
          <MapPin className="w-8 h-8 text-glam-500 group-hover:scale-110 transition-transform" />
          <span className="font-medium text-gray-800">Mis direcciones</span>
          <span className="text-xs text-gray-400">Gestionar envíos</span>
        </Link>

        <Link
          to="/mis-cursos"
          className="card p-5 flex flex-col items-center gap-2 hover:border-glam-300 transition-colors text-center group"
        >
          <Video className="w-8 h-8 text-glam-500 group-hover:scale-110 transition-transform" />
          <span className="font-medium text-gray-800">Mis cursos</span>
          <span className="text-xs text-gray-400">Ver cursos comprados</span>
        </Link>
      </div>
    </div>
  )
}
