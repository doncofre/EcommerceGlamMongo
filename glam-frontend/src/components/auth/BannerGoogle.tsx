import { useEffect, useRef, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { X } from 'lucide-react'
import { useAuth } from '../../hooks/useAuth'
import { prepararGoogle, setManejadorGoogle, escucharAbrirLoginGoogle } from '../../helpers/googleAuth'

// =============================================
// BANNER "INGRESÁ CON GOOGLE"
// Cartel propio centrado en la pantalla que aparece si no hay sesión. Funciona aunque el navegador no tenga
// una cuenta de Google abierta (a diferencia del One Tap de Google).
// Si se cierra, no vuelve a aparecer por 7 días en ese navegador.
// =============================================

const RUTAS_SIN_BANNER = ['/login', '/registro', '/confirmar-email', '/reset-password', '/olvide-password', '/privacidad']
const CLAVE_CERRADO = 'glam_banner_google_cerrado'
const DIAS_OCULTO = 7

function cerradoRecientemente(): boolean {
  try {
    const t = Number(localStorage.getItem(CLAVE_CERRADO))
    return !!t && Date.now() - t < DIAS_OCULTO * 24 * 60 * 60 * 1000
  } catch {
    return false
  }
}

export function BannerGoogle() {
  const { cargando, estaAutenticado, loginConGoogle } = useAuth()
  const { pathname } = useLocation()
  const [disponible, setDisponible] = useState(false)
  const [cerrado, setCerrado] = useState(cerradoRecientemente)
  // Abierto a mano desde el botón "Ingresar con Google" del header (ignora los 7 días)
  const [forzado, setForzado] = useState(false)
  const [error, setError] = useState('')
  const [procesando, setProcesando] = useState(false)
  const botonRef = useRef<HTMLDivElement>(null)

  const enRutaExcluida = RUTAS_SIN_BANNER.some((r) => pathname.startsWith(r))
  const visible = disponible && !cargando && !estaAutenticado && (forzado || (!enRutaExcluida && !cerrado))

  // Saber si el login con Google está configurado en la API
  useEffect(() => {
    if (cargando || estaAutenticado) return
    prepararGoogle().then((g) => setDisponible(!!g))
  }, [cargando, estaAutenticado])

  useEffect(() => escucharAbrirLoginGoogle(() => setForzado(true)), [])

  // Dibujar el botón de Google dentro del banner cuando se muestra
  useEffect(() => {
    if (!visible) return
    setManejadorGoogle(async (credential) => {
      setProcesando(true)
      setError('')
      try {
        await loginConGoogle(credential) // queda logueado en la misma página
      } catch (err: unknown) {
        const m = (err as { response?: { data?: { mensaje?: string } } })?.response?.data?.mensaje
        setError(m || 'No se pudo ingresar con Google.')
      } finally {
        setProcesando(false)
      }
    })
    prepararGoogle().then((g) => {
      if (!g || !botonRef.current) return
      botonRef.current.innerHTML = ''
      g.renderButton(botonRef.current, {
        type: 'standard',
        theme: 'filled_blue',
        size: 'large',
        text: 'continue_with',
        shape: 'pill',
        logo_alignment: 'left',
        locale: 'es',
        width: Math.min(botonRef.current.offsetWidth || 280, 320),
      })
    })
  }, [visible, loginConGoogle])

  const cerrar = () => {
    // Si lo abrió a mano no se cuenta como "no me lo muestres más"
    if (!forzado) {
      try { localStorage.setItem(CLAVE_CERRADO, String(Date.now())) } catch { /* sin storage */ }
    }
    setForzado(false)
    setCerrado(true)
  }

  if (!visible) return null

  return (
    // Centrado en la pantalla, con fondo suave; clic afuera lo cierra
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/25 animate-fade-in" onClick={cerrar}>
      <div className="relative w-full max-w-sm bg-white rounded-2xl shadow-xl border border-glam-100 p-5 text-center"
        onClick={(e) => e.stopPropagation()}>
        <button onClick={cerrar} aria-label="Cerrar" className="absolute top-2.5 right-2.5 p-1 text-gray-400 hover:text-gray-600">
          <X className="w-4 h-4" />
        </button>
        <p className="text-lg font-semibold text-gray-900 px-6">✨ Ingresá en un toque</p>
        <p className="text-sm text-gray-500 mt-1 mb-4">
          Usá tu cuenta de Google para comprar más rápido y ver tus pedidos. Si es tu primera vez, te creamos la cuenta.
        </p>
        <div className={procesando ? 'opacity-50 pointer-events-none' : ''}>
          <div ref={botonRef} className="w-full flex justify-center min-h-[44px]" />
        </div>
        {error && <p className="text-xs text-red-600 mt-2">{error}</p>}
      </div>
    </div>
  )
}
