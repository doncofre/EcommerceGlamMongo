import { useState, useEffect, type FormEvent } from 'react'
import { validarTexto, validarNumero, mensajeDeError } from '../../helpers/validacion.helpers'
import { useConfirmacion } from '../../hooks/useConfirmacion'
import { Plus, Trash2, Video } from 'lucide-react'
import { getCursos, crearCurso, actualizarCurso, eliminarCurso } from '../../api/cursos.api'
import type { Curso, CrearCursoRequest } from '../../types/curso.types'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Modal } from '../../components/ui/Modal'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// CURSOS ADMIN PAGE
// Gestión de cursos de manicura.
// =============================================

const formVacio: CrearCursoRequest = { nombre: '', descripcion: '', precio: 0, imagenUrl: '', videos: [] }

export function AdminCursos() {
  const { confirmar, modalConfirmacion } = useConfirmacion()
  const [cursos, setCursos] = useState<Curso[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [modal, setModal] = useState(false)
  const [editando, setEditando] = useState<Curso | null>(null)
  const [form, setForm] = useState<CrearCursoRequest>(formVacio)
  const [guardando, setGuardando] = useState(false)
  const [errorForm, setErrorForm] = useState('')

  const cargar = () => {
    setCargando(true)
    getCursos()
      .then(setCursos)
      .catch(() => setError('No se pudo cargar.'))
      .finally(() => setCargando(false))
  }

  useEffect(() => { cargar() }, [])

  const abrirCrear = () => { setEditando(null); setForm(formVacio); setErrorForm(''); setModal(true) }
  const abrirEditar = (c: Curso) => { setEditando(c); setForm({ nombre: c.nombre, descripcion: c.descripcion ?? '', precio: c.precio, imagenUrl: c.imagenUrl ?? '', videos: [] }); setErrorForm(''); setModal(true) }

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    const { name, value } = e.target
    setForm({ ...form, [name]: name === 'precio' ? Number(value) : value })
  }

  const handleGuardar = async (e: FormEvent) => {
    e.preventDefault()
    const errorValidacion =
      validarTexto(form.nombre, 'El nombre del curso', 3, 200) ??
      validarNumero(form.precio, 'El precio')
    if (errorValidacion) {
      setErrorForm(errorValidacion)
      return
    }
    setErrorForm('')
    setGuardando(true)
    try {
      if (editando) await actualizarCurso(editando.id, form)
      else await crearCurso(form)
      setModal(false)
      cargar()
    } catch (err) { setErrorForm(mensajeDeError(err, 'No se pudo guardar el curso.')) }
    finally { setGuardando(false) }
  }

  const handleEliminar = async (c: Curso) => {
    const ok = await confirmar({
      titulo: 'Dar de baja curso',
      mensaje: <>¿Seguro que querés dar de baja el curso <strong>"{c.nombre}"</strong>? Dejará de mostrarse en la tienda.</>,
      textoConfirmar: 'Dar de baja',
    })
    if (!ok) return
    try {
      await eliminarCurso(c.id)
      cargar()
    } catch {
      setError('No se pudo eliminar el curso.')
    }
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner /></div>

  return (
    <div className="p-4 sm:p-6">
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Cursos</h1>
        <Button tamaño="sm" onClick={abrirCrear}><Plus className="w-4 h-4" /> Nuevo curso</Button>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
        {cursos.map((c) => (
          <div key={c.id} className="card p-4 flex flex-col gap-2">
            <div className="aspect-video bg-glam-50 rounded-lg flex items-center justify-center mb-2">
              {c.imagenUrl
                ? <img src={c.imagenUrl} alt={c.nombre} className="w-full h-full object-cover rounded-lg" />
                : <Video className="w-8 h-8 text-glam-200" />}
            </div>
            <p className="font-semibold text-gray-800">{c.nombre}</p>
            <p className="text-glam-600 font-bold">{formatearPrecio(c.precio)}</p>
            <div className="flex gap-2 mt-auto pt-2">
              <Button variante="secondary" tamaño="sm" onClick={() => abrirEditar(c)} className="flex-1">Editar</Button>
              <button onClick={() => handleEliminar(c)} className="text-gray-300 hover:text-red-500" aria-label="Eliminar curso">
                <Trash2 className="w-4 h-4" />
              </button>
            </div>
          </div>
        ))}
        {cursos.length === 0 && (
          <div className="col-span-3 text-center py-12 text-gray-400">Sin cursos cargados.</div>
        )}
      </div>

      <Modal abierto={modal} onCerrar={() => setModal(false)} titulo={editando ? 'Editar curso' : 'Nuevo curso'}>
        <form onSubmit={handleGuardar} className="flex flex-col gap-3" noValidate>
          {errorForm && <AlertaMensaje tipo="error">{errorForm}</AlertaMensaje>}
          <Input label="Nombre" name="nombre" value={form.nombre} onChange={handleChange} required />
          <div>
            <label className="text-sm font-medium text-gray-700 block mb-1">Descripción</label>
            <textarea name="descripcion" value={form.descripcion ?? ''} onChange={handleChange}
              className="input w-full h-24 resize-none" placeholder="Descripción del curso..." />
          </div>
          <Input label="Precio ($)" type="number" name="precio" min={0} step="0.01" value={form.precio} onChange={handleChange} required />
          <Input label="Imagen (URL)" name="imagenUrl" value={form.imagenUrl ?? ''} onChange={handleChange} />
          <div className="flex gap-2 justify-end">
            <Button variante="secondary" type="button" onClick={() => setModal(false)}>Cancelar</Button>
            <Button type="submit" cargando={guardando}>Guardar</Button>
          </div>
        </form>
      </Modal>

      {/* Modal de confirmación de eliminación */}
      {modalConfirmacion}
    </div>
  )
}
