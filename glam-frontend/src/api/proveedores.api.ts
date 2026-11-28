import { api } from './axiosConfig'

// =============================================
// PROVEEDORES API (solo admin)
// =============================================

export interface Proveedor {
  id: number
  nombre: string
  telefono?: string
  email?: string
}

export const getProveedores = async (): Promise<Proveedor[]> => {
  const response = await api.get<Proveedor[]>('/proveedores')
  return response.data
}

// Si ya existe uno con el mismo nombre, la API devuelve ese.
export const crearProveedor = async (datos: { nombre: string; telefono?: string; email?: string }): Promise<Proveedor> => {
  const response = await api.post<Proveedor>('/proveedores', datos)
  return response.data
}
