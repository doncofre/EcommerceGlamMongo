import { useState, useEffect } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { CheckCircle, XCircle, Loader2 } from 'lucide-react'
import { api } from '../../api/axiosConfig'

// =============================================
// CONFIRMAR EMAIL
// El usuario llega aquí desde el link del email.
// Lee el ?token= de la URL y llama al backend.
// =============================================

type Estado = 'cargando' | 'exito' | 'error'

export function ConfirmarEmail() {
  const [searchParams] = useSearchParams()
  const [estado, setEstado]   = useState<Estado>('cargando')
  const [mensaje, setMensaje] = useState('')

  useEffect(() => {
    const token = searchParams.get('token')
    if (!token) {
      setEstado('error')
      setMensaje('El link de confirmación no es válido.')
      return
    }

    api.get(`/auth/confirmar-email?token=${encodeURIComponent(token)}`)
      .then(() => {
        setEstado('exito')
        setMensaje('¡Tu email fue confirmado! Ya podés iniciar sesión.')
      })
      .catch((err) => {
        setEstado('error')
        setMensaje(err.response?.data?.mensaje ?? 'El link no es válido o ya expiró.')
      })
  }, []) // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <div className="max-w-md mx-auto px-4 py-20 text-center">
      {estado === 'cargando' && (
        <>
          <Loader2 className="w-12 h-12 text-glam-400 mx-auto mb-4 animate-spin" />
          <p className="text-gray-500">Confirmando tu email...</p>
        </>
      )}

      {estado === 'exito' && (
        <>
          <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center mx-auto mb-6">
            <CheckCircle className="w-10 h-10 text-green-500" strokeWidth={1.5} />
          </div>
          <h1 className="text-2xl font-bold text-gray-900 mb-2">¡Email confirmado!</h1>
          <p className="text-gray-500 mb-8">{mensaje}</p>
          <Link to="/login" className="btn-primary px-8 py-3 rounded-xl font-semibold">
            Iniciar sesión
          </Link>
        </>
      )}

      {estado === 'error' && (
        <>
          <div className="w-20 h-20 rounded-full bg-red-100 flex items-center justify-center mx-auto mb-6">
            <XCircle className="w-10 h-10 text-red-400" strokeWidth={1.5} />
          </div>
          <h1 className="text-2xl font-bold text-gray-900 mb-2">Link inválido</h1>
          <p className="text-gray-500 mb-8">{mensaje}</p>
          <div className="flex flex-col gap-3 items-center">
            <Link to="/login" className="text-glam-600 underline text-sm">
              Volver al login
            </Link>
          </div>
        </>
      )}
    </div>
  )
}
