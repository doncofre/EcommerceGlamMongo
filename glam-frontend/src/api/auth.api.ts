import { api } from './axiosConfig'
import type {
  LoginRequest,
  LoginResponse,
  RegistroRequest,
  Usuario,
  DireccionEnvio,
  CrearDireccionRequest,
} from '../types/auth.types'

// =============================================
// AUTH API
// Funciones para autenticación y perfil de usuario
// =============================================

// Iniciar sesión. Devuelve los tokens y datos del usuario.
export const login = async (datos: LoginRequest): Promise<LoginResponse> => {
  const response = await api.post<LoginResponse>('/auth/login', datos)
  return response.data
}

// Iniciar sesión con Google (crea la cuenta si es la primera vez).
// credential = ID token que devuelve el botón de Google.
export const loginGoogle = async (credential: string): Promise<LoginResponse> => {
  const response = await api.post<LoginResponse>('/auth/google', { credential })
  return response.data
}

// Client ID público de Google (vacío = login con Google deshabilitado en la API).
export const getGoogleClientId = async (): Promise<string> => {
  const response = await api.get<{ clientId: string }>('/auth/google/config')
  return response.data.clientId ?? ''
}

// Registrar nuevo usuario (cliente público).
export const registrar = async (datos: RegistroRequest): Promise<LoginResponse> => {
  const response = await api.post<LoginResponse>('/auth/registro', datos)
  return response.data
}

// Cerrar sesión. Revoca el refresh token en el servidor.
export const cerrarSesion = async (): Promise<void> => {
  const refreshToken = localStorage.getItem('glam_refresh_token')
  await api.post('/auth/logout', JSON.stringify(refreshToken))
}

// Obtener datos del usuario autenticado.
export const getMiPerfil = async (): Promise<Usuario> => {
  const response = await api.get<Usuario>('/usuarios/perfil')
  return response.data
}

// Actualizar datos del perfil (nombre, apellido, DNI, teléfono).
export const actualizarPerfil = async (
  datos: Pick<Usuario, 'nombre' | 'apellido' | 'dni' | 'telefono'>
): Promise<Usuario> => {
  const response = await api.put<Usuario>('/usuarios/perfil', datos)
  return response.data
}

// =============================================
// DIRECCIONES DE ENVÍO
// =============================================

// Listar las direcciones de envío del usuario autenticado.
export const getMisDirecciones = async (): Promise<DireccionEnvio[]> => {
  const response = await api.get<DireccionEnvio[]>('/usuarios/direcciones')
  return response.data
}

// Agregar una nueva dirección de envío.
export const agregarDireccion = async (datos: CrearDireccionRequest): Promise<DireccionEnvio> => {
  const response = await api.post<DireccionEnvio>('/usuarios/direcciones', datos)
  return response.data
}

// Eliminar (soft delete) una dirección de envío.
export const eliminarDireccion = async (id: number): Promise<void> => {
  await api.delete(`/usuarios/direcciones/${id}`)
}

// Marcar una dirección como principal.
export const setDireccionPrincipal = async (id: number): Promise<void> => {
  await api.put(`/usuarios/direcciones/${id}/principal`)
}
