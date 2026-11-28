import { useState, useEffect, useRef } from 'react'
import { getProductos, actualizarStock } from '../../api/productos.api'
import type { ProductoListado } from '../../types/producto.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'

// =============================================
// STOCK ADMIN PAGE
// Muestra TODOS los productos con su stock actual.
// La búsqueda es SERVER-SIDE para cubrir todos los productos
// sin importar cuántos haya en la base de datos.
// Toggle para ocultar/mostrar los que tienen stock 0.
// =============================================

export function AdminStock() {
  const [productos, setProductos] = useState<ProductoListado[]>([])
  const [totalItems, setTotalItems] = useState(0)
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')
  const [mostrarSinStock, setMostrarSinStock] = useState(false)
  const [busqueda, setBusqueda] = useState('')
  const [nuevoStock, setNuevoStock] = useState<Record<number, string>>({})
  const [guardando, setGuardando] = useState<number | null>(null)
  const [exitoso, setExitoso] = useState<number | null>(null)

  // Ref para el debounce del buscador
  const debounceRef = useRef<ReturnType<typeof setTimeout> | null>(null)

  // Búsqueda server-side con debounce de 400ms
  // soloConStock: true → solo productos con stock > 0
  // soloConStock: false (undefined) → todos, incluidos los sin stock
  const cargar = (termino: string, sinStock: boolean) => {
    setCargando(true)
    setError('')
    getProductos({
      busqueda: termino.trim() || undefined,
      // mostrarSinStock=true → queremos VER todos (sin filtrar) → soloConStock=false/undefined
      // mostrarSinStock=false → solo los que tienen stock → soloConStock=true
      soloConStock: sinStock ? undefined : true,
      porPagina: 300
    })
      .then((data) => {
        setProductos(data.items)
        setTotalItems(data.totalItems)
      })
      .catch(() => setError('No se pudo cargar el listado de productos.'))
      .finally(() => setCargando(false))
  }

  // Cargar al montar
  useEffect(() => { cargar('', mostrarSinStock) }, [])

  // Recargar cuando cambia el toggle de sin stock
  const handleToggle = () => {
    const nuevo = !mostrarSinStock
    setMostrarSinStock(nuevo)
    cargar(busqueda, nuevo)
  }

  // Recargar con debounce cuando cambia la búsqueda
  const handleBusqueda = (valor: string) => {
    setBusqueda(valor)
    if (debounceRef.current) clearTimeout(debounceRef.current)
    debounceRef.current = setTimeout(() => cargar(valor, mostrarSinStock), 400)
  }

  const handleActualizar = async (id: number) => {
    const valor = Number(nuevoStock[id])
    if (isNaN(valor) || valor < 0) return
    setGuardando(id)
    try {
      await actualizarStock(id, valor)
      // Actualizar localmente sin recargar toda la lista
      setProductos((prev) =>
        prev.map((p) => (p.id === id ? { ...p, stock: valor } : p))
      )
      setNuevoStock((prev) => { const next = { ...prev }; delete next[id]; return next })
      setExitoso(id)
      setTimeout(() => setExitoso(null), 2000)
    } catch {
      setError('No se pudo actualizar el stock.')
    } finally {
      setGuardando(null)
    }
  }

  // Con búsqueda server-side ya no se necesita filtro local
  const productosMostrados = productos

  return (
    <div className="p-4 sm:p-6">
      <div className="flex flex-wrap items-center justify-between gap-2 mb-2">
        <h1 className="text-xl sm:text-2xl font-bold text-gray-900">Stock</h1>
        <span className="text-sm text-gray-400">
          {totalItems > 0 ? `${totalItems} productos en total` : `${productos.length} productos`}
        </span>
      </div>

      {/* Filtros */}
      <div className="flex items-center gap-4 mb-4 flex-wrap">
        <div className="relative w-full sm:w-auto">
          <input
            type="text"
            value={busqueda}
            onChange={(e) => handleBusqueda(e.target.value)}
            placeholder="Buscar por nombre, marca o código..."
            className="input text-sm w-full sm:w-72 pr-8"
          />
          {cargando && (
            <span className="absolute right-2 top-1/2 -translate-y-1/2">
              <Spinner tamaño="sm" />
            </span>
          )}
        </div>

        {/* Toggle mostrar sin stock */}
        <label className="flex items-center gap-2 cursor-pointer select-none">
          <div
            onClick={handleToggle}
            className={`relative w-10 h-5 rounded-full transition-colors ${mostrarSinStock ? 'bg-glam-500' : 'bg-gray-200'}`}
          >
            <span
              className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full shadow transition-transform ${mostrarSinStock ? 'translate-x-5' : ''}`}
            />
          </div>
          <span className="text-sm text-gray-600">Mostrar sin stock (0 unidades)</span>
        </label>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="card p-0 overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-gray-50 border-b border-gray-100">
            <tr>
              <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Producto</th>
              <th className="hidden md:table-cell text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Categoría</th>
              <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Stock</th>
              <th className="text-left px-2.5 sm:px-4 py-3 text-xs font-medium text-gray-500 uppercase">Ajustar</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-50">
            {productosMostrados.map((p) => {
              const sinStock = p.stock === 0
              return (
                <tr key={p.id} className={`hover:bg-gray-50 ${sinStock ? 'opacity-50' : ''}`}>
                  <td className="px-2.5 sm:px-4 py-3">
                    <p className="font-medium text-gray-800">{p.nombre}</p>
                    {p.marca && <p className="text-xs text-gray-400">{p.marca}</p>}
                    {p.codigoBarra && <p className="text-xs text-gray-300">{p.codigoBarra}</p>}
                  </td>
                  <td className="hidden md:table-cell px-2.5 sm:px-4 py-3 text-gray-500 text-xs">{p.categoriaNombre}</td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <span className={`font-bold text-base ${sinStock ? 'text-gray-400' : 'text-gray-700'}`}>
                      {p.stock}
                    </span>
                    {exitoso === p.id && (
                      <span className="ml-2 text-xs text-green-500">✓ actualizado</span>
                    )}
                  </td>
                  <td className="px-2.5 sm:px-4 py-3">
                    <div className="flex items-center gap-2">
                      <Input
                        name={`stock-${p.id}`}
                        type="number"
                        value={nuevoStock[p.id] ?? ''}
                        onChange={(e) => setNuevoStock({ ...nuevoStock, [p.id]: e.target.value })}
                        placeholder="Nuevo stock"
                        className="w-20 sm:w-28"
                      />
                      <Button
                        tamaño="sm"
                        onClick={() => handleActualizar(p.id)}
                        cargando={guardando === p.id}
                        disabled={!nuevoStock[p.id]}
                      >
                        Guardar
                      </Button>
                    </div>
                  </td>
                </tr>
              )
            })}
            {productosMostrados.length === 0 && (
              <tr>
                <td colSpan={4} className="px-2.5 sm:px-4 py-10 text-center text-gray-400">
                  {busqueda ? 'Sin resultados para la búsqueda.' : 'No hay productos cargados.'}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      <p className="mt-3 text-xs text-gray-400">
        Mostrando {productosMostrados.length}
        {totalItems > productosMostrados.length ? ` de ${totalItems}` : ''} productos.
        {!mostrarSinStock && (
          <> · <button className="text-glam-500 hover:underline" onClick={handleToggle}>
            Activar para ver también los sin stock
          </button></>
        )}
      </p>
    </div>
  )
}
