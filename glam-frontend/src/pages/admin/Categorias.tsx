import { useState, useEffect } from 'react'
import { ChevronRight, ChevronDown, Plus, Pencil, Trash2, FolderOpen, Folder } from 'lucide-react'
import {
  getCategorias,
  getCategoriasPaginadas,
  crearCategoria,
  actualizarCategoria,
  eliminarCategoria,
} from '../../api/productos.api'
import type { Categoria } from '../../types/producto.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Paginacion } from '../../components/ui/Paginacion'

/** Máximo de caracteres de la descripción (igual que el backend) */
const MAX_DESCRIPCION = 500

/** Categorías raíz por página en el árbol del admin */
const LIMITE_POR_PAGINA = 5

// =============================================
// ADMIN — GESTIÓN DE CATEGORÍAS
// Árbol interactivo con CRUD completo.
// Soporta categorías raíz y subcategorías.
// =============================================

/** Aplana el árbol de categorías en una lista plana para los selectores */
function aplanarCategorias(cats: Categoria[], nivel = 0): Array<Categoria & { nivel: number }> {
  const resultado: Array<Categoria & { nivel: number }> = []
  for (const c of cats) {
    resultado.push({ ...c, nivel })
    if (c.subcategorias?.length) {
      resultado.push(...aplanarCategorias(c.subcategorias, nivel + 1))
    }
  }
  return resultado
}

// --------------------------------------------------
// FORMULARIO DE CREAR / EDITAR
// --------------------------------------------------
interface FormProps {
  categorias: Categoria[]
  editando: Categoria | null
  onGuardar: (nombre: string, descripcion: string, padreId?: number) => Promise<void>
  onCancelar: () => void
  guardando: boolean
  error: string
}

function FormCategoria({ categorias, editando, onGuardar, onCancelar, guardando, error }: FormProps) {
  const [nombre, setNombre] = useState(editando?.nombre ?? '')
  const [descripcion, setDescripcion] = useState(editando?.descripcion ?? '')
  const [padreId, setPadreId] = useState<number | ''>(editando?.categoriaPadreId ?? '')
  const [errorValidacion, setErrorValidacion] = useState('')

  // Al cambiar el item editado, sincronizar el formulario
  useEffect(() => {
    setNombre(editando?.nombre ?? '')
    setDescripcion(editando?.descripcion ?? '')
    setPadreId(editando?.categoriaPadreId ?? '')
    setErrorValidacion('')
  }, [editando])

  const planas = aplanarCategorias(categorias)

  // Al editar, excluimos la misma categoría y sus descendientes del selector
  function esDescendiente(cat: Categoria & { nivel: number }, idExcluir: number): boolean {
    if (cat.id === idExcluir) return true
    return false // la exclusión completa de descendientes requeriría lógica extra;
                 // el backend rechaza ciclos si intentan crearse
  }

  const opcionesPadre = planas.filter(
    (c) => !editando || !esDescendiente(c, editando.id)
  )

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    const nombreLimpio = nombre.trim()
    if (nombreLimpio.length < 2 || nombreLimpio.length > 100) {
      setErrorValidacion('El nombre debe tener entre 2 y 100 caracteres.')
      return
    }
    if (descripcion.trim().length > MAX_DESCRIPCION) {
      setErrorValidacion(`La descripción no puede superar los ${MAX_DESCRIPCION} caracteres.`)
      return
    }
    setErrorValidacion('')
    await onGuardar(nombreLimpio, descripcion.trim(), padreId !== '' ? Number(padreId) : undefined)
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      {(errorValidacion || error) && <AlertaMensaje tipo="error">{errorValidacion || error}</AlertaMensaje>}

      <div>
        <label className="block text-sm font-medium text-gray-700 mb-1">
          Nombre de la categoría <span className="text-red-500">*</span>
        </label>
        <input
          type="text"
          value={nombre}
          onChange={(e) => setNombre(e.target.value)}
          placeholder="Ej: Esmaltes, Maquillaje, Uñas..."
          className="input w-full"
          autoFocus
          required
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-gray-700 mb-1">
          Descripción <span className="text-gray-400 font-normal">(opcional, solo la ven los administradores)</span>
        </label>
        <textarea
          value={descripcion}
          onChange={(e) => setDescripcion(e.target.value)}
          placeholder="Ej: Productos para el cuidado y fortalecimiento de uñas."
          className="input w-full h-20 resize-none"
          maxLength={MAX_DESCRIPCION}
        />
        <p className="text-xs text-gray-400 mt-1 text-right">{descripcion.length}/{MAX_DESCRIPCION}</p>
      </div>

      <div>
        <label className="block text-sm font-medium text-gray-700 mb-1">
          Categoría padre <span className="text-gray-400 font-normal">(opcional)</span>
        </label>
        <select
          value={padreId}
          onChange={(e) => setPadreId(e.target.value === '' ? '' : Number(e.target.value))}
          className="input w-full"
        >
          <option value="">— Sin padre (categoría raíz) —</option>
          {opcionesPadre.map((c) => (
            <option key={c.id} value={c.id}>
              {'　'.repeat(c.nivel)}{c.nivel > 0 ? '↳ ' : ''}{c.nombre}
            </option>
          ))}
        </select>
        <p className="text-xs text-gray-400 mt-1">
          Si seleccionás una padre, esta será una subcategoría dentro de ella.
        </p>
      </div>

      <div className="flex gap-2 pt-1">
        <button
          type="submit"
          disabled={guardando || !nombre.trim()}
          className="btn-primary flex-1 disabled:opacity-50 disabled:cursor-not-allowed"
        >
          {guardando ? 'Guardando...' : editando ? 'Guardar cambios' : 'Crear categoría'}
        </button>
        <button type="button" onClick={onCancelar} className="btn-secondary flex-1">
          Cancelar
        </button>
      </div>
    </form>
  )
}

// --------------------------------------------------
// NODO DEL ÁRBOL (recursivo)
// --------------------------------------------------
interface NodoProps {
  categoria: Categoria
  expandidos: Set<number>
  onToggle: (id: number) => void
  onEditar: (cat: Categoria) => void
  onEliminar: (cat: Categoria) => void
  nivel?: number
}

function NodoCategoria({ categoria, expandidos, onToggle, onEditar, onEliminar, nivel = 0 }: NodoProps) {
  const tieneHijos = (categoria.subcategorias?.length ?? 0) > 0
  const expandido = expandidos.has(categoria.id)

  return (
    <li>
      <div
        className={`flex items-center gap-1 py-2 px-3 rounded-lg hover:bg-gray-50 group transition-colors`}
        style={{ paddingLeft: `${12 + nivel * 24}px` }}
      >
        {/* Botón expand/collapse */}
        <button
          type="button"
          onClick={() => tieneHijos && onToggle(categoria.id)}
          className={`w-5 h-5 flex items-center justify-center text-gray-400 shrink-0 ${tieneHijos ? 'hover:text-gray-700 cursor-pointer' : 'cursor-default'}`}
        >
          {tieneHijos
            ? expandido
              ? <ChevronDown className="w-4 h-4" />
              : <ChevronRight className="w-4 h-4" />
            : null}
        </button>

        {/* Ícono de carpeta */}
        <span className="text-glam-400 shrink-0">
          {tieneHijos && expandido
            ? <FolderOpen className="w-4 h-4" />
            : <Folder className="w-4 h-4" />}
        </span>

        {/* Nombre y descripción */}
        <span className="flex-1 min-w-0">
          <span className="block text-sm text-gray-800 font-medium">{categoria.nombre}</span>
          {categoria.descripcion && (
            <span className="block text-xs text-gray-400 truncate">{categoria.descripcion}</span>
          )}
        </span>

        {/* Badge subcategorías */}
        {tieneHijos && (
          <span className="text-xs text-gray-400 hidden group-hover:inline">
            {categoria.subcategorias!.length} sub
          </span>
        )}

        {/* Acciones */}
        <div className="flex gap-1 opacity-0 group-hover:opacity-100 transition-opacity ml-2">
          <button
            type="button"
            onClick={() => onEditar(categoria)}
            title="Editar"
            className="p-1.5 rounded text-gray-400 hover:text-blue-600 hover:bg-blue-50 transition-colors"
          >
            <Pencil className="w-3.5 h-3.5" />
          </button>
          <button
            type="button"
            onClick={() => onEliminar(categoria)}
            title="Eliminar"
            className="p-1.5 rounded text-gray-400 hover:text-red-600 hover:bg-red-50 transition-colors"
          >
            <Trash2 className="w-3.5 h-3.5" />
          </button>
        </div>
      </div>

      {/* Subcategorías */}
      {tieneHijos && expandido && (
        <ul>
          {categoria.subcategorias!.map((sub) => (
            <NodoCategoria
              key={sub.id}
              categoria={sub}
              expandidos={expandidos}
              onToggle={onToggle}
              onEditar={onEditar}
              onEliminar={onEliminar}
              nivel={nivel + 1}
            />
          ))}
        </ul>
      )}
    </li>
  )
}

// --------------------------------------------------
// PÁGINA PRINCIPAL
// --------------------------------------------------
export function AdminCategorias() {
  // Árbol completo: para el selector de categoría padre y el contador total
  const [categorias, setCategorias] = useState<Categoria[]>([])
  // Página actual de categorías raíz (cada una con sus subcategorías)
  const [paginaCategorias, setPaginaCategorias] = useState<Categoria[]>([])
  const [pagina, setPagina] = useState(1)
  const [totalPaginas, setTotalPaginas] = useState(1)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [errorForm, setErrorForm] = useState('')
  const [exito, setExito] = useState('')

  const [mostrarForm, setMostrarForm] = useState(false)
  const [editando, setEditando] = useState<Categoria | null>(null)
  const [guardando, setGuardando] = useState(false)

  const [expandidos, setExpandidos] = useState<Set<number>>(new Set())
  const [confirmEliminar, setConfirmEliminar] = useState<Categoria | null>(null)
  const [eliminando, setEliminando] = useState(false)

  const cargar = async (paginaPedida = pagina) => {
    try {
      const [todas, resultado] = await Promise.all([
        getCategorias(),
        getCategoriasPaginadas(paginaPedida, LIMITE_POR_PAGINA),
      ])
      // Si la página quedó vacía (por ejemplo, tras eliminar la última categoría), volver a la anterior
      if (resultado.items.length === 0 && paginaPedida > 1) {
        setPagina(paginaPedida - 1)
        return
      }
      setCategorias(todas)
      setPaginaCategorias(resultado.items)
      setTotalPaginas(resultado.totalPaginas)
      // Expandir las raíz de la página al cargar
      setExpandidos(new Set(resultado.items.map((c) => c.id)))
    } catch {
      setError('No se pudieron cargar las categorías.')
    } finally {
      setCargando(false)
    }
  }

  useEffect(() => { cargar(pagina) }, [pagina])

  const toggleExpandido = (id: number) => {
    setExpandidos((prev) => {
      const next = new Set(prev)
      next.has(id) ? next.delete(id) : next.add(id)
      return next
    })
  }

  const abrirCrear = () => {
    setEditando(null)
    setErrorForm('')
    setMostrarForm(true)
  }

  const abrirEditar = (cat: Categoria) => {
    setEditando(cat)
    setErrorForm('')
    setMostrarForm(true)
  }

  const cerrarForm = () => {
    setMostrarForm(false)
    setEditando(null)
    setErrorForm('')
  }

  const mostrarExito = (msg: string) => {
    setExito(msg)
    setTimeout(() => setExito(''), 3000)
  }

  const handleGuardar = async (nombre: string, descripcion: string, padreId?: number) => {
    setGuardando(true)
    setErrorForm('')
    try {
      if (editando) {
        await actualizarCategoria(editando.id, nombre, descripcion)
        mostrarExito('Categoría actualizada correctamente.')
      } else {
        await crearCategoria({ nombre, descripcion: descripcion || undefined, categoriaPadreId: padreId })
        mostrarExito('Categoría creada correctamente.')
      }
      cerrarForm()
      await cargar()
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Error al guardar la categoría.'
      setErrorForm(msg)
    } finally {
      setGuardando(false)
    }
  }

  const handleEliminar = async () => {
    if (!confirmEliminar) return
    setEliminando(true)
    try {
      await eliminarCategoria(confirmEliminar.id)
      mostrarExito('Categoría eliminada correctamente.')
      setConfirmEliminar(null)
      await cargar()
    } catch {
      setError('No se pudo eliminar la categoría. Puede tener productos activos asociados.')
      setConfirmEliminar(null)
    } finally {
      setEliminando(false)
    }
  }

  const totalCategorias = aplanarCategorias(categorias).length

  return (
    <div className="p-4 sm:p-6 max-w-4xl">
      {/* Encabezado */}
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <div>
          <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Categorías</h1>
          <p className="text-sm text-gray-500 mt-0.5">
            {totalCategorias} categoría{totalCategorias !== 1 ? 's' : ''} en total ·{' '}
            {categorias.length} raíz
          </p>
        </div>
        <button onClick={abrirCrear} className="btn-primary flex items-center gap-2">
          <Plus className="w-4 h-4" />
          Nueva categoría
        </button>
      </div>

      {/* Mensajes globales */}
      {exito && <AlertaMensaje tipo="exito" className="mb-4">{exito}</AlertaMensaje>}
      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="grid grid-cols-1 lg:grid-cols-5 gap-6">
        {/* Árbol de categorías */}
        <div className="lg:col-span-3 card p-0 overflow-hidden">
          <div className="px-4 py-3 border-b border-gray-100 bg-gray-50">
            <p className="text-sm font-semibold text-gray-700">Árbol de categorías</p>
          </div>

          {cargando ? (
            <div className="flex justify-center py-10">
              <Spinner tamaño="md" />
            </div>
          ) : paginaCategorias.length === 0 ? (
            <div className="text-center py-12 text-gray-400">
              <Folder className="w-10 h-10 mx-auto mb-2 opacity-40" />
              <p className="text-sm">No hay categorías aún.</p>
              <button onClick={abrirCrear} className="text-glam-500 text-sm mt-1 hover:underline">
                Crear la primera
              </button>
            </div>
          ) : (
            <ul className="py-2">
              {paginaCategorias.map((cat) => (
                <NodoCategoria
                  key={cat.id}
                  categoria={cat}
                  expandidos={expandidos}
                  onToggle={toggleExpandido}
                  onEditar={abrirEditar}
                  onEliminar={(c) => setConfirmEliminar(c)}
                />
              ))}
            </ul>
          )}
          {!cargando && (
            <Paginacion
              pagina={pagina}
              totalPaginas={totalPaginas}
              totalItems={categorias.length}
              onCambiar={setPagina}
              className="px-4 py-3 border-t border-gray-100"
            />
          )}
        </div>

        {/* Panel derecho — formulario o instrucciones */}
        <div className="lg:col-span-2">
          {mostrarForm ? (
            <div className="card">
              <h2 className="text-base font-semibold text-gray-800 mb-4">
                {editando ? `Editar: ${editando.nombre}` : 'Nueva categoría'}
              </h2>
              <FormCategoria
                categorias={categorias}
                editando={editando}
                onGuardar={handleGuardar}
                onCancelar={cerrarForm}
                guardando={guardando}
                error={errorForm}
              />
            </div>
          ) : (
            <div className="card bg-glam-50 border-glam-100">
              <h3 className="text-sm font-semibold text-glam-800 mb-2">¿Cómo funciona?</h3>
              <ul className="text-sm text-glam-700 space-y-2">
                <li>• <strong>Categorías raíz</strong>: agrupaciones principales (Ej: Maquillaje, Uñas).</li>
                <li>• <strong>Subcategorías</strong>: divisiones dentro de una categoría padre (Ej: Esmaltes dentro de Uñas).</li>
                <li>• Para <strong>editar</strong> o <strong>eliminar</strong>, pasá el cursor sobre la categoría.</li>
                <li>• No se puede eliminar una categoría con productos activos asociados.</li>
              </ul>
              <button
                onClick={abrirCrear}
                className="mt-4 w-full btn-primary flex items-center justify-center gap-2 text-sm"
              >
                <Plus className="w-4 h-4" />
                Crear categoría
              </button>
            </div>
          )}
        </div>
      </div>

      {/* Modal de confirmación de eliminación */}
      {confirmEliminar && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-3 sm:p-4 bg-black/40">
          <div className="bg-white rounded-xl shadow-xl p-5 sm:p-6 max-w-sm w-full max-h-[90vh] overflow-y-auto">
            <h3 className="text-lg font-bold text-gray-900 mb-2">¿Eliminar categoría?</h3>
            <p className="text-sm text-gray-600 mb-1">
              Vas a eliminar <strong>"{confirmEliminar.nombre}"</strong>.
            </p>
            {(confirmEliminar.subcategorias?.length ?? 0) > 0 && (
              <p className="text-sm text-orange-600 mb-1">
                ⚠️ Esta categoría tiene {confirmEliminar.subcategorias!.length} subcategoría{confirmEliminar.subcategorias!.length !== 1 ? 's' : ''}.
              </p>
            )}
            <p className="text-sm text-gray-500 mb-5">Esta acción no se puede deshacer.</p>
            <div className="flex gap-3">
              <button
                onClick={handleEliminar}
                disabled={eliminando}
                className="flex-1 bg-red-600 hover:bg-red-700 text-white text-sm font-medium py-2 px-4 rounded-lg transition-colors disabled:opacity-50"
              >
                {eliminando ? 'Eliminando...' : 'Sí, eliminar'}
              </button>
              <button
                onClick={() => setConfirmEliminar(null)}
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
