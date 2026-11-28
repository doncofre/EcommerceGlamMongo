import { type ButtonHTMLAttributes } from 'react'
import { clsx } from 'clsx'

// =============================================
// BUTTON COMPONENT
// Botón reutilizable con variantes de estilo.
// =============================================

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variante?: 'primary' | 'secondary' | 'danger' | 'ghost'
  tamaño?: 'sm' | 'md' | 'lg'
  cargando?: boolean
}

export function Button({
  children,
  variante = 'primary',
  tamaño = 'md',
  cargando = false,
  disabled,
  className,
  ...props
}: ButtonProps) {
  const estilosBase =
    'inline-flex items-center justify-center font-medium rounded-lg transition-colors focus:outline-none focus:ring-2 focus:ring-offset-2 disabled:opacity-50 disabled:cursor-not-allowed'

  const estilosVariante = {
    primary: 'bg-glam-500 text-white hover:bg-glam-600 focus:ring-glam-500',
    secondary: 'border border-glam-300 text-glam-700 hover:bg-glam-50 focus:ring-glam-300',
    danger: 'bg-red-500 text-white hover:bg-red-600 focus:ring-red-500',
    ghost: 'text-glam-600 hover:bg-glam-50 focus:ring-glam-300',
  }

  const estilosTamaño = {
    sm: 'text-sm px-3 py-1.5 gap-1.5',
    md: 'text-sm px-4 py-2 gap-2',
    lg: 'text-base px-6 py-3 gap-2',
  }

  return (
    <button
      className={clsx(
        estilosBase,
        estilosVariante[variante],
        estilosTamaño[tamaño],
        className
      )}
      disabled={disabled || cargando}
      {...props}
    >
      {/* Spinner de carga */}
      {cargando && (
        <svg className="animate-spin h-4 w-4" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
          <path
            className="opacity-75"
            fill="currentColor"
            d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"
          />
        </svg>
      )}
      {children}
    </button>
  )
}
