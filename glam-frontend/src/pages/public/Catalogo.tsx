import { useState, useEffect, useCallback } from 'react'
import { Link } from 'react-router-dom'
import { Search, Filter, ArrowUpNarrowWide, ArrowDownWideNarrow } from 'lucide-react'
import { getProductos, getCategorias, type FiltrosProducto, type PaginaProductos, type OrdenProductos } from '../../api/productos.api'
import type { Categoria } from '../../types/producto.types'
import { useCarrito } from '../../hooks/useCarrito'
import { Button } from '../../components/ui/Button'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'
import { SelectorCategoria } from '../../components/ui/SelectorCategoria'

// =============================================
// CATALOGO PAGE
// Listado de productos con búsqueda y filtros.
// Accesible para cualquier usuario (con o sin sesión).
// =============================================

const POR_PAGINA = 20

type CriterioOrden = 'relevancia' | 'fecha' | 'nombre' | 'precio'
type Direccion = 'asc' | 'desc'

// Cada criterio define su dirección por defecto y cómo se traduce al parámetro de la API
const CRITERIOS: Record<CriterioOrden, { texto: string; porDefecto: Direccion; invertible: boolean }> = {
  relevancia: { texto: 'Relevancia', porDefecto: 'desc', invertible: false },
  fecha: { texto: 'Fecha', porDefecto: 'desc', invertible: true },
  nombre: { texto: 'Nombre', porDefecto: 'asc', invertible: true },
  precio: { texto: 'Precio', porDefecto: 'asc', invertible: true },
}

const aOrdenApi = (criterio: CriterioOrden, dir: Direccion): OrdenProductos => {
  switch (criterio) {
    case 'fecha': return dir === 'desc' ? 'nuevos' : 'antiguos'
    case 'nombre': return dir === 'asc' ? 'nombre_asc' : 'nombre_desc'
    case 'precio': return dir === 'asc' ? 'precio_asc' : 'precio_desc'
    default: return 'relevancia'
  }
}

export function Catalogo() {
  const { agregarItem } = useCarrito()

  const [pagina, setPagina] = useState<PaginaProductos | null>(null)
  const [categorias, setCategorias] = useState<Categoria[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  // Filtros del buscador
  const [busqueda, setBusqueda] = useState('')
  const [categoriaId, setCategoriaId] = useState<number | undefined>()
  const [criterio, setCriterio] = useState<CriterioOrden>('relevancia')
  const [direccion, setDireccion] = useState<Direccion>('desc')
  const orden = aOrdenApi(criterio, direccion)
  const [paginaActual, setPaginaActual] = useState(1)

  // Cargar categorías una sola vez al montar
  useEffect(() => {
    getCategorias()
      .then(setCategorias)
      .catch(() => {}) // si falla, simplemente no se muestran filtros de categoría
  }, [])

  // Cargar productos cada vez que cambian los filtros
  const cargarProductos = useCallback(async () => {
    setCargando(true)
    setError('')
    try {
      const filtros: FiltrosProducto = {
        busqueda: busqueda || undefined,
        categoriaId,
        orden,
        pagina: paginaActual,
        porPagina: POR_PAGINA,
      }
      const resultado = await getProductos(filtros)
      setPagina(resultado)
    } catch {
      setError('No se pudieron cargar los productos. Intentá de nuevo.')
    } finally {
      setCargando(false)
    }
  }, [busqueda, categoriaId, orden, paginaActual])

  useEffect(() => {
    cargarProductos()
  }, [cargarProductos])

  // Al cambiar búsqueda o categoría, volver a página 1
  const handleBuscar = (valor: string) => {
    setBusqueda(valor)
    setPaginaActual(1)
  }

  const handleCriterio = (valor: CriterioOrden) => {
    setCriterio(valor)
    setDireccion(CRITERIOS[valor].porDefecto)
    setPaginaActual(1)
  }

  const invertirDireccion = () => {
    setDireccion((d) => (d === 'asc' ? 'desc' : 'asc'))
    setPaginaActual(1)
  }

  const handleCategoria = (id: number | undefined) => {
    setCategoriaId(id)
    setPaginaActual(1)
  }

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <h1 className="text-2xl font-bold text-gray-900 mb-6">Productos</h1>

      {/* Barra de búsqueda y filtros */}
      <div className="flex flex-col sm:flex-row gap-3 mb-6">
        <div className="relative flex-1">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
          <input
            type="text"
            placeholder="Buscar por nombre, marca o código..."
            value={busqueda}
            onChange={(e) => handleBuscar(e.target.value)}
            className="input pl-9 w-full"
          />
        </div>

        <div className="flex items-center gap-2">
          <Filter className="w-4 h-4 text-gray-400 shrink-0" />
          <SelectorCategoria categorias={categorias} valor={categoriaId} onCambiar={handleCategoria} className="w-full sm:w-56" />
          <select
            value={criterio}
            onChange={(e) => handleCriterio(e.target.value as CriterioOrden)}
            className="input"
            aria-label="Ordenar por"
          >
            {(Object.keys(CRITERIOS) as CriterioOrden[]).map((c) => (
              <option key={c} value={c}>
                Ordenar por: {CRITERIOS[c].texto}
              </option>
            ))}
          </select>
          {CRITERIOS[criterio].invertible && (
            <button
              type="button"
              onClick={invertirDireccion}
              className="input shrink-0 w-auto px-3 flex items-center justify-center hover:bg-gray-50"
              title={direccion === 'asc' ? 'Ascendente (clic para invertir)' : 'Descendente (clic para invertir)'}
              aria-label="Invertir orden"
            >
              {direccion === 'asc'
                ? <ArrowUpNarrowWide className="w-4 h-4" />
                : <ArrowDownWideNarrow className="w-4 h-4" />}
            </button>
          )}
        </div>
      </div>

      {/* Estado: cargando */}
      {cargando && (
        <div className="flex justify-center py-20">
          <Spinner tamaño="lg" />
        </div>
      )}

      {/* Estado: error */}
      {!cargando && error && (
        <AlertaMensaje tipo="error">{error}</AlertaMensaje>
      )}

      {/* Grilla de productos */}
      {!cargando && !error && pagina && (
        <>
          <p className="text-sm text-gray-500 mb-4">
            {pagina.totalItems} producto{pagina.totalItems !== 1 ? 's' : ''} encontrado{pagina.totalItems !== 1 ? 's' : ''}
          </p>

          {pagina.items.length === 0 ? (
            <div className="text-center py-16 text-gray-400">
              No encontramos productos con esos filtros.
            </div>
          ) : (
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-4">
              {pagina.items.map((producto) => (
                <div key={producto.id} className="card p-0 overflow-hidden flex flex-col group">
                  {/* Imagen */}
                  <Link to={`/productos/${producto.id}`} className="block aspect-square bg-glam-50">
                    {producto.imagenUrl ? (
                      <img
                        src={producto.imagenUrl}
                        alt={producto.nombre}
                        className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-200"
                      />
                    ) : (
                      <div className="w-full h-full flex items-center justify-center text-glam-300 text-4xl">
                        💅
                      </div>
                    )}
                  </Link>

                  {/* Info */}
                  <div className="p-3 flex flex-col gap-2 flex-1">
                    <Link to={`/productos/${producto.id}`} className="text-sm font-medium text-gray-800 hover:text-glam-600 line-clamp-2">
                      {producto.nombre}
                    </Link>
                    {producto.variante && (
                      <p className="text-xs text-glam-600">Color / Variante: <span className="font-medium">{producto.variante}</span></p>
                    )}
                    {producto.marca && (
                      <p className="text-xs text-gray-400">{producto.marca}</p>
                    )}
                    <div className="flex items-center justify-between mt-auto pt-2">
                      <span className="font-bold text-glam-700">
                        {formatearPrecio(producto.precioVenta)}
                      </span>
                      <Button
                        tamaño="sm"
                        onClick={() => agregarItem(producto)}
                        disabled={producto.stock === 0}
                        title={producto.stock === 0 ? 'Sin stock' : 'Agregar al carrito'}
                      >
                        {producto.stock === 0 ? 'Sin stock' : '+'}
                      </Button>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}

          {/* Paginación */}
          {pagina.totalPaginas > 1 && (
            <div className="flex justify-center gap-2 mt-8">
              <Button
                variante="secondary"
                tamaño="sm"
                disabled={paginaActual === 1}
                onClick={() => setPaginaActual((p) => p - 1)}
              >
                ← Anterior
              </Button>
              <span className="flex items-center text-sm text-gray-600 px-3">
                {paginaActual} / {pagina.totalPaginas}
              </span>
              <Button
                variante="secondary"
                tamaño="sm"
                disabled={paginaActual === pagina.totalPaginas}
                onClick={() => setPaginaActual((p) => p + 1)}
              >
                Siguiente →
              </Button>
            </div>
          )}
        </>
      )}
    </div>
  )
}
