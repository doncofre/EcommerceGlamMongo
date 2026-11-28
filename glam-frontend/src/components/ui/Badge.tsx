import { type HTMLAttributes } from 'react'
import { clsx } from 'clsx'

// =============================================
// BADGE COMPONENT
// Etiqueta pequeña de color para estados y categorías.
// =============================================

interface BadgeProps extends HTMLAttributes<HTMLSpanElement> {
  variante?: 'default' | 'success' | 'warning' | 'danger' | 'info'
}

export function Badge({ children, variante = 'default', className, ...props }: BadgeProps) {
  const estilos = {
    default: 'bg-glam-100 text-glam-700',
    success: 'bg-green-100 text-green-700',
    warning: 'bg-yellow-100 text-yellow-700',
    danger: 'bg-red-100 text-red-700',
    info: 'bg-blue-100 text-blue-700',
  }

  return (
    <span
      className={clsx(
        'inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium',
        estilos[variante],
        className
      )}
      {...props}
    >
      {children}
    </span>
  )
}

// Helper para obtener la variante de badge según el estado de una venta
export function badgeDeEstadoVenta(estadoId: number): BadgeProps['variante'] {
  switch (estadoId) {
    case 1: return 'warning'  // Pendiente
    case 2: return 'success'  // Completada
    case 3: return 'danger'   // Cancelada
    case 4: return 'info'     // Reembolsada
    default: return 'default'
  }
}

// Helper para obtener la variante de badge según el estado de un pago
export function badgeDeEstadoPago(estadoId: number): BadgeProps['variante'] {
  switch (estadoId) {
    case 1: return 'warning'  // Pendiente
    case 2: return 'success'  // Aprobado
    case 3: return 'danger'   // Rechazado
    case 4: return 'info'     // Reembolsado
    default: return 'default'
  }
}
