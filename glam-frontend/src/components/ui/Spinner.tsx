import { clsx } from 'clsx'

// =============================================
// SPINNER COMPONENT
// Indicador de carga circular.
// =============================================

interface SpinnerProps {
  tamaño?: 'sm' | 'md' | 'lg'
  className?: string
}

export function Spinner({ tamaño = 'md', className }: SpinnerProps) {
  const tamaños = {
    sm: 'h-4 w-4',
    md: 'h-8 w-8',
    lg: 'h-12 w-12',
  }

  return (
    <svg
      className={clsx('animate-spin text-glam-500', tamaños[tamaño], className)}
      fill="none"
      viewBox="0 0 24 24"
    >
      <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
      <path
        className="opacity-75"
        fill="currentColor"
        d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"
      />
    </svg>
  )
}

// Pantalla completa de carga (para rutas que están cargando datos)
export function PantallaCarga() {
  return (
    <div className="min-h-screen flex items-center justify-center">
      <Spinner tamaño="lg" />
    </div>
  )
}
