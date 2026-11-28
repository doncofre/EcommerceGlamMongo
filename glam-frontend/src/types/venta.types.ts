// =============================================
// TIPOS DE VENTAS Y PAGOS
// =============================================

export interface ItemCarrito {
  productoId: number
  nombre?: string
  variante?: string
  imagenUrl?: string
  precioVenta?: number
  precioUnitario: number
  descuento?: number
  cantidad: number
}

export interface CrearVentaRequest {
  usuarioId?: number
  esVentaLocal?: boolean
  codigoCupon?: string
  observaciones?: string
  metodoPagoId: number
  descuentoManual?: number  // 0-100, descuento especial aplicado por el vendedor
  direccionEnvioId?: number
  // productoId null = ítem libre (servicio o concepto no cargado), con descripción y precio
  items: { productoId?: number | null; cantidad: number; descripcion?: string; precioUnitario?: number }[]
}

export interface DetalleVenta {
  productoId?: number | null
  nombreProducto?: string
  cantidad: number
  precioVenta: number
  descuento?: number
  subtotal: number
}

export interface PagoResumen {
  id: number
  metodoPago: string
  estadoPago: string
  monto: number
  fechaPago: string
}

export interface EnvioVenta {
  id: number
  estadoEnvioId: number
  estadoEnvio: string
  nroSeguimiento?: string
  fechaEstimada?: string
  fechaEntrega?: string
  // Dirección de destino
  calle?: string
  ciudad?: string
  provincia?: string
  codigoPostal?: string
  piso?: string
}

export interface Venta {
  id: number
  fechaVenta: string
  total: number
  estadoVentaId: number
  estadoVenta: string
  esVentaLocal: boolean
  nombreCliente?: string
  subtotal: number
  descuentoPrincipal?: number
  origenDescuento?: string
  descuentoCupon?: number
  codigoCupon?: string
  observaciones?: string
  detalles: DetalleVenta[]
  pagos: PagoResumen[]
  envio?: EnvioVenta
}

/** Versión simplificada para el historial */
export interface VentaListado {
  id: number
  fechaVenta: string
  total: number
  estadoVentaId: number
  estadoVenta: string
  esVentaLocal: boolean
  nombreCliente?: string
  cantidadItems: number
}

export interface MetodoPago {
  id: number
  descripcion: string
}
