import { forwardRef, type InputHTMLAttributes } from 'react'
import { clsx } from 'clsx'

// =============================================
// INPUT COMPONENT
// Campo de texto reutilizable con label y error.
// =============================================

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string
  error?: string
  helper?: string // texto de ayuda bajo el campo
}

// forwardRef permite que react-hook-form funcione directamente con este Input
export const Input = forwardRef<HTMLInputElement, InputProps>(
  ({ label, error, helper, className, id, ...props }, ref) => {
    // Generar un id automático si no se pasa uno (para asociar label e input)
    const inputId = id ?? `input-${props.name}`

    return (
      <div className="flex flex-col gap-1">
        {label && (
          <label htmlFor={inputId} className="text-sm font-medium text-gray-700">
            {label}
            {props.required && <span className="text-red-500 ml-1">*</span>}
          </label>
        )}

        <input
          ref={ref}
          id={inputId}
          className={clsx(
            'input', // clase definida en index.css
            error && 'border-red-500 focus:ring-red-500',
            className
          )}
          {...props}
        />

        {/* Mensaje de error */}
        {error && <p className="text-xs text-red-600">{error}</p>}

        {/* Texto de ayuda (solo si no hay error) */}
        {helper && !error && <p className="text-xs text-gray-500">{helper}</p>}
      </div>
    )
  }
)

Input.displayName = 'Input'
