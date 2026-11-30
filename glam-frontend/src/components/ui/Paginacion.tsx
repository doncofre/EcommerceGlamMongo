import { ChevronLeft, ChevronRight } from 'lucide-react'
import { clsx } from 'clsx'

// =============================================
// PAGINACIÓN
// Botones Anterior / Siguiente + números de página para saltar directo.
// Con muchas páginas muestra la primera, la última y las cercanas a la actual
// (ej: 1 … 4 5 6 … 12). No se muestra si hay una sola página.
// =============================================

interface PaginacionProps {
  pagina: number
  totalPaginas: number
  totalItems?: number
  onCambiar: (pagina: number) => void
  className?: string
}

/** Páginas a mostrar; null = "…" */
function paginasVisibles(actual: number, total: number): Array<number | null> {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1)

  const paginas = new Set([1, total, actual - 1, actual, actual + 1])
  if (actual <= 3) [2, 3, 4].forEach((p) => paginas.add(p))
  if (actual >= total - 2) [total - 3, total - 2, total - 1].forEach((p) => paginas.add(p))

  const ordenadas = [...paginas].filter((p) => p >= 1 && p <= total).sort((a, b) => a - b)
  const resultado: Array<number | null> = []
  ordenadas.forEach((p, i) => {
    if (i > 0 && p - ordenadas[i - 1] > 1) resultado.push(null)
    resultado.push(p)
  })
  return resultado
}

export function Paginacion({ pagina, totalPaginas, totalItems, onCambiar, className = '' }: PaginacionProps) {
  if (totalPaginas <= 1) return null

  const boton =
    'h-9 min-w-9 px-2 rounded-lg text-sm font-medium transition-colors focus:outline-none focus:ring-2 focus:ring-glam-300'

  return (
    <nav aria-label="Paginación" className={clsx('flex flex-col items-center gap-2', className)}>
      <div className="flex flex-wrap items-center justify-center gap-1">
        <button
          type="button"
          onClick={() => onCambiar(pagina - 1)}
          disabled={pagina <= 1}
          className={clsx(boton, 'flex items-center gap-1 text-gray-600 hover:bg-glam-50 disabled:opacity-40 disabled:hover:bg-transparent')}
          aria-label="Página anterior"
        >
          <ChevronLeft className="w-4 h-4" />
          <span className="hidden sm:inline">Anterior</span>
        </button>

        {paginasVisibles(pagina, totalPaginas).map((p, i) =>
          p === null ? (
            <span key={`sep-${i}`} className="px-1 text-gray-400 select-none">…</span>
          ) : (
            <button
              key={p}
              type="button"
              onClick={() => p !== pagina && onCambiar(p)}
              aria-current={p === pagina ? 'page' : undefined}
              className={clsx(
                boton,
                p === pagina
                  ? 'bg-glam-500 text-white shadow-sm'
                  : 'text-gray-700 border border-gray-200 bg-white hover:border-glam-300 hover:text-glam-600'
              )}
            >
              {p}
            </button>
          )
        )}

        <button
          type="button"
          onClick={() => onCambiar(pagina + 1)}
          disabled={pagina >= totalPaginas}
          className={clsx(boton, 'flex items-center gap-1 text-gray-600 hover:bg-glam-50 disabled:opacity-40 disabled:hover:bg-transparent')}
          aria-label="Página siguiente"
        >
          <span className="hidden sm:inline">Siguiente</span>
          <ChevronRight className="w-4 h-4" />
        </button>
      </div>
      {totalItems !== undefined && (
        <p className="text-xs text-gray-400">{totalItems} resultados en total</p>
      )}
    </nav>
  )
}
