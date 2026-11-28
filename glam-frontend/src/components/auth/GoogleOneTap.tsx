import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { prepararGoogle, setManejadorGoogle } from '../../helpers/googleAuth'

// =============================================
// BANNER "INICIAR SESIÓN CON GOOGLE" (One Tap)
// Si no hay sesión, Google muestra su cartel (arriba a la derecha en PC,
// abajo en celular) para entrar con un toque. En Login/Registro no aparece
// porque ahí ya está el botón.
// Si la persona lo cierra, Google lo vuelve a mostrar recién después de un tiempo.
// =============================================

const RUTAS_SIN_BANNER = ['/login', '/registro']

export function GoogleOneTap() {
  const { cargando, estaAutenticado, loginConGoogle } = useAuth()
  const { pathname } = useLocation()
  const ocultar = RUTAS_SIN_BANNER.some((r) => pathname.startsWith(r))

  useEffect(() => {
    if (cargando || estaAutenticado || ocultar) return
    let cancelado = false
    let google: Awaited<ReturnType<typeof prepararGoogle>> = null

    setManejadorGoogle(async (credential) => {
      try {
        await loginConGoogle(credential) // queda logueado en la misma página
      } catch {
        // Si falla, la persona puede entrar desde la página de login
      }
    })

    prepararGoogle().then((g) => {
      google = g
      if (g && !cancelado) g.prompt()
    })

    return () => {
      cancelado = true
      google?.cancel()
    }
  }, [cargando, estaAutenticado, ocultar, loginConGoogle])

  return null
}
