import { useState, useEffect } from 'react'
import { api } from '../../api/axiosConfig'
import type { Usuario } from '../../types/auth.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearFecha } from '../../helpers/formato.helpers'

// =============================================
// CLIENTES ADMIN PAGE
// Lista de todos los usuarios. El administrador
// puede cambiar el rol de cualquier usuario.
// =============================================

const TIPOS_USUARIO = [
  { id: 1, label: 'Administrador', color: 'bg-red-100 text-red-700' },
  { id: 2, label: 'Empleado',      color: 'bg-purple-100 text-purple-700' },
  { id: 3, label: 'Mayorista',     color: 'bg-blue-100 text-blue-700' },
  { id: 4, label: 'Minorista',     color: 'bg-gray-100 text-gray-600' },
  { id: 5, label: 'Hab.',          color: 'bg-green-100 text-green-700' },
]

/** Rol de acceso: "admin" (Administrador/Empleado) o "user" (resto). */
function rolDe(u: Usuario) {
  return u.rol ?? (u.tipoUsuarioId <= 2 ? 'admin' : 'user')
}

function badgeTipo(tipoId: number) {
  const tipo = TIPOS_USUARIO.find((t) => t.id === tipoId)
  return tipo ?? { id: 0, label: 'Cliente', color: 'bg-gray-100 text-gray-500' }
}

export function AdminClientes() {
  const [usuarios, setUsuarios] = useState<Usuario[]>([])
  const [busqueda, setBusqueda] = useState('')
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [exito, setExito] = useState('')

  // Modal de cambio de rol
  const [modalUsuario, setModalUsuario] = useState<Usuario | null>(null)
  const [nuevoRol, setNuevoRol] = useState<number>(4)
  const [cambiandoRol, setCambiandoRol] = useState(false)

  const cargar = () => {
    setCargando(true)
    api.get<Usuario[]>('/usuarios')
      .then((r) => setUsuarios(r.data))
      .catch(() => setError('No se pudo cargar la lista de clientes.'))
      .finally(() => setCargando(false))
  }

  useEffect(() => { cargar() }, [])

  const abrirModal = (u: Usuario) => {
    setModalUsuario(u)
    setNuevoRol(u.tipoUsuarioId)
  }

  const handleCambiarRol = async () => {
    if (!modalUsuario) return
    setCambiandoRol(true)
    try {
      await api.patch(`/usuarios/${modalUsuario.id}/rol`, { tipoUsuarioId: nuevoRol })
      setExito(`Rol actualizado para ${modalUsuario.nombre} ${modalUsuario.apellido}.`)
      setTimeout(() => setExito(''), 3000)
      setModalUsuario(null)
      cargar()
    } catch {
      setError('No se pudo cambiar el rol.')
    } finally {
      setCambiandoRol(false)
    }
  }

  const filtrados = usuarios.filter((u) =>
    `${u.nombre} ${u.apellido} ${u.email}`.toLowerCase().includes(busqueda.toLowerCase())
  )

  if (cargando) return <div className="flex justify-center py-20"><Spinner /></div>

  return (
    <div className="p-4 sm:p-6">
      <h1 className="text-xl sm:text-2xl font-bold text-gray-900 mb-6">Clientes</h1>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}
      {exito && <AlertaMensaje tipo="exito" className="mb-4">{exito}</AlertaMensaje>}

      <div className="mb-4 max-w-sm">
        <input
          type="text"
          value={busqueda}
          onChange={(e) => setBusqueda(e.target.value)}
          placeholder="Buscar por nombre o email..."
          className="input w-full"
        />
      </div>

      <div className="card p-0 overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-gray-50 border-b border-gray-100">
            <tr>
              <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Nombre</th>
              <th className="hidden md:table-cell text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Email</th>
              <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Rol / tipo</th>
              <th className="hidden sm:table-cell text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Registrado</th>
              <th className="px-2.5 sm:px-4 py-3" />
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {filtrados.map((u) => {
              const tipo = badgeTipo(u.tipoUsuarioId)
              return (
                <tr key={u.id} className="hover:bg-gray-50">
                  <td className="px-2.5 sm:px-4 py-3">
                    <p className="font-medium text-gray-800">{u.nombre} {u.apellido}</p>
                    <p className="md:hidden text-xs text-gray-400 break-all">{u.email}</p>
                  </td>
                  <td className="hidden md:table-cell px-2.5 sm:px-4 py-3 text-gray-500">{u.email}</td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <div className="flex flex-wrap items-center gap-1.5">
                      <span className={`text-xs font-semibold px-2 py-0.5 rounded-full whitespace-nowrap ${rolDe(u) === 'admin' ? 'bg-red-50 text-red-700' : 'bg-gray-100 text-gray-600'}`}>
                        {rolDe(u)}
                      </span>
                      <span className={`text-xs font-medium px-2 py-0.5 rounded-full whitespace-nowrap ${tipo.color}`}>
                        {tipo.label}
                      </span>
                    </div>
                  </td>
                  <td className="hidden sm:table-cell px-2.5 sm:px-4 py-3 text-gray-400">{formatearFecha(u.fechaCreacion)}</td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <button
                      onClick={() => abrirModal(u)}
                      className="text-xs text-glam-600 hover:text-glam-800 hover:underline font-medium whitespace-nowrap"
                    >
                      Cambiar rol
                    </button>
                  </td>
                </tr>
              )
            })}
            {filtrados.length === 0 && (
              <tr>
                <td colSpan={5} className="px-2.5 sm:px-4 py-10 text-center text-gray-400">Sin resultados.</td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <p className="mt-3 text-xs text-gray-400">{filtrados.length} usuarios</p>

      {/* Modal cambio de rol */}
      {modalUsuario && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-3 sm:p-4 bg-black/40">
          <div className="bg-white rounded-xl shadow-xl p-5 sm:p-6 max-w-sm w-full max-h-[90vh] overflow-y-auto">
            <h3 className="text-lg font-bold text-gray-900 mb-1">Cambiar rol</h3>
            <p className="text-sm text-gray-500 mb-4">
              {modalUsuario.nombre} {modalUsuario.apellido} — {modalUsuario.email}
            </p>

            <div className="flex flex-col gap-2 mb-5">
              {TIPOS_USUARIO.map((tipo) => (
                <label key={tipo.id} className="flex items-center gap-3 cursor-pointer">
                  <input
                    type="radio"
                    name="rol"
                    value={tipo.id}
                    checked={nuevoRol === tipo.id}
                    onChange={() => setNuevoRol(tipo.id)}
                    className="accent-glam-500"
                  />
                  <span className={`text-xs font-medium px-2 py-0.5 rounded-full ${tipo.color}`}>
                    {tipo.label}
                  </span>
                  <span className="text-xs font-mono text-gray-400">rol: {tipo.id <= 2 ? 'admin' : 'user'}</span>
                  {tipo.id === 4 && <span className="text-xs text-gray-400">(registro público)</span>}
                  {tipo.id === 5 && <span className="text-xs text-gray-400">(descuento especial)</span>}
                </label>
              ))}
            </div>

            <div className="flex gap-3">
              <button
                onClick={handleCambiarRol}
                disabled={cambiandoRol || nuevoRol === modalUsuario.tipoUsuarioId}
                className="flex-1 bg-glam-500 hover:bg-glam-600 text-white text-sm font-medium py-2 px-4 rounded-lg transition-colors disabled:opacity-50"
              >
                {cambiandoRol ? 'Guardando...' : 'Confirmar'}
              </button>
              <button
                onClick={() => setModalUsuario(null)}
                className="flex-1 btn-secondary"
              >
                Cancelar
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
