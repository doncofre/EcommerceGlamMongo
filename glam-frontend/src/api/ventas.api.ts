import { api } from './axiosConfig'
import type { CrearVentaRequest, Venta, VentaListado, MetodoPago } from '../types/venta.types'

// =============================================
// VENTAS API
// =============================================

// Filtros para listar ventas (admin/empleado)
export interface FiltrosVenta {
  fechaDesde?: string  // ISO date
  fechaHasta?: string
  estadoId?: number
  usuarioId?: number
  pagina?: number
  porPagina?: number
}

export interface PaginaVentas {
  items: VentaListado[]
  totalItems: number
  pagina: number
  porPagina: number
  totalPaginas: number
}

// =============================================
// CREAR VENTA
// Endpoint público: permite ventas anónimas (en local) y de usuarios registrados.
// =============================================

// Crear una venta nueva. El servidor calcula descuentos y registra el pago.
export const crearVenta = async (datos: CrearVentaRequest): Promise<Venta> => {
  const response = await api.post<Venta>('/ventas', datos)
  return response.data
}

// =============================================
// VENTAS DEL USUARIO AUTENTICADO
// =============================================

// Obtener historial de compras del usuario logueado.
export const getMisVentas = async (): Promise<VentaListado[]> => {
  const response = await api.get<VentaListado[]>('/ventas/mis-ventas')
  return response.data
}

// Obtener detalle de una venta propia.
export const getMiVenta = async (id: number): Promise<Venta> => {
  const response = await api.get<Venta>(`/ventas/${id}/detalle`)
  return response.data
}

// =============================================
// ADMINISTRACIÓN DE VENTAS (Admin/Empleado)
// =============================================

// Listar todas las ventas con filtros.
export const getVentas = async (filtros: FiltrosVenta = {}): Promise<PaginaVentas> => {
  const response = await api.get<PaginaVentas>('/ventas', { params: filtros })
  return response.data
}

// Obtener detalle completo de cualquier venta.
export const getVenta = async (id: number): Promise<Venta> => {
  const response = await api.get<Venta>(`/ventas/${id}`)
  return response.data
}

// Cancelar una venta.
export const cancelarVenta = async (id: number, motivo?: string): Promise<void> => {
  await api.patch(`/ventas/${id}/cancelar`, { motivo })
}

// Marcar una venta como reembolsada.
export const reembolsarVenta = async (id: number): Promise<void> => {
  await api.patch(`/ventas/${id}/reembolsar`)
}

// Actualiza el estado del envío de una venta.
// estadoEnvioId: 1=Preparando, 2=Despachado, 3=Entregado, 4=Cancelado
export const actualizarEstadoEnvio = async (
  ventaId: number,
  datos: { estadoEnvioId: number; nroSeguimiento?: string; fechaEstimada?: string }
): Promise<Venta> => {
  const response = await api.patch<Venta>(`/ventas/${ventaId}/envio/estado`, datos)
  return response.data
}

// =============================================
// MÉTODOS DE PAGO
// =============================================

// Listar los métodos de pago habilitados para compras ONLINE.
// El admin puede deshabilitar métodos desde Configuración.
export const getMetodosPago = async (): Promise<MetodoPago[]> => {
  const response = await api.get<MetodoPago[]>('/pagos/metodos')
  return response.data
}

// Listar TODOS los métodos de pago (incluidos los deshabilitados online).
// Usar en ventas presenciales (NuevaVenta) donde el filtro online no aplica.
export const getMetodosPagoTodos = async (): Promise<MetodoPago[]> => {
  const response = await api.get<{ id: number; descripcion: string; habilitadoOnline: boolean }[]>('/pagos/metodos/admin')
  // Mapea al mismo tipo MetodoPago que usa el resto del sistema
  return response.data.map(m => ({ id: m.id, descripcion: m.descripcion }))
}

// =============================================
// MERCADO PAGO
// =============================================

// Crear una preferencia de pago en MercadoPago.
// Devuelve la URL de pago para redirigir al usuario.
export const crearPreferenciaMercadoPago = async (ventaId: number): Promise<{ urlPago: string }> => {
  const response = await api.post<{ urlPago: string }>(`/pagos/mercadopago/preferencia/${ventaId}`)
  return response.data
}

export type EstadoPagoMercadoPago = 'approved' | 'pending' | 'rejected'

// Confirmar el resultado de un pago al volver de MercadoPago.
// El backend consulta el pago en MercadoPago y actualiza la venta.
export const confirmarPagoMercadoPago = async (
  paymentId: string
): Promise<{ ventaId: number; estado: EstadoPagoMercadoPago }> => {
  const response = await api.post<{ ventaId: number; estado: EstadoPagoMercadoPago }>(
    `/pagos/mercadopago/confirmar/${encodeURIComponent(paymentId)}`
  )
  return response.data
}
