import { api } from './axiosConfig'
import type { ResultadoDescuento, Cupon, Descuento, CrearDescuentoRequest } from '../types/descuento.types'
import type { PaginaApi } from '../types/paginacion.types'

// =============================================
// DESCUENTOS API
// =============================================

export interface CalcularDescuentoRequest {
  montoBase: number
  codigoCupon?: string
  categoriaId?: number
  tipoUsuarioId?: number   // Tipo de cliente (1=Admin,2=Empleado,3=Mayorista,4=Minorista,5=Habitual)
  metodoPagoId?: number    // Para descuentos automáticos por método de pago
}

// Calcular el descuento que aplica a una compra.
export const calcularDescuento = async (
  datos: CalcularDescuentoRequest
): Promise<ResultadoDescuento> => {
  const response = await api.post<ResultadoDescuento>('/descuentos/calcular', datos)
  return response.data
}

// Validar si un código de cupón es válido (sin aplicarlo).
export const validarCupon = async (codigo: string): Promise<Cupon | null> => {
  try {
    const response = await api.get<Cupon>(`/descuentos/cupones/validar/${codigo}`)
    return response.data
  } catch {
    return null
  }
}

// =============================================
// ADMINISTRACIÓN DE DESCUENTOS (Admin/Empleado)
// =============================================

export const getDescuentos = async (): Promise<Descuento[]> => {
  const response = await api.get<Descuento[]>('/descuentos')
  return response.data
}

// Obtener una página de descuentos (del más nuevo al más antiguo).
export const getDescuentosPaginados = async (page: number, limit: number): Promise<PaginaApi<Descuento>> => {
  const response = await api.get<PaginaApi<Descuento>>('/descuentos', { params: { page, limit } })
  return response.data
}

// Crear un nuevo descuento usando IDs para las relaciones (no nombres de texto)
export const crearDescuento = async (datos: CrearDescuentoRequest): Promise<Descuento> => {
  const response = await api.post<Descuento>('/descuentos', datos)
  return response.data
}

// Modificar un descuento existente (PUT reemplaza todos los campos).
export const actualizarDescuento = async (id: number, datos: CrearDescuentoRequest): Promise<Descuento> => {
  const response = await api.put<Descuento>(`/descuentos/${id}`, datos)
  return response.data
}

export const eliminarDescuento = async (id: number): Promise<void> => {
  await api.delete(`/descuentos/${id}`)
}

// =============================================
// ADMINISTRACIÓN DE CUPONES
// =============================================

export const getCupones = async (): Promise<Cupon[]> => {
  const response = await api.get<Cupon[]>('/descuentos/cupones')
  return response.data
}

export interface CrearCuponRequest {
  codigo: string
  porcentaje: number
  usoMaximo?: number
  fechaInicio?: string
  fechaFin?: string
}

export const crearCupon = async (datos: CrearCuponRequest): Promise<Cupon> => {
  const response = await api.post<Cupon>('/descuentos/cupones', datos)
  return response.data
}

export const eliminarCupon = async (id: number): Promise<void> => {
  await api.delete(`/descuentos/cupones/${id}`)
}
