import { useEffect, useRef, useState } from 'react'
import { useAuth } from '../../hooks/useAuth'
import { prepararGoogle, setManejadorGoogle } from '../../helpers/googleAuth'

// =============================================
// BOTÓN "CONTINUAR CON GOOGLE"
// Si la API no tiene Client ID configurado, el botón no se muestra.
// La primera vez que alguien entra, se crea la cuenta.
// =============================================

interface Props {
  texto?: 'signin_with' | 'signup_with' | 'continue_with'
  onExito: () => void
  onError: (mensaje: string) => void
}

export function BotonGoogle({ texto = 'continue_with', onExito, onError }: Props) {
  const { loginConGoogle } = useAuth()
  const contenedorRef = useRef<HTMLDivElement>(null)
  const [habilitado, setHabilitado] = useState(false)
  const [procesando, setProcesando] = useState(false)

  // Callbacks más recientes sin re-renderizar el botón de Google
  const callbacks = useRef({ onExito, onError, loginConGoogle })
  callbacks.current = { onExito, onError, loginConGoogle }

  useEffect(() => {
    let cancelado = false
    setManejadorGoogle(async (credential) => {
      setProcesando(true)
      try {
        await callbacks.current.loginConGoogle(credential)
        callbacks.current.onExito()
      } catch (err: unknown) {
        const mensaje = (err as { response?: { data?: { mensaje?: string } } })?.response?.data?.mensaje
        callbacks.current.onError(mensaje || 'No se pudo ingresar con Google. Intentá de nuevo.')
      } finally {
        setProcesando(false)
      }
    })

    prepararGoogle().then((google) => {
      if (!google || cancelado || !contenedorRef.current) return
      setHabilitado(true)
      const ancho = Math.min(contenedorRef.current.offsetWidth || 320, 400)
      google.renderButton(contenedorRef.current, {
        type: 'standard',
        theme: 'outline',
        size: 'large',
        text: texto,
        shape: 'rectangular',
        logo_alignment: 'center',
        locale: 'es',
        width: ancho,
      })
    })
    return () => { cancelado = true }
  }, [texto])

  return (
    <div className={habilitado ? '' : 'hidden'}>
      <div className={procesando ? 'opacity-50 pointer-events-none' : ''}>
        <div ref={contenedorRef} className="w-full flex justify-center min-h-[44px]" />
      </div>
      <div className="flex items-center gap-3 my-4">
        <span className="flex-1 h-px bg-gray-200" />
        <span className="text-xs text-gray-400">o con tu email</span>
        <span className="flex-1 h-px bg-gray-200" />
      </div>
    </div>
  )
}
