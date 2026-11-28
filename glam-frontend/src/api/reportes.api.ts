import { api } from './axiosConfig'

// =============================================
// REPORTES API
// Solo accesible para Admin/Empleado
// =============================================

export interface ResumenDashboard {
  ventasHoy: number
  ventasSemana: number
  ventasMes: number
  ticketPromedio: number
  ventasPendientes: number
  productosSinStock: number
}

export interface ProductoVendido {
  productoId: number
  nombre: string
  cantidadVendida: number
  totalGenerado: number
}

export interface VentaPorMes {
  año: number
  mes: number
  nombreMes: string
  cantidadVentas: number
  montoTotal: number
}

export interface GastoPorMes {
  mes: number
  nombreMes: string
  total: number
  cantidadCompras: number
}

export interface GastosResumen {
  año: number
  totalAnual: number
  porMes: GastoPorMes[]
}

export interface VentaPorMetodoPago {
  metodoPago: string
  cantidadVentas: number
  monto: number
}

export interface EstadisticasVentas {
  desde: string
  hasta: string
  totalVentas: number
  montoTotal: number
  ticketPromedio: number
  ventasCompletadas: number
  ventasPendientes: number
  ventasCanceladas: number
  porMetodoPago: VentaPorMetodoPago[]
  porMes: VentaPorMes[]
}

export interface ClienteRanking {
  usuarioId: number
  nombre: string
  email: string
  cantidadCompras: number
  totalGastado: number
}

export interface PaginaClientes {
  items: ClienteRanking[]
  totalItems: number
  pagina: number
  porPagina: number
  totalPaginas: number
}

// =============================================
// ENDPOINTS
// =============================================

export const getResumenDashboard = async (): Promise<ResumenDashboard> => {
  const response = await api.get<ResumenDashboard>('/reportes/dashboard')
  return response.data
}

export const getProductosMasVendidos = async (
  fechaDesde?: string,
  fechaHasta?: string,
  top = 10
): Promise<ProductoVendido[]> => {
  const desde = fechaDesde ?? new Date(new Date().getFullYear(), 0, 1).toISOString()
  const hasta = fechaHasta ?? new Date().toISOString()
  const response = await api.get<ProductoVendido[]>('/reportes/productos-mas-vendidos', {
    params: { desde, hasta, top },
  })
  return response.data
}

export const getClientesRanking = async (pagina = 1, porPagina = 20): Promise<PaginaClientes> => {
  const response = await api.get<PaginaClientes>('/reportes/clientes-ranking', {
    params: { pagina, porPagina },
  })
  return response.data
}

export const getEstadisticas = async (desde: string, hasta: string): Promise<EstadisticasVentas> => {
  const response = await api.get<EstadisticasVentas>('/reportes/estadisticas', {
    params: { desde, hasta },
  })
  return response.data
}

export const getVentasAnuales = async (año?: number): Promise<VentaPorMes[]> => {
  const response = await api.get<VentaPorMes[]>('/reportes/ventas-anuales', {
    params: { año: año ?? new Date().getFullYear() },
  })
  return response.data
}

export const getGastosAnuales = async (año?: number): Promise<GastosResumen> => {
  const response = await api.get<GastosResumen>('/reportes/gastos-anuales', {
    params: { año: año ?? new Date().getFullYear() },
  })
  return response.data
}

// Compatibilidad — usa el ranking paginado internamente
export const getClientesTop = async (top = 10): Promise<ClienteRanking[]> => {
  const data = await getClientesRanking(1, top)
  return data.items
}
