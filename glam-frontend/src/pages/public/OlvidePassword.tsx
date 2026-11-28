import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Mail, ArrowLeft, CheckCircle } from 'lucide-react'
import { api } from '../../api/axiosConfig'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'

// =============================================
// OLVIDÉ MI CONTRASEÑA
// El usuario ingresa su email y recibe un link
// para restablecer la contraseña.
// =============================================

export function OlvidePassword() {
  const [email, setEmail]       = useState('')
  const [enviado, setEnviado]   = useState(false)
  const [cargando, setCargando] = useState(false)
  const [error, setError]       = useState('')

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!email.trim()) { setError('Ingresá tu email.'); return }

    setCargando(true)
    setError('')
    try {
      await api.post('/auth/olvide-password', { email: email.trim().toLowerCase() })
      setEnviado(true)
    } catch {
      // El backend siempre responde OK para no filtrar si el email existe,
      // pero si hay un error de red lo mostramos igual.
      setError('Ocurrió un error. Intentá de nuevo en unos segundos.')
    } finally {
      setCargando(false)
    }
  }

  if (enviado) {
    return (
      <div className="max-w-md mx-auto px-4 py-20 text-center">
        <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center mx-auto mb-6">
          <CheckCircle className="w-10 h-10 text-green-500" strokeWidth={1.5} />
        </div>
        <h1 className="text-2xl font-bold text-gray-900 mb-2">¡Revisá tu email!</h1>
        <p className="text-gray-500 mb-2">
          Si <strong>{email}</strong> está registrado, vas a recibir un link para restablecer tu contraseña.
        </p>
        <p className="text-sm text-gray-400 mb-8">El link es válido por 1 hora.</p>
        <Link to="/login" className="text-glam-600 underline text-sm flex items-center justify-center gap-1">
          <ArrowLeft className="w-4 h-4" /> Volver al login
        </Link>
      </div>
    )
  }

  return (
    <div className="max-w-md mx-auto px-4 py-16">
      <div className="flex justify-center mb-6">
        <div className="w-16 h-16 rounded-full bg-glam-50 flex items-center justify-center">
          <Mail className="w-8 h-8 text-glam-500" strokeWidth={1.5} />
        </div>
      </div>

      <h1 className="text-2xl font-bold text-gray-900 text-center mb-2">Olvidé mi contraseña</h1>
      <p className="text-gray-500 text-center mb-8 text-sm">
        Ingresá tu email y te enviamos un link para crear una nueva contraseña.
      </p>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">Email</label>
          <Input
            name="email"
            type="email"
            value={email}
            onChange={e => setEmail(e.target.value)}
            placeholder="tu@email.com"
            autoComplete="email"
          />
        </div>

        <Button type="submit" className="w-full" cargando={cargando}>
          Enviar link de reset
        </Button>
      </form>

      <p className="text-center text-sm text-gray-400 mt-6">
        <Link to="/login" className="text-glam-600 hover:underline flex items-center justify-center gap-1">
          <ArrowLeft className="w-4 h-4" /> Volver al login
        </Link>
      </p>
    </div>
  )
}
