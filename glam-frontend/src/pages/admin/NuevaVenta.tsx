import { useState, useEffect, useRef } from 'react'
import { Search, Plus, Trash2, Percent, CheckCircle, CreditCard, PenLine } from 'lucide-react'
import { getProductos } from '../../api/productos.api'
import { crearVenta, getMetodosPagoTodos } from '../../api/ventas.api'
import { useDescuento } from '../../hooks/useDescuento'
import type { ProductoListado } from '../../types/producto.types'
import type { MetodoPago } from '../../types/venta.types'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// NUEVA VENTA ADMIN PAGE
// Venta presencial. Toda la lógica de descuentos
// está centralizada en el hook useDescuento.
// =============================================

// Línea de la venta: producto del catálogo o ítem libre (servicio, concepto no cargado)
interface ItemVenta {
  key: string
  productoId?: number
  nombre?: string
  precioUnitario: number
  cantidad: number
  libre?: boolean
}

export function NuevaVenta() {
  const [busqueda, setBusqueda] = useState('')
  const [resultados, setResultados] = useState<ProductoListado[]>([])
  // Variantes de un mismo código de barra: solo se abre el selector si hay más de una
  const [variantes, setVariantes] = useState<ProductoListado[] | null>(null)
  const [filtroVariante, setFiltroVariante] = useState('')
  const [varIdx, setVarIdx] = useState(0)
  const inputVarianteRef = useRef<HTMLInputElement>(null)
  const [items, setItems] = useState<ItemVenta[]>([])
  // Formulario de ítem libre (se abre desde el buscador)
  const [itemLibre, setItemLibre] = useState<{ descripcion: string; precio: string } | null>(null)
  const precioLibreRef = useRef<HTMLInputElement>(null)
  const [metodosPago, setMetodosPago] = useState<MetodoPago[]>([])
  const [cargando, setCargando] = useState(false)
  const [procesando, setProcesando] = useState(false)
  const [error, setError] = useState('')
  const [ventaExitosa, setVentaExitosa] = useState<{ total: number } | null>(null)

  const inputBusquedaRef = useRef<HTMLInputElement>(null)
  const busquedaTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null)
  // Valor actual del buscador, para no pisar un escaneo nuevo con la respuesta de uno anterior
  const busquedaActualRef = useRef('')
  busquedaActualRef.current = busqueda

  const subtotal = items.reduce((acc, i) => acc + i.precioUnitario * i.cantidad, 0)

  const {
    metodoPagoId, setMetodoPagoId,
    codigoCupon, setCodigoCupon,
    descuentoManual, setDescuentoManual,
    descuentoCalculado,
    pctManual, totalFinal, descuentoAplicado,
  } = useDescuento({ montoBase: subtotal })

  useEffect(() => {
    getMetodosPagoTodos().then(setMetodosPago)
  }, [])

  // Un código de barras completo: solo dígitos y al menos 8 (EAN-8, EAN-13, códigos de 15, etc.)
  const esCodigoBarra = (texto: string) => /^\d{8,}$/.test(texto)

  // Busca productos; si el término es un código de barras y coincide exactamente
  // con un único producto, lo agrega directo (flujo de pistola lectora).
  // Último término cuya búsqueda ya terminó (para saber si "sin resultados" es real o todavía está buscando)
  const ultimoBuscadoRef = useRef('')

  const buscar = async (termino: string, libreSiVacio = false) => {
    setCargando(true)
    try {
      const data = await getProductos({ busqueda: termino, porPagina: esCodigoBarra(termino) ? 100 : 20 })
      if (busquedaActualRef.current.trim() !== termino) return // el usuario ya escribió/escaneó otra cosa
      if (esCodigoBarra(termino)) {
        const exactos = data.items.filter((p) => p.codigoBarra?.trim() === termino)
        if (exactos.length === 1) { agregarItem(exactos[0]); return }
        if (exactos.length > 1) { abrirSelectorVariante(exactos); return }
      }
      setResultados(data.items)
      ultimoBuscadoRef.current = termino
      // Enter sin coincidencias → abrir directamente el ítem libre
      if (libreSiVacio && data.items.length === 0) abrirItemLibre(termino)
    } catch { /* silenciar */ } finally { setCargando(false) }
  }

  // Búsqueda de productos con debounce (más corto para códigos de barra)
  useEffect(() => {
    if (busquedaTimerRef.current) clearTimeout(busquedaTimerRef.current)
    const termino = busqueda.trim()
    if (!termino) { setResultados([]); return }
    busquedaTimerRef.current = setTimeout(() => buscar(termino), esCodigoBarra(termino) ? 150 : 300)
  }, [busqueda])

  // Enter (la mayoría de las pistolas lo envían al final): buscar ya, sin esperar el debounce
  const handleKeyDownBusqueda = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key !== 'Enter') return
    e.preventDefault()
    const termino = busqueda.trim()
    if (!termino) return
    const libre = !esCodigoBarra(termino)
    // Si ya se buscó este término y no hubo resultados, abrir el ítem libre sin volver a buscar
    if (libre && !cargando && ultimoBuscadoRef.current === termino && resultados.length === 0) {
      abrirItemLibre(termino)
      return
    }
    if (busquedaTimerRef.current) clearTimeout(busquedaTimerRef.current)
    buscar(termino, libre)
  }

  const agregarItem = (producto: ProductoListado) => {
    setItems((prev) => {
      const key = `p-${producto.id}`
      const existente = prev.find((i) => i.key === key)
      if (existente) return prev.map((i) => i.key === key ? { ...i, cantidad: i.cantidad + 1 } : i)
      const nombre = producto.variante ? `${producto.nombre} – ${producto.variante}` : producto.nombre
      return [...prev, { key, productoId: producto.id, nombre, precioUnitario: producto.precioVenta, cantidad: 1 }]
    })
    setBusqueda('')
    setResultados([])
    setVariantes(null)
    inputBusquedaRef.current?.focus() // listo para el próximo escaneo
  }

  // ---- Selector de variante (mismo código de barra, distintas variantes) ----
  const abrirSelectorVariante = (lista: ProductoListado[]) => {
    setVariantes([...lista].sort((a, b) => (b.stock > 0 ? 1 : 0) - (a.stock > 0 ? 1 : 0) || (a.variante ?? '').localeCompare(b.variante ?? '')))
    setFiltroVariante('')
    setVarIdx(0)
    setBusqueda('')
    setResultados([])
    setTimeout(() => inputVarianteRef.current?.focus(), 0)
  }

  const cerrarSelectorVariante = () => {
    setVariantes(null)
    inputBusquedaRef.current?.focus()
  }

  const normalizar = (t: string) => t.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()
  const variantesFiltradas = (variantes ?? []).filter((v) =>
    normalizar(`${v.variante ?? ''} ${v.nombre ?? ''}`).includes(normalizar(filtroVariante.trim())))

  const handleKeyDownVariante = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); setVarIdx((i) => Math.min(i + 1, variantesFiltradas.length - 1)) }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setVarIdx((i) => Math.max(i - 1, 0)) }
    else if (e.key === 'Enter') {
      e.preventDefault()
      const elegida = variantesFiltradas[varIdx]
      if (elegida) agregarItem(elegida)
    } else if (e.key === 'Escape') { e.preventDefault(); cerrarSelectorVariante() }
  }

  const cambiarCantidad = (key: string, cantidad: number) => {
    if (cantidad <= 0) setItems((prev) => prev.filter((i) => i.key !== key))
    else setItems((prev) => prev.map((i) => i.key === key ? { ...i, cantidad } : i))
  }

  const abrirItemLibre = (descripcion: string = busqueda.trim()) => {
    setItemLibre({ descripcion, precio: '' })
    setResultados([])
    setTimeout(() => precioLibreRef.current?.focus(), 0)
  }

  const precioLibre = Number(itemLibre?.precio.replace(',', '.'))
  const itemLibreValido = !!itemLibre && itemLibre.descripcion.trim().length > 0 && precioLibre > 0

  const confirmarItemLibre = () => {
    if (!itemLibre || !itemLibreValido) return
    setItems((prev) => [...prev, {
      key: `l-${Date.now()}`,
      nombre: itemLibre.descripcion.trim().slice(0, 200),
      precioUnitario: precioLibre,
      cantidad: 1,
      libre: true,
    }])
    setItemLibre(null)
    setBusqueda('')
    inputBusquedaRef.current?.focus()
  }

  const cancelarItemLibre = () => {
    setItemLibre(null)
    inputBusquedaRef.current?.focus()
  }

  const resetearFormulario = () => {
    setItems([])
    setItemLibre(null)
    setBusqueda('')
    setResultados([])
    setVariantes(null)
    setCodigoCupon('')
    setDescuentoManual('')
    setMetodoPagoId(1)
    setError('')
  }

  const handleConfirmar = async () => {
    if (items.length === 0) return
    setProcesando(true)
    setError('')
    try {
      await crearVenta({
        items: items.map((i) => i.libre
          ? { productoId: null, cantidad: i.cantidad, descripcion: i.nombre, precioUnitario: i.precioUnitario }
          : { productoId: i.productoId, cantidad: i.cantidad }),
        metodoPagoId,
        codigoCupon: codigoCupon.trim().toUpperCase() || undefined,
        esVentaLocal: true,
        descuentoManual: pctManual > 0 ? pctManual : undefined,
      })
      setVentaExitosa({ total: totalFinal })
      resetearFormulario()
      setTimeout(() => {
        inputBusquedaRef.current?.focus()
        setVentaExitosa(null)
      }, 4000)
    } catch {
      setError('No se pudo registrar la venta. Verificá el stock e intentá de nuevo.')
    } finally {
      setProcesando(false)
    }
  }

  return (
    <div className="p-4 sm:p-6 max-w-4xl">
      <h1 className="text-xl sm:text-2xl font-bold text-gray-900 mb-6">Nueva venta (local)</h1>

      {ventaExitosa && (
        <div className="mb-4 flex items-center gap-3 bg-green-50 border border-green-200 rounded-xl px-4 py-3 text-green-800 animate-pulse">
          <CheckCircle className="w-5 h-5 text-green-500 shrink-0" />
          <span className="font-medium">
            ¡Venta registrada! Total cobrado: <strong>{formatearPrecio(ventaExitosa.total)}</strong>
          </span>
        </div>
      )}

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Buscador + ítems */}
        <div className="lg:col-span-2 flex flex-col gap-4">
          <div className="card p-4">
            <p className="text-sm font-medium text-gray-700 mb-3">Buscar producto</p>
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
              <input ref={inputBusquedaRef} type="text" value={busqueda} onChange={(e) => setBusqueda(e.target.value)} onKeyDown={handleKeyDownBusqueda}
                placeholder="Nombre, marca o código de barra..." className="input pl-9 w-full" autoFocus />
            </div>
            {variantes && (
              <div className="mt-2 border border-glam-200 rounded-lg overflow-hidden">
                <div className="px-3 py-2 bg-glam-50/60 flex items-center justify-between gap-2">
                  <p className="text-xs text-gray-600 truncate">
                    Este código tiene {variantes.length} variantes{variantes[0]?.nombre ? ` · ${variantes[0].nombre}` : ''}
                  </p>
                  <button onClick={cerrarSelectorVariante} className="text-xs text-gray-400 hover:text-gray-600 shrink-0">Cancelar (Esc)</button>
                </div>
                <input ref={inputVarianteRef} type="text" value={filtroVariante}
                  onChange={(e) => { setFiltroVariante(e.target.value); setVarIdx(0) }} onKeyDown={handleKeyDownVariante}
                  placeholder="Escribí la variante o parte de ella y Enter..." className="input w-full rounded-none border-x-0 border-t-0" />
                {variantesFiltradas.length === 0 && <p className="px-3 py-2 text-xs text-gray-400">Ninguna variante coincide.</p>}
                {variantesFiltradas.map((v, idx) => (
                  <button key={v.id} onClick={() => agregarItem(v)} onMouseEnter={() => setVarIdx(idx)}
                    className={`w-full flex items-center justify-between px-3 py-2.5 transition-colors text-left border-b border-gray-50 last:border-0 ${idx === varIdx ? 'bg-glam-50' : ''}`}>
                    <p className="text-sm font-medium text-gray-800">{v.variante || v.nombre}</p>
                    <div className="flex items-center gap-3 shrink-0">
                      <span className="text-sm font-semibold text-glam-600">{formatearPrecio(v.precioVenta)}</span>
                      <span className={`text-xs ${v.stock > 0 ? 'text-green-600' : 'text-red-500'}`}>
                        {v.stock > 0 ? `Stock: ${v.stock}` : 'Sin stock'}
                      </span>
                    </div>
                  </button>
                ))}
              </div>
            )}
            {resultados.length > 0 && (
              <div className="mt-2 border border-gray-100 rounded-lg overflow-hidden">
                {resultados.map((p) => (
                  <button key={p.id} onClick={() => agregarItem(p)}
                    className="w-full flex items-center justify-between px-3 py-2.5 hover:bg-glam-50 transition-colors text-left border-b border-gray-50 last:border-0">
                    <div>
                      <p className="text-sm font-medium text-gray-800">
                        {p.nombre}{p.variante && <span className="font-normal text-glam-600"> · {p.variante}</span>}
                      </p>
                      {p.marca && <p className="text-xs text-gray-400">{p.marca}</p>}
                    </div>
                    <div className="flex items-center gap-3 shrink-0">
                      <span className="text-sm font-semibold text-glam-600">{formatearPrecio(p.precioVenta)}</span>
                      <span className={`text-xs ${p.stock > 0 ? 'text-green-600' : 'text-red-500'}`}>
                        {p.stock > 0 ? `Stock: ${p.stock}` : 'Sin stock'}
                      </span>
                      <Plus className="w-4 h-4 text-glam-400" />
                    </div>
                  </button>
                ))}
              </div>
            )}
            {cargando && busqueda && <p className="text-xs text-gray-400 mt-2">Buscando...</p>}

            {/* Opción de ítem libre: para servicios o productos que no están cargados */}
            {!itemLibre && busqueda.trim() && !cargando && !esCodigoBarra(busqueda.trim()) && (
              <button onClick={() => abrirItemLibre()}
                className="mt-2 w-full flex items-center gap-2 px-3 py-2.5 rounded-lg border border-dashed border-glam-200 text-sm text-glam-600 hover:bg-glam-50 transition-colors text-left">
                <PenLine className="w-4 h-4 shrink-0" />
                <span className="truncate">Agregar «{busqueda.trim()}» como ítem libre (servicio u otro)</span>
              </button>
            )}

            {itemLibre && (
              <div className="mt-3 p-3 rounded-lg border border-glam-100 bg-glam-50/40 flex flex-col gap-2">
                <p className="text-xs font-medium text-gray-600">Ítem libre</p>
                <input type="text" value={itemLibre.descripcion} maxLength={200}
                  onChange={(e) => setItemLibre({ ...itemLibre, descripcion: e.target.value })}
                  placeholder="Descripción (ej: Reparación de uña)" className="input w-full" />
                <div className="flex items-center gap-2">
                  <span className="text-sm text-gray-500">$</span>
                  <input ref={precioLibreRef} type="number" min={0} step="any" inputMode="decimal" value={itemLibre.precio}
                    onChange={(e) => setItemLibre({ ...itemLibre, precio: e.target.value })}
                    onKeyDown={(e) => {
                      if (e.key === 'Enter') { e.preventDefault(); confirmarItemLibre() }
                      if (e.key === 'Escape') cancelarItemLibre()
                    }}
                    placeholder="Precio" className="input w-32" />
                  <Button className="ml-auto" onClick={confirmarItemLibre} disabled={!itemLibreValido}>Agregar</Button>
                  <button onClick={cancelarItemLibre} className="text-xs text-gray-400 hover:text-gray-600">Cancelar</button>
                </div>
              </div>
            )}
          </div>

          {items.length > 0 && (
            <div className="card p-4">
              <p className="text-sm font-medium text-gray-700 mb-3">Productos en la venta</p>
              <div className="flex flex-col gap-2">
                {items.map((item) => (
                  <div key={item.key} className="flex items-center gap-3">
                    <span className="flex-1 text-sm text-gray-700 truncate">
                      {item.nombre}
                      {item.libre && <span className="ml-2 text-[10px] uppercase tracking-wide text-glam-500 bg-glam-50 px-1.5 py-0.5 rounded">libre</span>}
                    </span>
                    <div className="flex items-center border border-gray-200 rounded overflow-hidden">
                      <button onClick={() => cambiarCantidad(item.key, item.cantidad - 1)} className="px-2 py-1 text-gray-500 hover:bg-gray-100">−</button>
                      <span className="px-3 py-1 text-sm w-8 text-center">{item.cantidad}</span>
                      <button onClick={() => cambiarCantidad(item.key, item.cantidad + 1)} className="px-2 py-1 text-gray-500 hover:bg-gray-100">+</button>
                    </div>
                    <span className="text-sm font-semibold text-gray-700 w-20 text-right">
                      {formatearPrecio(item.precioUnitario * item.cantidad)}
                    </span>
                    <button onClick={() => cambiarCantidad(item.key, 0)} className="text-gray-300 hover:text-red-500 transition-colors">
                      <Trash2 className="w-4 h-4" />
                    </button>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>

        {/* Panel derecho */}
        <div className="flex flex-col gap-4">
          {/* Método de pago */}
          <div className="card p-4">
            <p className="text-sm font-medium text-gray-700 mb-3 flex items-center gap-1.5">
              <CreditCard className="w-4 h-4 text-glam-400" /> Método de pago
            </p>
            <div className="flex flex-col gap-2">
              {metodosPago.map((mp) => (
                <label key={mp.id} className="flex items-center gap-2 cursor-pointer">
                  <input type="radio" name="metodoPago" value={mp.id}
                    checked={metodoPagoId === mp.id}
                    onChange={() => setMetodoPagoId(mp.id)}
                  />
                  <span className="text-sm text-gray-700">{mp.descripcion}</span>
                </label>
              ))}
            </div>
            {!descuentoManual && (descuentoCalculado?.porcentajeDescuentoPrincipal ?? 0) > 0 &&
              descuentoCalculado?.origenDescuento === 'MetodoPago' && (
              <div className="mt-3 px-3 py-2 bg-green-50 rounded-lg border border-green-100 text-xs text-green-700">
                ✓ Descuento de {descuentoCalculado?.porcentajeDescuentoPrincipal}% aplicado por método de pago
              </div>
            )}
          </div>

          {/* Cupón */}
          <div className="card p-4">
            <p className="text-sm font-medium text-gray-700 mb-2">Cupón (opcional)</p>
            <Input name="cupon" value={codigoCupon}
              onChange={(e) => setCodigoCupon(e.target.value.toUpperCase())}
              placeholder="Código de cupón"
            />
            <p className="text-xs text-gray-400 mt-1">Se suma al descuento automático</p>
          </div>

          {/* Descuento manual */}
          <div className="card p-4">
            <p className="text-sm font-medium text-gray-700 mb-2 flex items-center gap-1.5">
              <Percent className="w-4 h-4 text-glam-400" /> Descuento especial
            </p>
            <div className="flex items-center gap-2">
              <Input name="descuento" type="number" min={0} max={100}
                value={descuentoManual}
                onChange={(e) => setDescuentoManual(e.target.value)}
                placeholder="0"
                className="w-20"
              />
              <span className="text-sm text-gray-500">%</span>
              {descuentoManual && (
                <button onClick={() => setDescuentoManual('')} className="text-xs text-red-400 hover:text-red-600 ml-auto">
                  Quitar
                </button>
              )}
            </div>
            <p className="text-xs text-gray-400 mt-1">Reemplaza el descuento automático</p>
          </div>

          {/* Resumen */}
          <div className="card p-4">
            <p className="text-sm font-medium text-gray-700 mb-3">Resumen</p>
            <div className="flex justify-between text-sm text-gray-600 mb-1">
              <span>Subtotal</span><span>{formatearPrecio(subtotal)}</span>
            </div>
            {descuentoAplicado > 0 && (
              <>
                {(pctManual > 0 || (descuentoCalculado?.porcentajeDescuentoPrincipal ?? 0) > 0) && (
                  <div className="flex justify-between text-sm text-green-600 mb-1">
                    <span>
                      {pctManual > 0
                        ? `Desc. especial (${pctManual}%)`
                        : `Desc. automático (${descuentoCalculado?.porcentajeDescuentoPrincipal}%)`}
                    </span>
                    <span>− {formatearPrecio(subtotal * (pctManual > 0 ? pctManual : (descuentoCalculado?.porcentajeDescuentoPrincipal ?? 0)) / 100)}</span>
                  </div>
                )}
                {(descuentoCalculado?.porcentajeCupon ?? 0) > 0 && (
                  <div className="flex justify-between text-sm text-blue-600 mb-1">
                    <span>Cupón {descuentoCalculado?.codigoCupon} ({descuentoCalculado?.porcentajeCupon}%)</span>
                    <span>− {formatearPrecio(subtotal * (descuentoCalculado?.porcentajeCupon ?? 0) / 100)}</span>
                  </div>
                )}
              </>
            )}
            <div className="border-t border-gray-100 mt-2 pt-2 flex justify-between font-bold text-gray-900">
              <span>Total</span><span className="text-glam-700">{formatearPrecio(totalFinal)}</span>
            </div>
            <Button className="w-full mt-4" onClick={handleConfirmar}
              cargando={procesando} disabled={items.length === 0}>
              Confirmar venta
            </Button>
          </div>
        </div>
      </div>
    </div>
  )
}
