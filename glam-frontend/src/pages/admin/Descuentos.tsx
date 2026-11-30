import { useState, useEffect } from 'react'
import { useConfirmacion } from '../../hooks/useConfirmacion'
import { Plus, Pencil, Trash2, Tag, CreditCard, Users, LayoutGrid, Globe } from 'lucide-react'
import {
  getDescuentosPaginados, crearDescuento, actualizarDescuento, eliminarDescuento,
  getCupones, crearCupon, eliminarCupon,
  type CrearCuponRequest,
} from '../../api/descuentos.api'
import { getCategorias } from '../../api/productos.api'
import { getMetodosPago } from '../../api/ventas.api'
import type { Descuento, Cupon, CrearDescuentoRequest } from '../../types/descuento.types'
import { TIPOS_DESCUENTO, TIPOS_USUARIO } from '../../types/descuento.types'
import type { Categoria } from '../../types/producto.types'
import type { MetodoPago } from '../../types/venta.types'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Modal } from '../../components/ui/Modal'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Paginacion } from '../../components/ui/Paginacion'
import { formatearFecha } from '../../helpers/formato.helpers'

// =============================================
// DESCUENTOS ADMIN PAGE
// Gestión de descuentos automáticos y cupones.
//
// Regla de negocio: se aplica el MAYOR descuento (no se acumulan).
// Los cupones son la excepción: se suman por encima del descuento principal.
// =============================================

/** Aplana árbol de categorías en lista plana */
function aplanarCategorias(cats: Categoria[], nivel = 0): Array<{ id: number; nombre: string; nivel: number }> {
  const resultado: Array<{ id: number; nombre: string; nivel: number }> = []
  for (const c of cats) {
    resultado.push({ id: c.id, nombre: c.nombre, nivel })
    if (c.subcategorias?.length) resultado.push(...aplanarCategorias(c.subcategorias, nivel + 1))
  }
  return resultado
}

const FORM_VACIO: CrearDescuentoRequest = {
  descripcion: '',
  porcentaje: 0,
  tipoDescuentoId: 1,
  categoriaId: undefined,
  tipoUsuarioId: undefined,
  metodoPagoId: undefined,
  fechaFin: undefined,
}

const CUPON_VACIO: CrearCuponRequest = {
  codigo: '',
  porcentaje: 0,
  usoMaximo: undefined,
  fechaFin: undefined,
}

// Ícono por tipo de descuento
const IconoTipo = ({ tipo }: { tipo: number }) => {
  if (tipo === 1) return <Globe className="w-3.5 h-3.5" />
  if (tipo === 2) return <LayoutGrid className="w-3.5 h-3.5" />
  if (tipo === 3) return <Users className="w-3.5 h-3.5" />
  if (tipo === 5) return <CreditCard className="w-3.5 h-3.5" />
  return <Tag className="w-3.5 h-3.5" />
}

/** Descuentos por página en la tabla del admin */
const LIMITE_POR_PAGINA = 10

export function AdminDescuentos() {
  const { confirmar, modalConfirmacion } = useConfirmacion()
  const [descuentos, setDescuentos] = useState<Descuento[]>([])
  const [pagina, setPagina] = useState(1)
  const [totalPaginas, setTotalPaginas] = useState(1)
  const [totalDescuentos, setTotalDescuentos] = useState(0)
  const [cupones, setCupones] = useState<Cupon[]>([])
  const [categorias, setCategorias] = useState<Array<{ id: number; nombre: string; nivel: number }>>([])
  const [metodosPago, setMetodosPago] = useState<MetodoPago[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  // Modal descuento
  const [modalDescuento, setModalDescuento] = useState(false)
  const [formDesc, setFormDesc] = useState<CrearDescuentoRequest>(FORM_VACIO)
  const [fechaFinDesc, setFechaFinDesc] = useState('')
  // Descuento que se está editando (null = creando uno nuevo)
  const [editandoDesc, setEditandoDesc] = useState<Descuento | null>(null)

  // Modal cupón
  const [modalCupon, setModalCupon] = useState(false)
  const [formCupon, setFormCupon] = useState<CrearCuponRequest & { usoMaximoStr: string }>({
    ...CUPON_VACIO, usoMaximoStr: ''
  })

  const [guardando, setGuardando] = useState(false)

  const cargar = async (paginaPedida = pagina) => {
    setCargando(true)
    try {
      const [d, c] = await Promise.all([getDescuentosPaginados(paginaPedida, LIMITE_POR_PAGINA), getCupones()])
      // Si la página quedó vacía (por ejemplo, tras eliminar el último descuento), volver a la anterior
      if (d.items.length === 0 && paginaPedida > 1) {
        setPagina(paginaPedida - 1)
        return
      }
      setDescuentos(d.items)
      setTotalPaginas(d.totalPaginas)
      setTotalDescuentos(d.totalItems)
      setCupones(c)
    } catch {
      setError('No se pudo cargar la información.')
    } finally {
      setCargando(false)
    }
  }

  // Recargar la lista cada vez que cambia la página
  useEffect(() => { cargar(pagina) }, [pagina])

  useEffect(() => {
    // Cargar opciones para los selectores del modal
    getCategorias().then((cats) => setCategorias(aplanarCategorias(cats)))
    getMetodosPago().then(setMetodosPago)
  }, [])

  // Cuando cambia el tipo de descuento, limpia los campos de relación
  const handleCambiarTipo = (tipoId: number) => {
    setFormDesc((f) => ({
      ...f,
      tipoDescuentoId: tipoId,
      categoriaId: undefined,
      tipoUsuarioId: undefined,
      metodoPagoId: undefined,
    }))
  }

  const abrirNuevoDesc = () => {
    setEditandoDesc(null)
    setFormDesc(FORM_VACIO)
    setFechaFinDesc('')
    setModalDescuento(true)
  }

  const abrirEditarDesc = (d: Descuento) => {
    setEditandoDesc(d)
    setFormDesc({
      descripcion: d.descripcion,
      porcentaje: d.porcentaje,
      tipoDescuentoId: d.tipoDescuentoId,
      categoriaId: d.categoriaId,
      tipoUsuarioId: d.tipoUsuarioId,
      metodoPagoId: d.metodoPagoId,
      fechaInicio: d.fechaInicio,
    })
    // El input date espera "AAAA-MM-DD"
    setFechaFinDesc(d.fechaFin ? d.fechaFin.slice(0, 10) : '')
    setError('')
    setModalDescuento(true)
  }

  const cerrarModalDesc = () => {
    setModalDescuento(false)
    setEditandoDesc(null)
  }

  const handleGuardarDesc = async () => {
    if (!formDesc.descripcion || formDesc.porcentaje <= 0) {
      setError('Completá descripción y porcentaje.')
      return
    }
    if (formDesc.descripcion.trim().length < 3) {
      setError('La descripción debe tener al menos 3 caracteres.')
      return
    }
    if (formDesc.porcentaje > 100) {
      setError('El porcentaje no puede ser mayor a 100.')
      return
    }
    // Validar que se haya seleccionado el campo requerido por tipo
    if (formDesc.tipoDescuentoId === 2 && !formDesc.categoriaId) {
      setError('Seleccioná una categoría.')
      return
    }
    if (formDesc.tipoDescuentoId === 3 && !formDesc.tipoUsuarioId) {
      setError('Seleccioná un tipo de cliente.')
      return
    }
    if (formDesc.tipoDescuentoId === 5 && !formDesc.metodoPagoId) {
      setError('Seleccioná un método de pago.')
      return
    }

    setGuardando(true)
    setError('')
    try {
      const datos = { ...formDesc, fechaFin: fechaFinDesc || undefined }
      if (editandoDesc) await actualizarDescuento(editandoDesc.id, datos)
      else await crearDescuento(datos)
      cerrarModalDesc()
      setFormDesc(FORM_VACIO)
      setFechaFinDesc('')
      await cargar()
    } catch {
      setError(editandoDesc ? 'No se pudo modificar el descuento.' : 'No se pudo crear el descuento.')
    } finally {
      setGuardando(false)
    }
  }

  const handleEliminarDesc = async (id: number) => {
    const ok = await confirmar({
      titulo: 'Eliminar descuento',
      mensaje: '¿Eliminar este descuento? Esta acción no se puede deshacer.',
    })
    if (!ok) return
    try {
      await eliminarDescuento(id)
      await cargar()
    } catch {
      setError('No se pudo eliminar el descuento.')
    }
  }

  const handleCrearCupon = async () => {
    if (!formCupon.codigo || formCupon.porcentaje <= 0) {
      setError('Completá código y porcentaje.')
      return
    }
    if (formCupon.codigo.trim().length < 3) {
      setError('El código del cupón debe tener al menos 3 caracteres.')
      return
    }
    if (formCupon.porcentaje > 100) {
      setError('El porcentaje no puede ser mayor a 100.')
      return
    }
    if (formCupon.usoMaximoStr && (!Number.isInteger(Number(formCupon.usoMaximoStr)) || Number(formCupon.usoMaximoStr) < 1)) {
      setError('El uso máximo debe ser un número entero mayor a 0.')
      return
    }
    setGuardando(true)
    setError('')
    try {
      await crearCupon({
        codigo: formCupon.codigo.toUpperCase().trim(),
        porcentaje: formCupon.porcentaje,
        usoMaximo: formCupon.usoMaximoStr ? Number(formCupon.usoMaximoStr) : undefined,
        fechaFin: formCupon.fechaFin || undefined,
      })
      setModalCupon(false)
      setFormCupon({ ...CUPON_VACIO, usoMaximoStr: '' })
      await cargar()
    } catch {
      setError('No se pudo crear el cupón. El código puede estar en uso.')
    } finally {
      setGuardando(false)
    }
  }

  const handleEliminarCupon = async (id: number) => {
    const ok = await confirmar({
      titulo: 'Eliminar cupón',
      mensaje: '¿Eliminar este cupón? Esta acción no se puede deshacer.',
    })
    if (!ok) return
    try {
      await eliminarCupon(id)
      setCupones((prev) => prev.filter((c) => c.id !== id))
    } catch {
      setError('No se pudo eliminar el cupón.')
    }
  }

  const tipoNombre = (d: Descuento) => {
    if (d.tipoDescuentoId === 1) return 'Global'
    if (d.tipoDescuentoId === 2) return d.categoria ?? 'Por categoría'
    if (d.tipoDescuentoId === 3) return d.tipoUsuario ?? 'Por tipo cliente'
    if (d.tipoDescuentoId === 5) return d.metodoPago ?? 'Por método de pago'
    return d.tipoDescuento
  }

  const colorBadge = (tipo: number) => {
    if (tipo === 1) return 'bg-blue-50 text-blue-700 border-blue-100'
    if (tipo === 2) return 'bg-purple-50 text-purple-700 border-purple-100'
    if (tipo === 3) return 'bg-amber-50 text-amber-700 border-amber-100'
    if (tipo === 5) return 'bg-green-50 text-green-700 border-green-100'
    return 'bg-gray-50 text-gray-600 border-gray-100'
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner /></div>

  return (
    <div className="p-4 sm:p-6 max-w-5xl">
      <h1 className="text-xl sm:text-2xl font-bold text-gray-900 mb-2">Descuentos y cupones</h1>
      <p className="text-sm text-gray-500 mb-6">
        Regla: se aplica el <strong>mayor descuento</strong> disponible (no se acumulan). Los cupones suman por encima.
      </p>

      {error && (
        <AlertaMensaje tipo="error" className="mb-4">
          {error}
        </AlertaMensaje>
      )}

      {/* ── DESCUENTOS AUTOMÁTICOS ── */}
      <div className="mb-8">
        <div className="flex items-center justify-between mb-3">
          <div>
            <h2 className="text-lg font-semibold text-gray-800">Descuentos automáticos</h2>
            <p className="text-xs text-gray-400">Se aplican solos al detectar el contexto de la compra</p>
          </div>
          <Button tamaño="sm" onClick={abrirNuevoDesc}>
            <Plus className="w-4 h-4" /> Nuevo descuento
          </Button>
        </div>

        <div className="card p-0 overflow-x-auto">
          <table className="w-full text-sm min-w-[640px]">
            <thead className="bg-gray-50 border-b border-gray-100">
              <tr>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Descripción</th>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Aplica a</th>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Descuento</th>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Vence</th>
                <th className="w-20 px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {descuentos.map((d) => (
                <tr key={d.id} className="hover:bg-gray-50">
                  <td className="px-4 py-3 text-gray-800 font-medium">{d.descripcion}</td>
                  <td className="px-4 py-3">
                    <span className={`inline-flex items-center gap-1 px-2 py-1 rounded-full text-xs border ${colorBadge(d.tipoDescuentoId)}`}>
                      <IconoTipo tipo={d.tipoDescuentoId} />
                      {tipoNombre(d)}
                    </span>
                  </td>
                  <td className="px-4 py-3 font-bold text-glam-600 text-base">{d.porcentaje}%</td>
                  <td className="px-4 py-3 text-gray-400 text-xs">
                    {d.fechaFin ? formatearFecha(d.fechaFin) : <span className="text-green-500">Sin vencimiento</span>}
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <button
                        onClick={() => abrirEditarDesc(d)}
                        className="text-gray-300 hover:text-blue-600 transition-colors"
                        title="Editar"
                      >
                        <Pencil className="w-4 h-4" />
                      </button>
                      <button
                        onClick={() => handleEliminarDesc(d.id)}
                        className="text-gray-300 hover:text-red-500 transition-colors"
                        title="Eliminar"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {descuentos.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-10 text-center text-gray-400">
                    No hay descuentos configurados. Creá uno para que se aplique automáticamente.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        <Paginacion
          pagina={pagina}
          totalPaginas={totalPaginas}
          totalItems={totalDescuentos}
          onCambiar={setPagina}
          className="mt-3"
        />
      </div>

      {/* ── CUPONES ── */}
      <div>
        <div className="flex items-center justify-between mb-3">
          <div>
            <h2 className="text-lg font-semibold text-gray-800">Cupones</h2>
            <p className="text-xs text-gray-400">El cliente ingresa el código al comprar — se suma al descuento automático</p>
          </div>
          <Button tamaño="sm" onClick={() => { setFormCupon({ ...CUPON_VACIO, usoMaximoStr: '' }); setModalCupon(true) }}>
            <Plus className="w-4 h-4" /> Nuevo cupón
          </Button>
        </div>

        <div className="card p-0 overflow-x-auto">
          <table className="w-full text-sm min-w-[640px]">
            <thead className="bg-gray-50 border-b border-gray-100">
              <tr>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Código</th>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Descuento</th>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Usos</th>
                <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Vence</th>
                <th className="w-10 px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {cupones.map((c) => {
                const agotado = c.usoMaximo != null && c.usoActual >= c.usoMaximo
                return (
                  <tr key={c.id} className={`hover:bg-gray-50 ${agotado ? 'opacity-50' : ''}`}>
                    <td className="px-4 py-3">
                      <span className="font-mono font-bold text-glam-700 text-base tracking-wider">{c.codigo}</span>
                      {agotado && <span className="ml-2 text-xs text-gray-400">(agotado)</span>}
                      {!c.activo && !agotado && <span className="ml-2 text-xs text-red-400">(inactivo)</span>}
                    </td>
                    <td className="px-4 py-3 font-bold text-glam-600">{c.porcentaje}%</td>
                    <td className="px-4 py-3 text-gray-500">
                      <span className={c.usoActual > 0 ? 'text-gray-700 font-medium' : ''}>
                        {c.usoActual}
                      </span>
                      {c.usoMaximo ? (
                        <span className="text-gray-400"> / {c.usoMaximo}</span>
                      ) : (
                        <span className="text-gray-300"> / ilimitado</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-gray-400 text-xs">
                      {c.fechaFin ? formatearFecha(c.fechaFin) : <span className="text-green-500">Sin vencimiento</span>}
                    </td>
                    <td className="px-4 py-3">
                      <button
                        onClick={() => handleEliminarCupon(c.id)}
                        className="text-gray-300 hover:text-red-500 transition-colors"
                        title="Eliminar"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </td>
                  </tr>
                )
              })}
              {cupones.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-10 text-center text-gray-400">
                    No hay cupones. Creá uno para distribuirlo a tus clientes.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* ── MODAL NUEVO / EDITAR DESCUENTO ── */}
      <Modal
        abierto={modalDescuento}
        onCerrar={cerrarModalDesc}
        titulo={editandoDesc ? 'Editar descuento' : 'Nuevo descuento automático'}
      >
        <div className="flex flex-col gap-4">
          <Input
            label="Descripción"
            name="desc"
            value={formDesc.descripcion}
            onChange={(e) => setFormDesc({ ...formDesc, descripcion: e.target.value })}
            placeholder="Ej: Descuento efectivo, Promo mayoristas..."
            required
          />

          <Input
            label="Porcentaje de descuento (%)"
            type="number"
            name="pct"
            value={formDesc.porcentaje}
            onChange={(e) => setFormDesc({ ...formDesc, porcentaje: Number(e.target.value) })}
            min={1}
            max={100}
            required
          />

          {/* Tipo de descuento */}
          <div>
            <label className="text-sm font-medium text-gray-700 block mb-1">Tipo</label>
            <div className="grid grid-cols-2 gap-2">
              {TIPOS_DESCUENTO.map((t) => (
                <button
                  key={t.id}
                  type="button"
                  onClick={() => handleCambiarTipo(t.id)}
                  className={`text-left px-3 py-2.5 rounded-lg border text-sm transition-colors ${
                    formDesc.tipoDescuentoId === t.id
                      ? 'border-glam-400 bg-glam-50 text-glam-700 font-medium'
                      : 'border-gray-200 text-gray-600 hover:border-gray-300'
                  }`}
                >
                  <IconoTipo tipo={t.id} />
                  <span className="block mt-0.5 text-xs leading-tight">{t.nombre}</span>
                </button>
              ))}
            </div>
          </div>

          {/* Selector dinámico según tipo */}
          {formDesc.tipoDescuentoId === 2 && (
            <div>
              <label className="text-sm font-medium text-gray-700 block mb-1">Categoría</label>
              <select
                className="input w-full"
                value={formDesc.categoriaId ?? ''}
                onChange={(e) => setFormDesc({ ...formDesc, categoriaId: Number(e.target.value) || undefined })}
              >
                <option value="">— Seleccioná una categoría —</option>
                {categorias.map((c) => (
                  <option key={c.id} value={c.id}>
                    {'·'.repeat(c.nivel)} {c.nombre}
                  </option>
                ))}
              </select>
            </div>
          )}

          {formDesc.tipoDescuentoId === 3 && (
            <div>
              <label className="text-sm font-medium text-gray-700 block mb-1">Tipo de cliente</label>
              <div className="flex flex-col gap-1.5">
                {TIPOS_USUARIO.map((t) => (
                  <label key={t.id} className="flex items-center gap-2 cursor-pointer">
                    <input
                      type="radio"
                      name="tipoUsuario"
                      value={t.id}
                      checked={formDesc.tipoUsuarioId === t.id}
                      onChange={() => setFormDesc({ ...formDesc, tipoUsuarioId: t.id })}
                    />
                    <span className="text-sm text-gray-700">{t.nombre}</span>
                  </label>
                ))}
              </div>
            </div>
          )}

          {formDesc.tipoDescuentoId === 5 && (
            <div>
              <label className="text-sm font-medium text-gray-700 block mb-1">Método de pago</label>
              <div className="flex flex-col gap-1.5">
                {metodosPago.map((mp) => (
                  <label key={mp.id} className="flex items-center gap-2 cursor-pointer">
                    <input
                      type="radio"
                      name="metodoPago"
                      value={mp.id}
                      checked={formDesc.metodoPagoId === mp.id}
                      onChange={() => setFormDesc({ ...formDesc, metodoPagoId: mp.id })}
                    />
                    <span className="text-sm text-gray-700">{mp.descripcion}</span>
                  </label>
                ))}
              </div>
            </div>
          )}

          <Input
            label="Fecha de vencimiento (opcional)"
            type="date"
            name="fechaFin"
            value={fechaFinDesc}
            onChange={(e) => setFechaFinDesc(e.target.value)}
            helper="Dejar vacío para que no venza nunca"
          />

          <div className="flex gap-2 justify-end pt-1">
            <Button variante="secondary" onClick={cerrarModalDesc}>Cancelar</Button>
            <Button onClick={handleGuardarDesc} cargando={guardando}>
              {editandoDesc ? 'Guardar cambios' : 'Crear descuento'}
            </Button>
          </div>
        </div>
      </Modal>

      {/* ── MODAL NUEVO CUPÓN ── */}
      <Modal abierto={modalCupon} onCerrar={() => setModalCupon(false)} titulo="Nuevo cupón de descuento">
        <div className="flex flex-col gap-4">
          <Input
            label="Código del cupón"
            name="cod"
            value={formCupon.codigo}
            onChange={(e) => setFormCupon({ ...formCupon, codigo: e.target.value.toUpperCase().replace(/\s/g, '') })}
            placeholder="EJ: PROMO20"
          />
          <Input
            label="Porcentaje (%)"
            type="number"
            name="pct"
            value={formCupon.porcentaje}
            onChange={(e) => setFormCupon({ ...formCupon, porcentaje: Number(e.target.value) })}
            min={1}
            max={100}
          />
          <Input
            label="Cantidad máxima de usos"
            type="number"
            name="usos"
            value={formCupon.usoMaximoStr}
            onChange={(e) => setFormCupon({ ...formCupon, usoMaximoStr: e.target.value })}
            helper="Dejar vacío para usos ilimitados"
            placeholder="Ej: 100"
          />
          <Input
            label="Fecha de vencimiento (opcional)"
            type="date"
            name="fechaFin"
            value={formCupon.fechaFin ?? ''}
            onChange={(e) => setFormCupon({ ...formCupon, fechaFin: e.target.value })}
          />
          <div className="flex gap-2 justify-end pt-1">
            <Button variante="secondary" onClick={() => setModalCupon(false)}>Cancelar</Button>
            <Button onClick={handleCrearCupon} cargando={guardando}>Crear cupón</Button>
          </div>
        </div>
      </Modal>

      {/* Modal de confirmación de eliminación */}
      {modalConfirmacion}
    </div>
  )
}
