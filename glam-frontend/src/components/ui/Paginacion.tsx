import { Button } from './Button'

// =============================================
// PAGINACIÓN
// Controles "Anterior / Siguiente" para listados paginados.
// No se muestra si hay una sola página.
// =============================================

interface PaginacionProps {
  pagina: number
  totalPaginas: number
  totalItems?: number
  onCambiar: (pagina: number) => void
  className?: string
}

export function Paginacion({ pagina, totalPaginas, totalItems, onCambiar, className = '' }: PaginacionProps) {
  if (totalPaginas <= 1) return null

  return (
    <div className={`flex flex-wrap items-center justify-center gap-2 ${className}`}>
      <Button variante="secondary" tamaño="sm" disabled={pagina <= 1} onClick={() => onCambiar(pagina - 1)}>
        ← Anterior
      </Button>
      <span className="text-sm text-gray-500 px-3">
        Página {pagina} de {totalPaginas}
        {totalItems !== undefined && <span className="text-gray-400"> · {totalItems} en total</span>}
      </span>
      <Button variante="secondary" tamaño="sm" disabled={pagina >= totalPaginas} onClick={() => onCambiar(pagina + 1)}>
        Siguiente →
      </Button>
    </div>
  )
}
