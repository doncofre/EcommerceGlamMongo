import { useState, useEffect, useMemo } from 'react'
import { LogOut, RefreshCw } from 'lucide-react'
import { getSesionesActivas, revocarSesion, revocarSesionesDeUsuario, type Sesion } from '../../api/sesiones.api'
import { useConfirmacion } from '../../hooks/useConfirmacion'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Button } from '../../components/ui/Button'
import { mensajeDeError } from '../../helpers/validacion.helpers'

// =============================================
// SESIONES ADMIN PAGE
// Lista las sesiones activas (refresh tokens vigentes) de todos los usuarios
// y permite cerrarlas: una puntual o todas las de un usuario.
// =============================================

function formatearFechaHora(iso: string) {
  return new Date(iso).toLocaleString('es-AR', { dateStyle: 'short', timeStyle: 'short' })
}

export function AdminSesiones() {
  const { confirmar, modalConfirmacion } = useConfirmacion()
  const [sesiones, setSesiones] = useState<Sesion[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [exito, setExito] = useState('')
  const [filtroRol, setFiltroRol] = useState<'' | 'admin' | 'user'>('')

  const cargar = () => {
    setCargando(true)
    setError('')
    getSesionesActivas()
      .then(setSesiones)
      .catch((e) => setError(mensajeDeError(e, 'No se pudieron cargar las sesiones.')))
      .finally(() => setCargando(false))
  }

  useEffect(() => { cargar() }, [])

  const visibles = useMemo(
    () => (filtroRol ? sesiones.filter((s) => s.rol === filtroRol) : sesiones),
    [sesiones, filtroRol],
  )

  const handleRevocar = async (s: Sesion) => {
    const ok = await confirmar({
      titulo: 'Cerrar sesión',
      mensaje: (
        <>
          ¿Cerrar esta sesión de <strong>{s.usuario}</strong>?
          {s.esSesionActual && <span className="block mt-2 text-red-600">Es tu sesión actual: vas a tener que volver a iniciar sesión.</span>}
        </>
      ),
      textoConfirmar: 'Cerrar sesión',
    })
    if (!ok) return
    try {
      await revocarSesion(s.id)
      setExito('Sesión cerrada.')
      cargar()
    } catch (e) {
      setError(mensajeDeError(e, 'No se pudo cerrar la sesión.'))
    }
  }

  const handleRevocarUsuario = async (s: Sesion) => {
    const ok = await confirmar({
      titulo: 'Cerrar todas las sesiones',
      mensaje: <>¿Cerrar <strong>todas</strong> las sesiones de <strong>{s.usuario}</strong> ({s.email})?</>,
      textoConfirmar: 'Cerrar todas',
    })
    if (!ok) return
    try {
      await revocarSesionesDeUsuario(s.usuarioId)
      setExito(`Se cerraron todas las sesiones de ${s.usuario}.`)
      cargar()
    } catch (e) {
      setError(mensajeDeError(e, 'No se pudieron cerrar las sesiones.'))
    }
  }

  return (
    <div className="p-4 sm:p-6">
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <div>
          <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Sesiones activas</h1>
          <p className="text-sm text-gray-500 mt-0.5">Usuarios con sesión iniciada. Podés cerrarlas desde acá.</p>
        </div>
        <div className="flex items-center gap-2">
          <select
            value={filtroRol}
            onChange={(e) => setFiltroRol(e.target.value as '' | 'admin' | 'user')}
            className="input text-sm"
            aria-label="Filtrar por rol"
          >
            <option value="">Todos los roles</option>
            <option value="admin">admin</option>
            <option value="user">user</option>
          </select>
          <Button variante="secondary" tamaño="sm" onClick={cargar}>
            <RefreshCw className="w-4 h-4" /> Actualizar
          </Button>
        </div>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}
      {exito && <AlertaMensaje tipo="exito" className="mb-4">{exito}</AlertaMensaje>}

      {cargando ? (
        <div className="flex justify-center py-20"><Spinner /></div>
      ) : (
        <div className="card p-0 overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 border-b border-gray-100">
              <tr>
                <th className="text-left px-3 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Usuario</th>
                <th className="text-left px-3 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Rol</th>
                <th className="hidden sm:table-cell text-left px-3 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Inicio</th>
                <th className="hidden md:table-cell text-left px-3 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Vence</th>
                <th className="px-3 sm:px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {visibles.map((s) => (
                <tr key={s.id} className="hover:bg-gray-50">
                  <td className="px-3 sm:px-4 py-3">
                    <p className="font-medium text-gray-800">
                      {s.usuario}
                      {s.esSesionActual && <span className="ml-2 text-xs text-glam-600">(vos)</span>}
                    </p>
                    <p className="text-xs text-gray-400 break-all">{s.email}</p>
                  </td>
                  <td className="px-3 sm:px-4 py-3">
                    <span className={`text-xs font-semibold px-2 py-0.5 rounded-full ${s.rol === 'admin' ? 'bg-red-50 text-red-700' : 'bg-gray-100 text-gray-600'}`}>
                      {s.rol}
                    </span>
                  </td>
                  <td className="hidden sm:table-cell px-3 sm:px-4 py-3 text-gray-500">{formatearFechaHora(s.fechaCreacion)}</td>
                  <td className="hidden md:table-cell px-3 sm:px-4 py-3 text-gray-500">{formatearFechaHora(s.fechaExpiracion)}</td>
                  <td className="px-3 sm:px-4 py-3">
                    <div className="flex flex-col sm:flex-row gap-2 sm:justify-end">
                      <button
                        onClick={() => handleRevocar(s)}
                        className="inline-flex items-center gap-1 text-xs text-red-600 hover:underline font-medium whitespace-nowrap"
                      >
                        <LogOut className="w-3.5 h-3.5" /> Cerrar
                      </button>
                      <button
                        onClick={() => handleRevocarUsuario(s)}
                        className="text-xs text-gray-500 hover:text-red-600 hover:underline whitespace-nowrap"
                      >
                        Cerrar todas del usuario
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {visibles.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-10 text-center text-gray-400">No hay sesiones activas.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      <p className="mt-3 text-xs text-gray-400">{visibles.length} sesiones activas</p>

      {modalConfirmacion}
    </div>
  )
}
