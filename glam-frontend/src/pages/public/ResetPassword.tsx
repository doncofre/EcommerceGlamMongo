import { useState } from 'react'
import { Link, useSearchParams, useNavigate } from 'react-router-dom'
import { Lock, CheckCircle, Eye, EyeOff } from 'lucide-react'
import { api } from '../../api/axiosConfig'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'

// =============================================
// RESET DE CONTRASEÑA
// El usuario llega desde el link del email.
// Lee el ?token= de la URL y permite ingresar
// una nueva contraseña.
// =============================================

export function ResetPassword() {
  const [searchParams]          = useSearchParams()
  const navigate                = useNavigate()
  const token                   = searchParams.get('token') ?? ''

  const [password, setPassword] = useState('')
  const [confirmar, setConfirmar] = useState('')
  const [verPass, setVerPass]   = useState(false)
  const [exito, setExito]       = useState(false)
  const [cargando, setCargando] = useState(false)
  const [error, setError]       = useState('')

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError('')

    if (!token) { setError('El link no es válido.'); return }
    if (password.length < 6) { setError('La contraseña debe tener al menos 6 caracteres.'); return }
    if (password !== confirmar) { setError('Las contraseñas no coinciden.'); return }

    setCargando(true)
    try {
      await api.post('/auth/reset-password', { token, nuevaPassword: password })
      setExito(true)
      setTimeout(() => navigate('/login'), 3000)
    } catch (err: any) {
      setError(err.response?.data?.mensaje ?? 'El link no es válido o ya expiró.')
    } finally {
      setCargando(false)
    }
  }

  if (!token) {
    return (
      <div className="max-w-md mx-auto px-4 py-20 text-center">
        <p className="text-gray-500 mb-4">Link de reset inválido.</p>
        <Link to="/olvide-password" className="text-glam-600 underline">Pedí uno nuevo</Link>
      </div>
    )
  }

  if (exito) {
    return (
      <div className="max-w-md mx-auto px-4 py-20 text-center">
        <div className="w-20 h-20 rounded-full bg-green-100 flex items-center justify-center mx-auto mb-6">
          <CheckCircle className="w-10 h-10 text-green-500" strokeWidth={1.5} />
        </div>
        <h1 className="text-2xl font-bold text-gray-900 mb-2">¡Contraseña actualizada!</h1>
        <p className="text-gray-500 mb-2">Tu contraseña fue cambiada correctamente.</p>
        <p className="text-sm text-gray-400">Redirigiendo al login...</p>
      </div>
    )
  }

  return (
    <div className="max-w-md mx-auto px-4 py-16">
      <div className="flex justify-center mb-6">
        <div className="w-16 h-16 rounded-full bg-glam-50 flex items-center justify-center">
          <Lock className="w-8 h-8 text-glam-500" strokeWidth={1.5} />
        </div>
      </div>

      <h1 className="text-2xl font-bold text-gray-900 text-center mb-2">Nueva contraseña</h1>
      <p className="text-gray-500 text-center mb-8 text-sm">
        Elegí una contraseña nueva para tu cuenta.
      </p>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">Nueva contraseña</label>
          <div className="relative">
            <Input
              name="password"
              type={verPass ? 'text' : 'password'}
              value={password}
              onChange={e => setPassword(e.target.value)}
              placeholder="Mínimo 6 caracteres"
              autoComplete="new-password"
            />
            <button
              type="button"
              onClick={() => setVerPass(v => !v)}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 hover:text-gray-600"
            >
              {verPass ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
            </button>
          </div>
        </div>

        <div>
          <label className="block text-sm font-medium text-gray-700 mb-1">Confirmar contraseña</label>
          <Input
            name="confirmar"
            type={verPass ? 'text' : 'password'}
            value={confirmar}
            onChange={e => setConfirmar(e.target.value)}
            placeholder="Repetí la contraseña"
            autoComplete="new-password"
          />
        </div>

        <Button type="submit" className="w-full mt-2" cargando={cargando}>
          Guardar nueva contraseña
        </Button>
      </form>
    </div>
  )
}
