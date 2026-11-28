import { useEffect, type ReactNode } from 'react'
import { clsx } from 'clsx'

// =============================================
// MODAL COMPONENT
// Diálogo con overlay. Se cierra con Escape o clic en overlay.
// =============================================

interface ModalProps {
  abierto: boolean
  onCerrar: () => void
  titulo?: string
  children: ReactNode
  tamaño?: 'sm' | 'md' | 'lg' | 'xl'
}

export function Modal({ abierto, onCerrar, titulo, children, tamaño = 'md' }: ModalProps) {
  // Cerrar con tecla Escape
  useEffect(() => {
    const manejarEscape = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onCerrar()
    }
    if (abierto) document.addEventListener('keydown', manejarEscape)
    return () => document.removeEventListener('keydown', manejarEscape)
  }, [abierto, onCerrar])

  // Bloquear scroll del body mientras el modal está abierto
  useEffect(() => {
    if (abierto) {
      document.body.style.overflow = 'hidden'
    } else {
      document.body.style.overflow = ''
    }
    return () => {
      document.body.style.overflow = ''
    }
  }, [abierto])

  if (!abierto) return null

  const anchoModal = {
    sm: 'max-w-sm',
    md: 'max-w-md',
    lg: 'max-w-lg',
    xl: 'max-w-2xl',
  }

  return (
    // Overlay oscuro
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-3 sm:p-4 bg-black/50"
      onClick={onCerrar}
    >
      {/* Contenido del modal (detiene la propagación para no cerrar al hacer clic adentro) */}
      <div
        className={clsx(
          'bg-white shadow-xl w-full animate-fade-in flex flex-col',
          'rounded-xl max-h-[90vh]',
          anchoModal[tamaño]
        )}
        onClick={(e) => e.stopPropagation()}
      >
        {/* Header */}
        {titulo && (
          <div className="flex items-center justify-between px-4 sm:px-6 py-4 border-b border-gray-100 shrink-0">
            <h2 className="text-lg font-semibold text-gray-900">{titulo}</h2>
            <button
              onClick={onCerrar}
              className="text-gray-400 hover:text-gray-600 transition-colors"
              aria-label="Cerrar"
            >
              {/* Ícono X */}
              <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </div>
        )}

        {/* Cuerpo */}
        <div className="p-4 sm:p-6 overflow-y-auto">{children}</div>
      </div>
    </div>
  )
}
