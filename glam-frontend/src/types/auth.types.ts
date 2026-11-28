// =============================================
// TIPOS DE AUTENTICACIÓN Y USUARIOS
// =============================================

/** Rol de acceso: "admin" entra al panel de administración, "user" es el rol por defecto. */
export type Rol = 'admin' | 'user'

export interface Usuario {
  id: number
  nombre: string
  apellido: string
  email: string
  dni?: string
  telefono?: string
  tipoUsuarioId: number
  tipoUsuario: string
  rol?: Rol
  activo: boolean
  fechaCreacion: string
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegistroRequest {
  nombre: string
  apellido: string
  dni: string
  email: string
  telefono?: string
  password: string
  tipoUsuarioId?: number
}

export interface LoginResponse {
  token: string
  refreshToken: string
  expiracion: string
  usuario: Usuario
}

export interface DireccionEnvio {
  id: number
  provincia: string
  ciudad: string
  calle: string
  piso?: string
  codigoPostal: string
  esPrincipal: boolean
}

export interface CrearDireccionRequest {
  provincia: string
  ciudad: string
  calle: string
  piso?: string
  codigoPostal: string
  esPrincipal: boolean
}
