import { api } from './axiosConfig'
import type { Rol } from '../types/auth.types'

// =============================================
// API DE SESIONES (solo admin)
// Cada sesión es un refresh token activo guardado en la base.
// =============================================

export interface Sesion {
  id: number
  usuarioId: number
  usuario: string
  email: string
  rol: Rol
  fechaCreacion: string
  fechaExpiracion: string
  esSesionActual: boolean
}

export async function getSesionesActivas(): Promise<Sesion[]> {
  const { data } = await api.get<Sesion[]>('/sesiones')
  return data
}

export async function revocarSesion(id: number): Promise<void> {
  await api.delete(`/sesiones/${id}`)
}

export async function revocarSesionesDeUsuario(usuarioId: number): Promise<void> {
  await api.delete(`/sesiones/usuario/${usuarioId}`)
}
