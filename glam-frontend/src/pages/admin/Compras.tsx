import { useState, useEffect, type FormEvent } from 'react'
import { Plus, Trash2, PackagePlus, X } from 'lucide-react'
import { getCompras, crearCompra, type CompraResumen } from '../../api/compras.api'
import { getProductos, crearProducto, getCategorias } from '../../api/productos.api'
import type { ProductoListado, Categoria } from '../../types/producto.types'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Modal } from '../../components/ui/Modal'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio, formatearFecha } from '../../helpers/formato.helpers'
import { ImportarCsvCompra, type LineaCsvCompra } from '../../components/admin/ImportarCsvCompra'
import { getProveedores, crearProveedor, type Proveedor } from '../../api/proveedores.api'

// =============================================
// COMPRAS ADMIN PAGE
// Registro de ingresos de mercadería.
// Permite buscar productos existentes o crear
// uno nuevo al vuelo si no existe todavía.
// =============================================

interface ItemFormCompra {
  productoId: number
  nombre: string
  cantidad: number
  precioUnitario: number
}

// Formulario vacío para producto nuevo
const nuevoProductoVacio = {
  nombre: '',
  marca: '',
  categoriaId: 0,
  precioVenta: '',
  costo: '',
  stock: '0',
}

// Aplana el árbol de categorías en lista plana con indentación
function aplanarCategorias(cats: Categoria[], nivel = 0): { id: number; nombre: string; label: string }[] {
  const resultado: { id: number; nombre: string; label: string }[] = []
  for (const c of cats) {
    resultado.push({ id: c.id, nombre: c.nombre, label: '  '.repeat(nivel * 2) + c.nombre })
    if (c.subcategorias?.length) resultado.push(...aplanarCategorias(c.subcategorias, nivel + 1))
  }
  return resultado
}

export function AdminCompras() {
  const [compras, setCompras] = useState<CompraResumen[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [modalAbierto, setModalAbierto] = useState(false)
  const [items, setItems] = useState<ItemFormCompra[]>([])
  const [observaciones, setObservaciones] = useState('')
  // Proveedor de la compra (opcional) + alta rápida
  const [proveedores, setProveedores] = useState<Proveedor[]>([])
  const [proveedorId, setProveedorId] = useState<number | undefined>()
  const [nuevoProveedor, setNuevoProveedor] = useState<string | null>(null)
  const [creandoProveedor, setCreandoProveedor] = useState(false)
  const [busquedaProducto, setBusquedaProducto] = useState('')
  const [resultadosBusqueda, setResultadosBusqueda] = useState<ProductoListado[]>([])
  const [guardando, setGuardando] = useState(false)
  const [errorForm, setErrorForm] = useState('')

  // Creación de producto nuevo al vuelo
  const [mostrarFormNuevo, setMostrarFormNuevo] = useState(false)
  const [formNuevo, setFormNuevo] = useState(nuevoProductoVacio)
  const [categorias, setCategorias] = useState<{ id: number; nombre: string; label: string }[]>([])
  const [creandoProducto, setCreandoProducto] = useState(false)
  const [errorNuevo, setErrorNuevo] = useState('')

  const cargar = () => {
    setCargando(true)
    getCompras()
      .then((data) => setCompras(data.items))
      .catch(() => setError('No se pudo cargar el historial de compras.'))
      .finally(() => setCargando(false))
  }

  useEffect(() => { cargar() }, [])

  // Cargar categorías al abrir el modal
  useEffect(() => {
    if (modalAbierto) {
      getCategorias().then((data) => setCategorias(aplanarCategorias(data)))
      getProveedores().then(setProveedores).catch(() => {})
    }
  }, [modalAbierto])

  // Buscar productos existentes
  useEffect(() => {
    if (!busquedaProducto.trim()) { setResultadosBusqueda([]); return }
    const timer = setTimeout(async () => {
      const data = await getProductos({ busqueda: busquedaProducto, porPagina: 8 })
      setResultadosBusqueda(data.items)
    }, 300)
    return () => clearTimeout(timer)
  }, [busquedaProducto])

  const agregarProducto = (p: ProductoListado) => {
    if (!items.find((i) => i.productoId === p.id)) {
      setItems([...items, {
        productoId: p.id,
        nombre: p.nombre ?? `Producto #${p.id}`,
        cantidad: 1,
        precioUnitario: p.costo ?? 0,
      }])
    }
    setBusquedaProducto('')
    setResultadosBusqueda([])
  }

  // Líneas importadas desde CSV: si el producto ya está en la lista, suma la cantidad y toma el costo del CSV
  const importarLineas = (lineas: LineaCsvCompra[]) => {
    setItems((prev) => {
      const resultado = [...prev]
      for (const l of lineas) {
        const idx = resultado.findIndex((i) => i.productoId === l.producto.id)
        if (idx >= 0) resultado[idx] = { ...resultado[idx], cantidad: resultado[idx].cantidad + l.cantidad, precioUnitario: l.precioUnitario }
        else resultado.push({
          productoId: l.producto.id,
          nombre: l.producto.nombre ?? `Producto #${l.producto.id}`,
          cantidad: l.cantidad,
          precioUnitario: l.precioUnitario,
        })
      }
      return resultado
    })
  }

  const handleCrearProveedor = async () => {
    const nombre = nuevoProveedor?.trim()
    if (!nombre) return
    setCreandoProveedor(true)
    try {
      const p = await crearProveedor({ nombre })
      setProveedores((prev) => prev.some((x) => x.id === p.id)
        ? prev
        : [...prev, p].sort((a, b) => a.nombre.localeCompare(b.nombre)))
      setProveedorId(p.id)
      setNuevoProveedor(null)
    } catch {
      setErrorForm('No se pudo crear el proveedor.')
    } finally {
      setCreandoProveedor(false)
    }
  }

  const actualizarItem = (idx: number, campo: 'cantidad' | 'precioUnitario', valor: number) => {
    setItems(items.map((item, i) => i === idx ? { ...item, [campo]: valor } : item))
  }

  // Abrir formulario de nuevo producto con el nombre ya cargado
  const abrirFormNuevo = () => {
    setFormNuevo({ ...nuevoProductoVacio, nombre: busquedaProducto.trim() })
    setMostrarFormNuevo(true)
    setResultadosBusqueda([])
    setErrorNuevo('')
  }

  const handleCrearProducto = async () => {
    if (!formNuevo.nombre.trim()) { setErrorNuevo('El nombre es obligatorio.'); return }
    if (!formNuevo.categoriaId) { setErrorNuevo('Seleccioná una categoría.'); return }
    if (!formNuevo.precioVenta || Number(formNuevo.precioVenta) <= 0) {
      setErrorNuevo('El precio de venta debe ser mayor a 0.')
      return
    }

    setCreandoProducto(true)
    setErrorNuevo('')
    try {
      const nuevo = await crearProducto({
        nombre: formNuevo.nombre.trim(),
        marca: formNuevo.marca.trim() || undefined,
        categoriaId: formNuevo.categoriaId,
        precioVenta: Number(formNuevo.precioVenta),
        costo: formNuevo.costo ? Number(formNuevo.costo) : undefined,
        stock: Number(formNuevo.stock) || 0,
      })

      // Agregar el producto recién creado a los ítems de la compra
      setItems((prev) => [
        ...prev,
        {
          productoId: nuevo.id,
          nombre: nuevo.nombre ?? formNuevo.nombre,
          cantidad: 1,
          precioUnitario: nuevo.costo ?? 0,
        },
      ])

      // Limpiar y cerrar el mini-formulario
      setFormNuevo(nuevoProductoVacio)
      setMostrarFormNuevo(false)
      setBusquedaProducto('')
    } catch {
      setErrorNuevo('No se pudo crear el producto. Verificá los datos.')
    } finally {
      setCreandoProducto(false)
    }
  }

  const handleGuardar = async (e: FormEvent) => {
    e.preventDefault()
    if (items.length === 0) { setErrorForm('Agregá al menos un producto.'); return }
    setGuardando(true)
    setErrorForm('')
    try {
      await crearCompra({
        proveedorId,
        observaciones: observaciones || undefined,
        detalles: items.map((i) => ({
          productoId: i.productoId,
          cantidad: i.cantidad,
          precioUnitario: i.precioUnitario,
        })),
      })
      setModalAbierto(false)
      setItems([])
      setObservaciones('')
      setProveedorId(undefined)
      setNuevoProveedor(null)
      setMostrarFormNuevo(false)
      cargar()
    } catch {
      setErrorForm('No se pudo registrar la compra.')
    } finally {
      setGuardando(false)
    }
  }

  const totalCompra = items.reduce((acc, i) => acc + i.cantidad * i.precioUnitario, 0)

  if (cargando) return <div className="flex justify-center py-20"><Spinner /></div>

  return (
    <div className="p-4 sm:p-6">
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Compras / Ingresos</h1>
        <Button tamaño="sm" onClick={() => { setModalAbierto(true); setMostrarFormNuevo(false); setItems([]); setProveedorId(undefined); setNuevoProveedor(null) }}>
          <Plus className="w-4 h-4" /> Nuevo ingreso
        </Button>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="card p-0 overflow-x-auto">
        <table className="w-full text-sm min-w-[640px]">
          <thead className="bg-gray-50 border-b border-gray-100">
            <tr>
              <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">ID</th>
              <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Fecha</th>
              <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Proveedor</th>
              <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Productos</th>
              <th className="text-left px-4 py-3 text-xs font-medium text-gray-500 uppercase">Total</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {compras.map((c) => (
              <tr key={c.id} className="hover:bg-gray-50">
                <td className="px-4 py-3 text-gray-700">#{c.id}</td>
                <td className="px-4 py-3 text-gray-500">{formatearFecha(c.fechaCompra)}</td>
                <td className="px-4 py-3 text-gray-600">
                  {c.proveedorNombre ?? <span className="italic text-gray-400">Sin proveedor</span>}
                </td>
                <td className="px-4 py-3 text-gray-600">{c.cantidadProductos}</td>
                <td className="px-4 py-3 font-semibold text-glam-700">{formatearPrecio(c.total)}</td>
              </tr>
            ))}
            {compras.length === 0 && (
              <tr><td colSpan={5} className="px-4 py-10 text-center text-gray-400">Sin registros.</td></tr>
            )}
          </tbody>
        </table>
      </div>

      <Modal
        abierto={modalAbierto}
        onCerrar={() => { setModalAbierto(false); setMostrarFormNuevo(false) }}
        titulo="Nuevo ingreso de mercadería"
        tamaño="xl"
      >
        <form onSubmit={handleGuardar} className="flex flex-col gap-4">
          {errorForm && <AlertaMensaje tipo="error">{errorForm}</AlertaMensaje>}

          {/* Proveedor de la compra */}
          <div>
            <label className="block text-sm font-medium text-gray-700 mb-1">Proveedor</label>
            {nuevoProveedor === null ? (
              <div className="flex gap-2">
                <select value={proveedorId ?? ''} className="input flex-1 text-sm"
                  onChange={(e) => setProveedorId(e.target.value ? Number(e.target.value) : undefined)}>
                  <option value="">Sin proveedor</option>
                  {proveedores.map((p) => <option key={p.id} value={p.id}>{p.nombre}</option>)}
                </select>
                <Button type="button" variante="secondary" tamaño="sm" onClick={() => setNuevoProveedor('')}>
                  <Plus className="w-4 h-4" /> Nuevo
                </Button>
              </div>
            ) : (
              <div className="flex gap-2">
                <input autoFocus value={nuevoProveedor} placeholder="Nombre del proveedor" className="input flex-1 text-sm"
                  onChange={(e) => setNuevoProveedor(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter') { e.preventDefault(); handleCrearProveedor() }
                    if (e.key === 'Escape') setNuevoProveedor(null)
                  }} />
                <Button type="button" tamaño="sm" onClick={handleCrearProveedor} cargando={creandoProveedor}
                  disabled={!nuevoProveedor.trim()}>Crear</Button>
                <Button type="button" variante="ghost" tamaño="sm" onClick={() => setNuevoProveedor(null)}>Cancelar</Button>
              </div>
            )}
          </div>

          {!mostrarFormNuevo && <ImportarCsvCompra onImportar={importarLineas} />}

          {/* Buscador de productos existentes */}
          {!mostrarFormNuevo && (
            <div className="relative">
              <Input
                label="Agregar producto"
                name="busqueda"
                value={busquedaProducto}
                onChange={(e) => setBusquedaProducto(e.target.value)}
                placeholder="Buscar por nombre o código..."
              />
              {(resultadosBusqueda.length > 0 || busquedaProducto.trim().length > 1) && (
                <div className="absolute top-full left-0 right-0 bg-white border border-gray-100 rounded-lg shadow-lg z-10">
                  {resultadosBusqueda.map((p) => (
                    <button key={p.id} type="button" onClick={() => agregarProducto(p)}
                      className="w-full text-left px-3 py-2 text-sm hover:bg-glam-50 border-b last:border-0">
                      <span className="font-medium">{p.nombre}</span>
                      {p.marca && <span className="text-gray-400 ml-2 text-xs">{p.marca}</span>}
                    </button>
                  ))}
                  {/* Opción para crear producto nuevo */}
                  <button
                    type="button"
                    onClick={abrirFormNuevo}
                    className="w-full text-left px-3 py-2.5 text-sm text-glam-600 hover:bg-glam-50 flex items-center gap-2 font-medium border-t border-glam-100 bg-glam-50/50"
                  >
                    <PackagePlus className="w-4 h-4" />
                    Crear producto nuevo: "<span className="italic">{busquedaProducto.trim()}</span>"
                  </button>
                </div>
              )}
            </div>
          )}

          {/* Mini-formulario para crear producto nuevo al vuelo */}
          {mostrarFormNuevo && (
            <div className="border border-glam-200 rounded-xl p-4 bg-glam-50/40">
              <div className="flex items-center justify-between mb-3">
                <p className="text-sm font-semibold text-glam-700 flex items-center gap-2">
                  <PackagePlus className="w-4 h-4" /> Nuevo producto
                </p>
                <button
                  type="button"
                  onClick={() => { setMostrarFormNuevo(false); setErrorNuevo('') }}
                  className="text-gray-400 hover:text-gray-600"
                >
                  <X className="w-4 h-4" />
                </button>
              </div>

              {errorNuevo && <AlertaMensaje tipo="error" className="mb-3 text-xs">{errorNuevo}</AlertaMensaje>}

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 mb-3">
                <Input
                  label="Nombre *"
                  name="nombreNuevo"
                  value={formNuevo.nombre}
                  onChange={(e) => setFormNuevo({ ...formNuevo, nombre: e.target.value })}
                  placeholder="Nombre del producto"
                />
                <Input
                  label="Marca"
                  name="marcaNuevo"
                  value={formNuevo.marca}
                  onChange={(e) => setFormNuevo({ ...formNuevo, marca: e.target.value })}
                  placeholder="Opcional"
                />
              </div>

              <div className="mb-3">
                <label className="block text-xs font-medium text-gray-600 mb-1">Categoría *</label>
                <select
                  value={formNuevo.categoriaId}
                  onChange={(e) => setFormNuevo({ ...formNuevo, categoriaId: Number(e.target.value) })}
                  className="input w-full text-sm"
                >
                  <option value={0}>Seleccioná una categoría...</option>
                  {categorias.map((c) => (
                    <option key={c.id} value={c.id}>{c.label}</option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3 mb-4">
                <Input
                  label="Precio venta *"
                  name="precioVentaNuevo"
                  type="number"
                  min="0"
                  value={formNuevo.precioVenta}
                  onChange={(e) => setFormNuevo({ ...formNuevo, precioVenta: e.target.value })}
                  placeholder="0"
                />
                <Input
                  label="Costo"
                  name="costoNuevo"
                  type="number"
                  min="0"
                  value={formNuevo.costo}
                  onChange={(e) => setFormNuevo({ ...formNuevo, costo: e.target.value })}
                  placeholder="0"
                />
                <Input
                  label="Stock inicial"
                  name="stockNuevo"
                  type="number"
                  min="0"
                  value={formNuevo.stock}
                  onChange={(e) => setFormNuevo({ ...formNuevo, stock: e.target.value })}
                  placeholder="0"
                />
              </div>

              <Button
                type="button"
                tamaño="sm"
                onClick={handleCrearProducto}
                cargando={creandoProducto}
                className="w-full"
              >
                <PackagePlus className="w-4 h-4" /> Crear y agregar a la compra
              </Button>
            </div>
          )}

          {/* Tabla de ítems */}
          {items.length > 0 && (
            <div className="border border-gray-100 rounded-lg overflow-hidden">
              <div className="grid grid-cols-[1fr_64px_96px_28px] sm:grid-cols-[1fr_80px_120px_32px] gap-2 px-3 py-1.5 bg-gray-50 text-xs text-gray-400 font-medium uppercase">
                <span>Producto</span><span className="text-center">Cantidad</span><span>Costo unit.</span><span />
              </div>
              {items.map((item, idx) => (
                <div key={item.productoId} className="grid grid-cols-[1fr_64px_96px_28px] sm:grid-cols-[1fr_80px_120px_32px] gap-2 items-center px-3 py-2 border-t border-gray-50">
                  <span className="text-sm text-gray-700 truncate">{item.nombre}</span>
                  <input
                    type="number" min={1} value={item.cantidad}
                    onChange={(e) => actualizarItem(idx, 'cantidad', Number(e.target.value))}
                    className="input text-center text-sm"
                  />
                  <input
                    type="number" min={0} value={item.precioUnitario}
                    onChange={(e) => actualizarItem(idx, 'precioUnitario', Number(e.target.value))}
                    className="input text-sm"
                    placeholder="Costo unit."
                  />
                  <button type="button" onClick={() => setItems(items.filter((_, i) => i !== idx))}
                    className="text-gray-300 hover:text-red-500">
                    <Trash2 className="w-4 h-4" />
                  </button>
                </div>
              ))}
              <div className="px-3 py-2 bg-gray-50 flex justify-end border-t border-gray-100">
                <span className="text-sm font-bold text-gray-700">Total: {formatearPrecio(totalCompra)}</span>
              </div>
            </div>
          )}

          <Input
            label="Observaciones"
            name="observaciones"
            value={observaciones}
            onChange={(e) => setObservaciones(e.target.value)}
            placeholder="Opcional..."
          />

          <div className="flex gap-2 justify-end">
            <Button variante="secondary" type="button" onClick={() => { setModalAbierto(false); setMostrarFormNuevo(false) }}>
              Cancelar
            </Button>
            <Button type="submit" cargando={guardando}>Registrar ingreso</Button>
          </div>
        </form>
      </Modal>
    </div>
  )
}
