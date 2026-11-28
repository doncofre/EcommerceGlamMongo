import { createContext, useState, useEffect, useCallback, type ReactNode } from 'react'
import type { Usuario, LoginRequest, RegistroRequest, LoginResponse, Rol } from '../types/auth.types'
import { login as apiLogin, loginGoogle as apiLoginGoogle, registrar as apiRegistrar, cerrarSesion as apiLogout } from '../api/auth.api'

// =============================================
// AUTH CONTEXT
// Maneja el estado global del usuario autenticado.
// Persiste los tokens en localStorage.
// =============================================

interface AuthContextType {
  usuario: Usuario | null
  cargando: boolean
  login: (datos: LoginRequest) => Promise<void>
  loginConGoogle: (credential: string) => Promise<void>
  /** Reemplaza los datos del usuario logueado (ej. después de editar el perfil) */
  actualizarUsuario: (usuario: Usuario) => void
  registrar: (datos: RegistroRequest) => Promise<void>
  logout: () => Promise<void>
  estaAutenticado: boolean
  rol: Rol | null
  esRolAdmin: boolean
  esAdmin: boolean
  esEmpleado: boolean
}

// El contexto empieza vacío (sin usuario).
export const AuthContext = createContext<AuthContextType>({} as AuthContextType)

interface Props {
  children: ReactNode
}

// Claves de localStorage para los tokens y datos del usuario
const KEYS = {
  token: 'glam_token',
  refreshToken: 'glam_refresh_token',
  usuario: 'glam_usuario',
}

export function AuthProvider({ children }: Props) {
  // Intentar recuperar el usuario desde localStorage al iniciar
  const [usuario, setUsuario] = useState<Usuario | null>(() => {
    try {
      const guardado = localStorage.getItem(KEYS.usuario)
      return guardado ? (JSON.parse(guardado) as Usuario) : null
    } catch {
      return null
    }
  })

  // cargando = true mientras se verifica la sesión al iniciar la app
  const [cargando, setCargando] = useState(true)

  // Al montar, verificar si el token guardado sigue siendo válido.
  // Si no hay token, simplemente marcamos que terminó de cargar.
  useEffect(() => {
    const token = localStorage.getItem(KEYS.token)
    if (!token) {
      setCargando(false)
      return
    }
    // Si hay token y usuario guardado, los usamos directamente.
    // El interceptor de axios renovará el token si expiró.
    setCargando(false)
  }, [])

  // Guardar los datos de la respuesta de login/registro en localStorage y estado.
  const guardarSesion = useCallback((respuesta: LoginResponse) => {
    localStorage.setItem(KEYS.token, respuesta.token)
    localStorage.setItem(KEYS.refreshToken, respuesta.refreshToken)
    localStorage.setItem(KEYS.usuario, JSON.stringify(respuesta.usuario))
    setUsuario(respuesta.usuario)
  }, [])

  // Limpiar toda la sesión del localStorage y el estado.
  const limpiarSesion = useCallback(() => {
    localStorage.removeItem(KEYS.token)
    localStorage.removeItem(KEYS.refreshToken)
    localStorage.removeItem(KEYS.usuario)
    setUsuario(null)
  }, [])

  // Iniciar sesión con email y contraseña.
  const login = useCallback(async (datos: LoginRequest) => {
    const respuesta = await apiLogin(datos)
    guardarSesion(respuesta)
  }, [guardarSesion])

  // Iniciar sesión con Google (si es la primera vez, la API crea la cuenta).
  const loginConGoogle = useCallback(async (credential: string) => {
    const respuesta = await apiLoginGoogle(credential)
    guardarSesion(respuesta)
  }, [guardarSesion])

  const actualizarUsuario = useCallback((u: Usuario) => {
    localStorage.setItem(KEYS.usuario, JSON.stringify(u))
    setUsuario(u)
  }, [])

  // Registrar nuevo usuario.
  // No inicia sesión automáticamente: el usuario debe confirmar su email primero.
  // El componente Registro.tsx maneja el estado post-registro visualmente.
  const registrar = useCallback(async (datos: RegistroRequest) => {
    await apiRegistrar(datos)
  }, [])

  // Cerrar sesión: notificar al servidor y limpiar localmente.
  const logout = useCallback(async () => {
    try {
      await apiLogout()
    } catch {
      // Si falla el endpoint, igual limpiamos localmente
    } finally {
      limpiarSesion()
    }
  }, [limpiarSesion])

  // Constantes derivadas para simplificar condiciones en componentes
  const estaAutenticado = usuario !== null
  // Rol de acceso que define permisos: "admin" (Administrador/Empleado) o "user" (resto).
  // Si el usuario guardado es de una versión vieja sin "rol", se deriva del tipo.
  const rol: Rol | null = usuario
    ? usuario.rol ?? ([1, 2].includes(usuario.tipoUsuarioId) ? 'admin' : 'user')
    : null
  const esRolAdmin = rol === 'admin'
  // TipoUsuarioId: 1=Administrador, 2=Empleado (para diferencias de UI dentro del panel)
  const esAdmin = usuario?.tipoUsuarioId === 1
  const esEmpleado = usuario?.tipoUsuarioId === 2

  return (
    <AuthContext.Provider
      value={{ usuario, cargando, login, loginConGoogle, actualizarUsuario, registrar, logout, estaAutenticado, rol, esRolAdmin, esAdmin, esEmpleado }}
    >
      {children}
    </AuthContext.Provider>
  )
}
