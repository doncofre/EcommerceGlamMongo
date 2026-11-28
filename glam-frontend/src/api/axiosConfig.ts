import axios from 'axios'

// URL base de la API. En desarrollo usa el proxy de Vite (ver vite.config.ts).
const API_URL = import.meta.env.VITE_API_URL ?? '/api'

// Instancia única de Axios con configuración base.
// TODOS los archivos de api/ importan esta instancia, nunca axios directamente.
export const api = axios.create({
  baseURL: API_URL,
  headers: { 'Content-Type': 'application/json' },
  timeout: 15000, // 15 segundos máximo por request
})

// =============================================
// REFRESH LOCK
// Evita la "race condition": si llegan varios 401 al mismo tiempo,
// solo se hace UN refresh. Los demás esperan el resultado de ese único refresh.
// Sin esto, el primer refresh invalida el token y el segundo falla → logout forzado.
// =============================================
let estaRefrescando = false
let colaEspera: { resolve: (token: string) => void; reject: (err: unknown) => void }[] = []

function procesarCola(error: unknown, nuevoToken: string | null = null) {
  colaEspera.forEach(({ resolve, reject }) => {
    if (error) reject(error)
    else resolve(nuevoToken!)
  })
  colaEspera = []
}

// =============================================
// INTERCEPTOR DE REQUEST
// Adjunta automáticamente el token JWT a cada request
// =============================================
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('glam_token')
    if (token) {
      config.headers.Authorization = `Bearer ${token}`
    }
    return config
  },
  (error) => Promise.reject(error)
)

// =============================================
// INTERCEPTOR DE RESPONSE
// Maneja 401 (token expirado): intenta renovar con refresh token.
// Si ya hay un refresh en curso, encola el request y espera el resultado.
// Si no puede renovar, limpia la sesión y redirige al login.
// =============================================
api.interceptors.response.use(
  (response) => response,

  async (error) => {
    const originalRequest = error.config

    // Solo actuar ante 401 y solo la primera vez por request (evitar loops).
    // EXCEPCIÓN: si el 401 viene de un endpoint de autenticación (/auth/login,
    // /auth/registro, etc.), el error es por credenciales incorrectas — NO por
    // token expirado. En ese caso pasamos el error directamente al componente
    // para que pueda mostrar el mensaje al usuario ("Email o contraseña incorrectos").
    const esEndpointAuth = (originalRequest.url as string | undefined)?.includes('/auth/')
    if (error.response?.status !== 401 || originalRequest._retry || esEndpointAuth) {
      return Promise.reject(error)
    }

    // Si ya hay un refresh en progreso, encolar este request y esperar
    if (estaRefrescando) {
      return new Promise((resolve, reject) => {
        colaEspera.push({
          resolve: (nuevoToken: string) => {
            originalRequest.headers.Authorization = `Bearer ${nuevoToken}`
            resolve(api(originalRequest))
          },
          reject,
        })
      })
    }

    // Iniciar el refresh
    originalRequest._retry = true
    estaRefrescando = true

    try {
      const refreshToken = localStorage.getItem('glam_refresh_token')
      if (!refreshToken) throw new Error('Sin refresh token')

      // Usar axios directo (no la instancia 'api') para evitar interceptar esta llamada
      const response = await axios.post(
        `${API_URL}/auth/refresh`,
        JSON.stringify(refreshToken),
        { headers: { 'Content-Type': 'application/json' } }
      )

      const { token, refreshToken: nuevoRefresh } = response.data

      // Guardar los nuevos tokens
      localStorage.setItem('glam_token', token)
      localStorage.setItem('glam_refresh_token', nuevoRefresh)

      // Notificar a todos los requests encolados que el refresh fue exitoso
      procesarCola(null, token)

      // Reintentar el request original con el nuevo token
      originalRequest.headers.Authorization = `Bearer ${token}`
      return api(originalRequest)

    } catch (refreshError) {
      // Notificar a los encolados que el refresh falló
      procesarCola(refreshError, null)

      // Limpiar la sesión y redirigir al login
      localStorage.removeItem('glam_token')
      localStorage.removeItem('glam_refresh_token')
      localStorage.removeItem('glam_usuario')
      window.location.href = '/login'

      return Promise.reject(refreshError)
    } finally {
      // Siempre liberar el lock al terminar (sea éxito o error)
      estaRefrescando = false
    }
  }
)
