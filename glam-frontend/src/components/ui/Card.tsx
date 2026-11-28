import { type HTMLAttributes } from 'react'
import { clsx } from 'clsx'

// =============================================
// CARD COMPONENT
// Contenedor con sombra y bordes redondeados.
// =============================================

interface CardProps extends HTMLAttributes<HTMLDivElement> {
  padding?: 'sm' | 'md' | 'lg' | 'none'
}

export function Card({ children, padding = 'md', className, ...props }: CardProps) {
  const estilosPadding = {
    none: '',
    sm: 'p-4',
    md: 'p-6',
    lg: 'p-8',
  }

  return (
    <div
      className={clsx('card', estilosPadding[padding], className)} // .card definido en index.css
      {...props}
    >
      {children}
    </div>
  )
}

// Sub-componentes para estructura interna de la card
export function CardHeader({ children, className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return (
    <div className={clsx('mb-4', className)} {...props}>
      {children}
    </div>
  )
}

export function CardTitle({ children, className, ...props }: HTMLAttributes<HTMLHeadingElement>) {
  return (
    <h3 className={clsx('text-lg font-semibold text-gray-900', className)} {...props}>
      {children}
    </h3>
  )
}

export function CardBody({ children, className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return (
    <div className={clsx(className)} {...props}>
      {children}
    </div>
  )
}
