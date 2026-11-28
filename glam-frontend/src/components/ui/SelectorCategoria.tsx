import { useEffect, useMemo, useRef, useState } from 'react'
import { ChevronDown, ChevronRight, Check } from 'lucide-react'
import clsx from 'clsx'
import type { Categoria } from '../../types/producto.types'

// =============================================
// SELECTOR DE CATEGORÍA (árbol desplegable)
// Las categorías padre se abren/cierran con la flecha;
// clic en el nombre la selecciona (incluye sus subcategorías).
// =============================================

interface Props {
  categorias: Categoria[]
  valor?: number
  onCambiar: (id: number | undefined) => void
  className?: string
}

// Devuelve la cadena de ancestros (ids) hasta la categoría buscada
function rutaHasta(lista: Categoria[], id: number, camino: number[] = []): number[] | null {
  for (const c of lista) {
    if (c.id === id) return camino
    const r = rutaHasta(c.subcategorias ?? [], id, [...camino, c.id])
    if (r) return r
  }
  return null
}

function buscarNombre(lista: Categoria[], id: number): string | undefined {
  for (const c of lista) {
    if (c.id === id) return c.nombre
    const n = buscarNombre(c.subcategorias ?? [], id)
    if (n) return n
  }
}

export function SelectorCategoria({ categorias, valor, onCambiar, className }: Props) {
  const [abierto, setAbierto] = useState(false)
  const [expandidas, setExpandidas] = useState<Set<number>>(new Set())
  const contenedorRef = useRef<HTMLDivElement>(null)

  const nombreSeleccionado = useMemo(
    () => (valor ? buscarNombre(categorias, valor) : undefined),
    [categorias, valor]
  )

  // Al abrir, dejar desplegado el camino hasta la categoría elegida
  useEffect(() => {
    if (abierto && valor) setExpandidas(new Set(rutaHasta(categorias, valor) ?? []))
  }, [abierto]) // eslint-disable-line react-hooks/exhaustive-deps

  // Cerrar con clic afuera o Escape
  useEffect(() => {
    if (!abierto) return
    const clicAfuera = (e: MouseEvent) => {
      if (!contenedorRef.current?.contains(e.target as Node)) setAbierto(false)
    }
    const escape = (e: KeyboardEvent) => { if (e.key === 'Escape') setAbierto(false) }
    document.addEventListener('mousedown', clicAfuera)
    document.addEventListener('keydown', escape)
    return () => {
      document.removeEventListener('mousedown', clicAfuera)
      document.removeEventListener('keydown', escape)
    }
  }, [abierto])

  const alternar = (id: number) =>
    setExpandidas((prev) => {
      const s = new Set(prev)
      if (s.has(id)) s.delete(id)
      else s.add(id)
      return s
    })

  const elegir = (id: number | undefined) => {
    onCambiar(id)
    setAbierto(false)
  }

  const renderNivel = (lista: Categoria[], nivel: number) =>
    lista.map((c) => {
      const tieneHijas = (c.subcategorias?.length ?? 0) > 0
      const expandida = expandidas.has(c.id)
      const seleccionada = c.id === valor
      return (
        <li key={c.id}>
          <div
            className={clsx(
              'flex items-center rounded-md text-sm',
              seleccionada ? 'bg-glam-50 text-glam-700 font-medium' : 'text-gray-700 hover:bg-gray-50'
            )}
            style={{ paddingLeft: nivel * 16 }}
          >
            {tieneHijas ? (
              <button type="button" onClick={() => alternar(c.id)}
                aria-label={expandida ? `Cerrar ${c.nombre}` : `Abrir ${c.nombre}`}
                className="p-1.5 text-gray-400 hover:text-glam-600 shrink-0">
                {expandida ? <ChevronDown className="w-4 h-4" /> : <ChevronRight className="w-4 h-4" />}
              </button>
            ) : (
              <span className="w-7 shrink-0" />
            )}
            <button type="button" onClick={() => elegir(c.id)} className="flex-1 text-left py-1.5 pr-2 flex items-center gap-2">
              <span className="truncate">{c.nombre}</span>
              {seleccionada && <Check className="w-4 h-4 ml-auto shrink-0" />}
            </button>
          </div>
          {tieneHijas && expandida && <ul>{renderNivel(c.subcategorias!, nivel + 1)}</ul>}
        </li>
      )
    })

  return (
    <div ref={contenedorRef} className={clsx('relative', className)}>
      <button type="button" onClick={() => setAbierto((a) => !a)}
        className="input w-full flex items-center justify-between gap-2 text-left" aria-haspopup="tree" aria-expanded={abierto}>
        <span className="truncate">{nombreSeleccionado ?? 'Todas las categorías'}</span>
        <ChevronDown className={clsx('w-4 h-4 text-gray-400 shrink-0 transition-transform', abierto && 'rotate-180')} />
      </button>

      {abierto && (
        <div className="absolute z-30 mt-1 w-72 max-w-[calc(100vw-2rem)] right-0 sm:left-0 sm:right-auto bg-white border border-gray-100 rounded-xl shadow-lg p-1.5 max-h-96 overflow-y-auto">
          <ul role="tree">
            <li>
              <button type="button" onClick={() => elegir(undefined)}
                className={clsx('w-full text-left px-2.5 py-1.5 rounded-md text-sm flex items-center',
                  !valor ? 'bg-glam-50 text-glam-700 font-medium' : 'text-gray-700 hover:bg-gray-50')}>
                Todas las categorías
                {!valor && <Check className="w-4 h-4 ml-auto" />}
              </button>
            </li>
            {renderNivel(categorias, 0)}
          </ul>
        </div>
      )}
    </div>
  )
}
