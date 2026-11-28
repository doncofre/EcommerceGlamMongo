// =============================================
// TIPOS DE DESCUENTOS Y CUPONES
// =============================================

export interface ResultadoDescuento {
  porcentajeDescuentoPrincipal: number
  origenDescuento?: string
  porcentajeCupon: number
  codigoCupon?: string
  porcentajeTotal: number
  montoFinal: number
}

export interface Cupon {
  id: number
  codigo: string
  porcentaje: number
  usoMaximo?: number
  usoActual: number
  fechaFin?: string
  activo: boolean
}

/** DTO de salida del backend (incluye nombres de relaciones) */
export interface Descuento {
  id: number
  descripcion: string
  porcentaje: number
  tipoDescuentoId: number
  tipoDescuento: string
  // Detalle de a qué aplica (solo uno de estos tendrá valor según el tipo)
  categoriaId?: number
  categoria?: string
  tipoUsuarioId?: number
  tipoUsuario?: string
  metodoPagoId?: number
  metodoPago?: string
  curso?: string
  fechaInicio?: string
  fechaFin?: string
  activo: boolean
}

/** DTO de entrada para crear un descuento (usa IDs, no nombres) */
export interface CrearDescuentoRequest {
  descripcion: string
  porcentaje: number
  tipoDescuentoId: number
  categoriaId?: number
  tipoUsuarioId?: number
  metodoPagoId?: number
  cursoId?: number
  fechaInicio?: string
  fechaFin?: string
}

// Tipos de descuento hardcodeados (son estáticos en el sistema)
export const TIPOS_DESCUENTO = [
  { id: 1, nombre: 'Global (para todos)' },
  { id: 2, nombre: 'Por categoría de producto' },
  { id: 3, nombre: 'Por tipo de cliente' },
  { id: 5, nombre: 'Por método de pago' },
] as const

// Tipos de usuario/cliente disponibles
export const TIPOS_USUARIO = [
  { id: 3, nombre: 'Mayorista' },
  { id: 4, nombre: 'Minorista' },
  { id: 5, nombre: 'Cliente Habitual' },
] as const
