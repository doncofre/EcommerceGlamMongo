import { api } from './axiosConfig'

// =============================================
// COMPRAS API (Ingreso de mercadería)
// Solo accesible para Admin/Empleado
// =============================================

// Detalle de un ítem en la compra al proveedor
export interface DetalleCompraItem {
  productoId: number
  cantidad: number
  precioUnitario: number
}

// Request para registrar una compra/ingreso
export interface CrearCompraRequest {
  proveedorId?: number
  observaciones?: string
  detalles: DetalleCompraItem[]
}

// Compra registrada
export interface Compra {
  id: number
  proveedorNombre?: string
  fechaCompra: string
  total: number
  origenCarga?: string
  observaciones?: string
  detalles: {
    id: number
    productoNombre: string
    cantidad: number
    precioUnitario: number
    subtotal: number
  }[]
}

// Resumen para la lista de compras
export interface CompraResumen {
  id: number
  proveedorNombre?: string
  fechaCompra: string
  total: number
  cantidadProductos: number
}

// Filtros para listar compras
export interface FiltrosCompra {
  proveedorId?: number
  fechaDesde?: string
  fechaHasta?: string
  pagina?: number
  porPagina?: number
}

export interface PaginaCompras {
  items: CompraResumen[]
  totalItems: number
  pagina: number
  porPagina: number
  totalPaginas: number
}

// Registrar ingreso manual de mercadería (carga de stock).
export const crearCompra = async (datos: CrearCompraRequest): Promise<Compra> => {
  const response = await api.post<Compra>('/compras', datos)
  return response.data
}

// Listar historial de compras/ingresos con filtros.
export const getCompras = async (filtros: FiltrosCompra = {}): Promise<PaginaCompras> => {
  const response = await api.get<PaginaCompras>('/compras', { params: filtros })
  return response.data
}

// Obtener detalle de una compra específica.
export const getCompra = async (id: number): Promise<Compra> => {
  const response = await api.get<Compra>(`/compras/${id}`)
  return response.data
}
