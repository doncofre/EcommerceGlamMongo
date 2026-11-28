import { getGoogleClientId } from '../api/auth.api'

// =============================================
// GOOGLE IDENTITY SERVICES (compartido)
// Carga la librería de Google una sola vez y la inicializa con el Client ID
// que entrega la API. El botón y el banner (One Tap) comparten esta inicialización;
// cada uno registra qué hacer cuando Google devuelve la credencial.
// =============================================

export interface GoogleId {
  initialize: (cfg: Record<string, unknown>) => void
  renderButton: (el: HTMLElement, opciones: Record<string, unknown>) => void
  prompt: () => void
  cancel: () => void
}
declare global {
  interface Window { google?: { accounts: { id: GoogleId } } }
}

type Manejador = (credential: string) => void

let manejadorActual: Manejador | null = null
let preparacion: Promise<GoogleId | null> | null = null

// Pedido para abrir la ventana de "Ingresar con Google" (la escucha BannerGoogle)
const EVENTO_ABRIR = 'glam:abrir-login-google'
export const abrirLoginGoogle = () => window.dispatchEvent(new Event(EVENTO_ABRIR))
export const escucharAbrirLoginGoogle = (fn: () => void) => {
  window.addEventListener(EVENTO_ABRIR, fn)
  return () => window.removeEventListener(EVENTO_ABRIR, fn)
}

/** Define qué se hace con la credencial que devuelve Google (último que se registra gana). */
export function setManejadorGoogle(fn: Manejador) {
  manejadorActual = fn
}

function cargarScript(): Promise<void> {
  if (window.google?.accounts?.id) return Promise.resolve()
  return new Promise((resolve, reject) => {
    const s = document.createElement('script')
    s.src = 'https://accounts.google.com/gsi/client'
    s.async = true
    s.defer = true
    s.onload = () => resolve()
    s.onerror = () => reject(new Error('No se pudo cargar Google'))
    document.head.appendChild(s)
  })
}

/** Devuelve la API de Google lista para usar, o null si el login con Google no está disponible. */
export function prepararGoogle(): Promise<GoogleId | null> {
  if (!preparacion) {
    preparacion = (async () => {
      try {
        const clientId = await getGoogleClientId()
        if (!clientId) return null
        await cargarScript()
        const id = window.google?.accounts?.id
        if (!id) return null
        id.initialize({
          client_id: clientId,
          callback: ({ credential }: { credential: string }) => manejadorActual?.(credential),
          auto_select: false,
          cancel_on_tap_outside: true,
          use_fedcm_for_prompt: true, // requerido por Chrome para el banner
          itp_support: true,          // banner también en Safari/iOS
          context: 'signin',
        })
        return id
      } catch {
        preparacion = null // permitir reintentar más tarde
        return null
      }
    })()
  }
  return preparacion
}
