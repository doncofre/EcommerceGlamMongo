import { useState, useEffect, useCallback, useRef, type FormEvent } from 'react'
import { validarNumero } from '../../helpers/validacion.helpers'
import { useConfirmacion } from '../../hooks/useConfirmacion'
import { Plus, Edit, Trash2, Search, ImageOff, Upload, Copy, ScanBarcode, Camera } from 'lucide-react'
import {
  getProductos,
  getProducto,
  crearProducto,
  actualizarProducto,
  eliminarProducto,
  getCategorias,
  subirImagen,
  type FiltrosProducto,
} from '../../api/productos.api'
import type { ProductoListado, Producto, Categoria, CrearProductoRequest } from '../../types/producto.types'
import { Button } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Modal } from '../../components/ui/Modal'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'
import { StockEditable } from '../../components/admin/StockEditable'

// =============================================
// PRODUCTOS ADMIN PAGE
// Gestión completa de productos (CRUD) con subida de imágenes.
// =============================================

/** Aplana el árbol de categorías en lista plana con nivel de profundidad */
function aplanarCategorias(cats: Categoria[], nivel = 0): Array<{ id: number; nombre: string; nivel: number }> {
  const resultado: Array<{ id: number; nombre: string; nivel: number }> = []
  for (const c of cats) {
    resultado.push({ id: c.id, nombre: c.nombre, nivel })
    if (c.subcategorias?.length) {
      resultado.push(...aplanarCategorias(c.subcategorias, nivel + 1))
    }
  }
  return resultado
}

const formVacio: CrearProductoRequest = {
  categoriaId: 0,
  nombre: '',
  marca: '',
  codigoBarra: '',
  variante: '',
  descripcion: '',
  imagenUrl: '',
  costo: 0,
  precioVenta: 0,
  stock: 0,
}

// Código de barras completo: solo dígitos, 8 o más (EAN-8, EAN-13, 15…)
const esCodigoBarra = (t: string) => /^\d{8,}$/.test(t)

type ModoModal = 'crear' | 'editar' | 'duplicar'

export function AdminProductos() {
  const { confirmar, modalConfirmacion } = useConfirmacion()
  const [productos, setProductos] = useState<ProductoListado[]>([])
  const [categorias, setCategorias] = useState<Categoria[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [busqueda, setBusqueda] = useState('')

  // Modal de crear/editar
  const [modalAbierto, setModalAbierto] = useState(false)
  const [productoEditando, setProductoEditando] = useState<ProductoListado | null>(null)
  const [modo, setModo] = useState<ModoModal>('crear')

  // Duplicar: producto de origen + buscador para elegirlo escaneando su código
  const [origen, setOrigen] = useState<Producto | null>(null)
  const [busquedaOrigen, setBusquedaOrigen] = useState('')
  const [resultadosOrigen, setResultadosOrigen] = useState<ProductoListado[]>([])
  const [buscandoOrigen, setBuscandoOrigen] = useState(false)
  const busquedaOrigenRef = useRef('')
  busquedaOrigenRef.current = busquedaOrigen
  const inputOrigenRef = useRef<HTMLInputElement>(null)
  const inputCodigoRef = useRef<HTMLInputElement>(null)
  const [form, setForm] = useState<CrearProductoRequest>(formVacio)
  const [guardando, setGuardando] = useState(false)
  const [errorForm, setErrorForm] = useState('')

  // Imagen
  const inputImagenRef = useRef<HTMLInputElement>(null)
  const inputCamaraRef = useRef<HTMLInputElement>(null)
  const [subiendoImagen, setSubiendoImagen] = useState(false)
  const [previewImagen, setPreviewImagen] = useState<string>('')

  const cargar = useCallback(async () => {
    setCargando(true)
    const filtros: FiltrosProducto = { busqueda: busqueda || undefined, porPagina: 100 }
    try {
      const data = await getProductos(filtros)
      setProductos(data.items)
    } catch {
      setError('No se pudieron cargar los productos.')
    } finally {
      setCargando(false)
    }
  }, [busqueda])

  useEffect(() => {
    getCategorias().then(setCategorias)
  }, [])

  useEffect(() => {
    const timer = setTimeout(cargar, 300)
    return () => clearTimeout(timer)
  }, [cargar])

  const abrirCrear = () => {
    setModo('crear')
    setOrigen(null)
    setProductoEditando(null)
    setForm(formVacio)
    setPreviewImagen('')
    setErrorForm('')
    setModalAbierto(true)
  }

  const abrirEditar = (producto: ProductoListado) => {
    setModo('editar')
    setOrigen(null)
    setProductoEditando(producto)
    // El listado no trae el proveedor: se completa con el detalle para no borrarlo al guardar
    getProducto(producto.id)
      .then((d) => setForm((f) => ({ ...f, proveedorId: d.proveedorId, descuento: d.descuento })))
      .catch(() => {})
    setForm({
      categoriaId: producto.categoriaId,
      nombre: producto.nombre,
      marca: producto.marca ?? '',
      codigoBarra: producto.codigoBarra ?? '',
      variante: producto.variante ?? '',
      descripcion: producto.descripcion ?? '',
      imagenUrl: producto.imagenUrl ?? '',
      costo: producto.costo ?? 0,
      precioVenta: producto.precioVenta,
      descuento: producto.descuento,
      stock: producto.stock,
    })
    setPreviewImagen(producto.imagenUrl ?? '')
    setErrorForm('')
    setModalAbierto(true)
  }

  // ---------- DUPLICAR ----------

  // Copia todos los datos del original al formulario (no guarda nada).
  // El código de barras queda vacío para escanear el del producto nuevo; el stock arranca en 0.
  const cargarOrigen = async (id: number) => {
    setBuscandoOrigen(true)
    setErrorForm('')
    try {
      const d = await getProducto(id)
      setOrigen(d)
      setForm({
        categoriaId: d.categoriaId,
        proveedorId: d.proveedorId,
        nombre: d.nombre ?? '',
        marca: d.marca ?? '',
        codigoBarra: '',
        variante: '',
        descripcion: d.descripcion ?? '',
        imagenUrl: d.imagenUrl ?? '',
        costo: d.costo ?? 0,
        precioVenta: d.precioVenta,
        descuento: d.descuento,
        stock: 0,
      })
      setPreviewImagen(d.imagenUrl ?? '')
      setBusquedaOrigen('')
      setResultadosOrigen([])
      setTimeout(() => inputCodigoRef.current?.focus(), 0)
    } catch {
      setErrorForm('No se pudo cargar el producto a copiar.')
    } finally {
      setBuscandoOrigen(false)
    }
  }

  const abrirDuplicar = (producto?: ProductoListado) => {
    setModo('duplicar')
    setProductoEditando(null)
    setOrigen(null)
    setForm(formVacio)
    setPreviewImagen('')
    setErrorForm('')
    setBusquedaOrigen('')
    setResultadosOrigen([])
    setModalAbierto(true)
    if (producto) cargarOrigen(producto.id)
    else setTimeout(() => inputOrigenRef.current?.focus(), 0)
  }

  const buscarOrigen = async (termino: string) => {
    setBuscandoOrigen(true)
    try {
      const data = await getProductos({ busqueda: termino, porPagina: 8 })
      if (busquedaOrigenRef.current.trim() !== termino) return
      // Código completo que coincide con un único producto → se carga solo
      if (esCodigoBarra(termino)) {
        const exactos = data.items.filter((p) => p.codigoBarra?.trim() === termino)
        if (exactos.length === 1) { await cargarOrigen(exactos[0].id); return }
      }
      setResultadosOrigen(data.items)
    } catch { /* silenciar */ } finally { setBuscandoOrigen(false) }
  }

  useEffect(() => {
    if (modo !== 'duplicar') return
    const termino = busquedaOrigen.trim()
    if (!termino) { setResultadosOrigen([]); return }
    const timer = setTimeout(() => buscarOrigen(termino), esCodigoBarra(termino) ? 150 : 300)
    return () => clearTimeout(timer)
  }, [busquedaOrigen, modo])

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) => {
    const { name, value } = e.target
    const esNumero = ['categoriaId', 'costo', 'precioVenta', 'stock'].includes(name)
    setForm({ ...form, [name]: esNumero ? Number(value) : value })
  }

  // Sube la imagen al servidor y guarda la URL devuelta
  const handleSeleccionarImagen = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const archivo = e.target.files?.[0]
    e.target.value = '' // permite volver a elegir/sacar otra foto
    if (!archivo) return

    // Vista previa local mientras sube
    const urlLocal = URL.createObjectURL(archivo)
    setPreviewImagen(urlLocal)
    setSubiendoImagen(true)

    try {
      const urlServidor = await subirImagen(archivo)
      setForm((f) => ({ ...f, imagenUrl: urlServidor }))
      setPreviewImagen(urlServidor) // reemplaza la URL local por la del servidor
    } catch {
      setErrorForm('No se pudo subir la imagen. Intentá de nuevo.')
      setPreviewImagen(form.imagenUrl ?? '')
    } finally {
      setSubiendoImagen(false)
      URL.revokeObjectURL(urlLocal)
    }
  }

  const handleGuardar = async (e: FormEvent) => {
    e.preventDefault()
    if (!form.categoriaId || form.precioVenta <= 0) {
      setErrorForm('Categoría y precio de venta son obligatorios.')
      return
    }
    const errorValidacion =
      (!form.nombre?.trim() && !form.marca?.trim() ? 'Ingresá al menos el nombre o la marca del producto.' : undefined) ??
      validarNumero(form.precioVenta, 'El precio de venta', { min: 0.01 }) ??
      validarNumero(form.costo, 'El costo', { obligatorio: false }) ??
      validarNumero(form.stock, 'El stock', { entero: true }) ??
      validarNumero(form.descuento, 'El descuento', { max: 100, obligatorio: false })
    if (errorValidacion) {
      setErrorForm(errorValidacion)
      return
    }
    if (subiendoImagen) {
      setErrorForm('Esperá a que termine de subirse la imagen.')
      return
    }
    if (modo === 'duplicar') {
      if (!origen) { setErrorForm('Primero elegí el producto a copiar.'); return }
      const codigo = form.codigoBarra?.trim()
      const variante = form.variante?.trim().toLowerCase() ?? ''
      if (codigo) {
        // Mismo código de barra permitido solo si la variante es distinta
        const existentes = await getProductos({ busqueda: codigo, porPagina: 50 })
        const dup = existentes.items.find((p) => p.codigoBarra?.trim() === codigo && (p.variante?.trim().toLowerCase() ?? '') === variante)
        if (dup) {
          setErrorForm(variante
            ? `Ya existe un producto con ese código y la variante «${form.variante?.trim()}»: ${dup.nombre}.`
            : `Ya existe un producto con ese código: ${dup.nombre}. Si es otra variante (color), completá el campo Color / Variante.`)
          return
        }
      }
    }
    setGuardando(true)
    setErrorForm('')
    try {
      if (modo === 'editar' && productoEditando) {
        await actualizarProducto(productoEditando.id, form)
      } else {
        await crearProducto(form)
      }
      setModalAbierto(false)
      cargar()
    } catch {
      setErrorForm('No se pudo guardar el producto.')
    } finally {
      setGuardando(false)
    }
  }

  const handleEliminar = async (id: number) => {
    const ok = await confirmar({
      titulo: 'Dar de baja producto',
      mensaje: '¿Seguro que querés dar de baja este producto? Dejará de mostrarse en el catálogo.',
      textoConfirmar: 'Dar de baja',
    })
    if (!ok) return
    try {
      await eliminarProducto(id)
      cargar()
    } catch {
      setError('No se pudo eliminar el producto.')
    }
  }

  return (
    <div className="p-4 sm:p-6">
      <div className="flex flex-wrap items-center justify-between gap-3 mb-6">
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Productos</h1>
        <div className="flex gap-2">
          <Button tamaño="sm" variante="secondary" onClick={() => abrirDuplicar()}>
            <Copy className="w-4 h-4" /> Duplicar producto
          </Button>
          <Button tamaño="sm" onClick={abrirCrear}>
            <Plus className="w-4 h-4" /> Nuevo producto
          </Button>
        </div>
      </div>

      {/* Buscador */}
      <div className="relative mb-4 max-w-sm">
        <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
        <input
          type="text"
          value={busqueda}
          onChange={(e) => setBusqueda(e.target.value)}
          placeholder="Buscar producto..."
          className="input pl-9 w-full"
        />
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      {cargando ? (
        <div className="flex justify-center py-16"><Spinner /></div>
      ) : (
        <div className="card p-0 overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-gray-50 border-b border-gray-100">
              <tr>
                <th className="hidden sm:table-cell text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase w-10" />
                <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Nombre</th>
                <th className="hidden md:table-cell text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Categoría</th>
                <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Precio</th>
                <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Stock</th>
                <th className="px-2.5 sm:px-4 py-3" />
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-50">
              {productos.map((p) => (
                <tr key={p.id} className="hover:bg-gray-50">
                  {/* Miniatura de imagen */}
                  <td className="hidden sm:table-cell px-2.5 sm:px-4 py-2">
                    {p.imagenUrl ? (
                      <img src={p.imagenUrl} alt={p.nombre} className="w-8 h-8 rounded object-cover" />
                    ) : (
                      <div className="w-8 h-8 rounded bg-gray-100 flex items-center justify-center">
                        <ImageOff className="w-4 h-4 text-gray-300" />
                      </div>
                    )}
                  </td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <p className="font-medium text-gray-800">{p.nombre}</p>
                    {p.variante && <p className="text-xs text-glam-600">{p.variante}</p>}
                    {p.marca && <p className="text-xs text-gray-400">{p.marca}</p>}
                  </td>
                  <td className="hidden md:table-cell px-2.5 sm:px-4 py-3 text-gray-500">{p.categoriaNombre}</td>
                  <td className="px-2.5 sm:px-4 py-3 font-semibold text-glam-700">{formatearPrecio(p.precioVenta)}</td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <StockEditable productoId={p.id} stock={p.stock}
                      onGuardado={(nuevo) => setProductos((prev) => prev.map((x) => x.id === p.id ? { ...x, stock: nuevo } : x))} />
                  </td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <div className="flex items-center gap-3 sm:gap-2 justify-end">
                      <button onClick={() => abrirDuplicar(p)} title="Duplicar" className="text-gray-400 hover:text-glam-500 transition-colors">
                        <Copy className="w-4 h-4" />
                      </button>
                      <button onClick={() => abrirEditar(p)} title="Editar" className="text-gray-400 hover:text-glam-500 transition-colors">
                        <Edit className="w-4 h-4" />
                      </button>
                      <button onClick={() => handleEliminar(p.id)} className="text-gray-400 hover:text-red-500 transition-colors">
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {productos.length === 0 && (
                <tr>
                  <td colSpan={6} className="px-2.5 sm:px-4 py-10 text-center text-gray-400">No hay productos.</td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      {/* Modal Crear/Editar */}
      <Modal
        abierto={modalAbierto}
        onCerrar={() => setModalAbierto(false)}
        titulo={modo === 'editar' ? 'Editar producto' : modo === 'duplicar' ? 'Duplicar producto' : 'Nuevo producto'}
        tamaño="lg"
      >
        <form onSubmit={handleGuardar} className="flex flex-col gap-3">
          {errorForm && <AlertaMensaje tipo="error">{errorForm}</AlertaMensaje>}

          {modo === 'duplicar' && (
            <div className="rounded-lg border border-glam-100 bg-glam-50/40 p-3">
              {origen ? (
                <div className="flex items-center gap-2 text-sm">
                  <Copy className="w-4 h-4 text-glam-500 shrink-0" />
                  <span className="text-gray-600 truncate">Copiando de: <strong className="text-gray-800">{origen.nombre}</strong>
                    {origen.variante && <span className="text-gray-500"> · {origen.variante}</span>}
                    {origen.codigoBarra && <span className="text-gray-400"> · {origen.codigoBarra}</span>}</span>
                  <button type="button" onClick={() => { setOrigen(null); setForm(formVacio); setPreviewImagen(''); setTimeout(() => inputOrigenRef.current?.focus(), 0) }}
                    className="ml-auto text-xs text-glam-600 hover:text-glam-700 shrink-0">Cambiar</button>
                </div>
              ) : (
                <div className="relative">
                  <label className="text-sm font-medium text-gray-700 block mb-1">Producto a copiar</label>
                  <div className="relative">
                    <ScanBarcode className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
                    <input ref={inputOrigenRef} value={busquedaOrigen} onChange={(e) => setBusquedaOrigen(e.target.value)}
                      onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); const t = busquedaOrigen.trim(); if (t) buscarOrigen(t) } }}
                      placeholder="Escaneá el código o buscá por nombre..." className="input pl-9 w-full" />
                  </div>
                  {buscandoOrigen && <p className="text-xs text-gray-400 mt-1">Buscando...</p>}
                  {resultadosOrigen.length > 0 && (
                    <div className="mt-1 border border-gray-100 rounded-lg overflow-hidden bg-white">
                      {resultadosOrigen.map((r) => (
                        <button key={r.id} type="button" onClick={() => cargarOrigen(r.id)}
                          className="w-full text-left px-3 py-2 text-sm hover:bg-glam-50 border-b border-gray-50 last:border-0">
                          <span className="font-medium text-gray-800">{r.nombre}</span>
                          {r.variante && <span className="text-gray-500 ml-2 text-xs">{r.variante}</span>}
                          {r.codigoBarra && <span className="text-gray-400 ml-2 text-xs">{r.codigoBarra}</span>}
                        </button>
                      ))}
                    </div>
                  )}
                </div>
              )}
            </div>
          )}

          <div className={`grid grid-cols-1 sm:grid-cols-2 gap-3 ${modo === 'duplicar' && !origen ? 'opacity-50 pointer-events-none' : ''}`}>
            <div className="sm:col-span-2">
              <Input label="Nombre" name="nombre" value={form.nombre ?? ''} onChange={handleChange} required />
            </div>

            <div>
              <label className="text-sm font-medium text-gray-700 block mb-1">Categoría *</label>
              <select name="categoriaId" value={form.categoriaId} onChange={handleChange} className="input w-full" required>
                <option value={0}>Seleccionar...</option>
                {aplanarCategorias(categorias).map(({ id, nombre, nivel }) => (
                  <option key={id} value={id}>
                    {'　'.repeat(nivel)}{nivel > 0 ? '↳ ' : ''}{nombre}
                  </option>
                ))}
              </select>
            </div>

            <Input label="Marca" name="marca" value={form.marca ?? ''} onChange={handleChange} />
            <Input ref={inputCodigoRef} label={modo === 'duplicar' ? 'Código de barra (nuevo)' : 'Código de barra'} name="codigoBarra"
              value={form.codigoBarra ?? ''} onChange={handleChange}
              onKeyDown={(e) => { if (e.key === 'Enter') e.preventDefault() /* la pistola manda Enter: no guardar solo */ }} />
            <Input label="Color / Variante" name="variante" value={form.variante ?? ''} onChange={handleChange} maxLength={100}
              placeholder="Ej: Rojo Pasión, N° 45 (opcional)" helper="Si varios productos comparten código de barra, cargá una variante distinta en cada uno." />
            <Input label="Costo ($)" type="number" name="costo" value={form.costo ?? 0} onChange={handleChange} />
            <Input label="Precio de venta ($)" type="number" name="precioVenta" value={form.precioVenta} onChange={handleChange} required />
            <Input label={modo === 'editar' ? 'Stock' : 'Stock inicial'} type="number" name="stock" value={form.stock ?? 0} onChange={handleChange} />

            <div className="sm:col-span-2">
              <label className="text-sm font-medium text-gray-700 block mb-1">Descripción</label>
              <textarea name="descripcion" value={form.descripcion ?? ''} onChange={handleChange} rows={3}
                maxLength={1000} placeholder="Se muestra al cliente en la página del producto"
                className="input w-full resize-y" />
            </div>

            {/* Selector de imagen */}
            <div className="sm:col-span-2">
              <label className="text-sm font-medium text-gray-700 block mb-1">Imagen del producto</label>
              <div className="flex items-start gap-3">
                {/* Preview */}
                <div
                  className="w-20 h-20 rounded-lg border border-gray-200 flex items-center justify-center bg-gray-50 shrink-0 overflow-hidden cursor-pointer"
                  onClick={() => inputImagenRef.current?.click()}
                >
                  {previewImagen ? (
                    <img src={previewImagen} alt="Preview" className="w-full h-full object-cover" />
                  ) : (
                    <ImageOff className="w-6 h-6 text-gray-300" />
                  )}
                </div>
                {/* Botón de selección */}
                <div className="flex flex-col gap-1.5 justify-center">
                  <button
                    type="button"
                    onClick={() => inputImagenRef.current?.click()}
                    className="flex items-center gap-2 text-sm text-glam-600 hover:text-glam-700 font-medium"
                    disabled={subiendoImagen}
                  >
                    {subiendoImagen ? (
                      <><Spinner className="w-4 h-4" /> Subiendo...</>
                    ) : (
                      <><Upload className="w-4 h-4" /> {previewImagen ? 'Cambiar imagen' : 'Seleccionar imagen'}</>
                    )}
                  </button>
                  <button
                    type="button"
                    onClick={() => inputCamaraRef.current?.click()}
                    className="flex items-center gap-2 text-sm text-glam-600 hover:text-glam-700 font-medium"
                    disabled={subiendoImagen}
                  >
                    <Camera className="w-4 h-4" /> Sacar foto
                  </button>
                  <p className="text-xs text-gray-400">JPG, PNG, WebP o GIF · máx. 5 MB</p>
                  {modo === 'duplicar' && origen?.imagenUrl && form.imagenUrl === origen.imagenUrl && (
                    <p className="text-xs text-glam-500">Usando la misma foto que el original</p>
                  )}
                  {form.imagenUrl && (
                    <button
                      type="button"
                      onClick={() => { setForm(f => ({ ...f, imagenUrl: '' })); setPreviewImagen('') }}
                      className="text-xs text-red-400 hover:text-red-600 text-left"
                    >
                      Eliminar imagen
                    </button>
                  )}
                </div>
              </div>
              {/* Input oculto */}
              <input
                ref={inputImagenRef}
                type="file"
                accept="image/*"
                className="hidden"
                onChange={handleSeleccionarImagen}
              />
              {/* Input oculto para cámara (en celular abre la cámara directamente) */}
              <input
                ref={inputCamaraRef}
                type="file"
                accept="image/*"
                capture="environment"
                className="hidden"
                onChange={handleSeleccionarImagen}
              />
            </div>
          </div>

          <div className="flex gap-2 justify-end mt-2">
            <Button variante="secondary" type="button" onClick={() => setModalAbierto(false)}>Cancelar</Button>
            <Button type="submit" cargando={guardando} disabled={subiendoImagen || (modo === 'duplicar' && !origen)}>Guardar</Button>
          </div>
        </form>
      </Modal>

      {/* Modal de confirmación de eliminación */}
      {modalConfirmacion}
    </div>
  )
}
