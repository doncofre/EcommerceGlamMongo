// =============================================
// TIPOS DE PRODUCTOS Y CATEGORÍAS
// =============================================

export interface Producto {
  id: number
  categoriaId: number
  categoria: string
  proveedorId?: number
  proveedor?: string
  nombre?: string
  marca?: string
  codigoBarra?: string
  variante?: string
  descripcion?: string
  imagenUrl?: string
  costo?: number
  precioVenta: number
  descuento?: number
  stock: number
  activo: boolean
  fechaCreacion: string
  fechaModificacion?: string
}

/** Versión simplificada para listados, búsquedas y gestión admin */
export interface ProductoListado {
  id: number
  categoriaId: number
  categoriaNombre: string
  nombre?: string
  marca?: string
  codigoBarra?: string
  variante?: string
  descripcion?: string
  imagenUrl?: string
  costo?: number
  precioVenta: number
  descuento?: number
  stock: number
  activo: boolean
  fechaCreacion?: string
}

export interface CrearProductoRequest {
  categoriaId: number
  proveedorId?: number
  nombre?: string
  marca?: string
  codigoBarra?: string
  variante?: string
  descripcion?: string
  imagenUrl?: string
  costo?: number
  precioVenta: number
  descuento?: number
  stock: number
}

export interface Categoria {
  id: number
  nombre: string
  /** Descripción interna: el backend solo la envía a usuarios admin */
  descripcion?: string
  categoriaPadreId?: number
  subcategorias?: Categoria[]
  activo: boolean
}
