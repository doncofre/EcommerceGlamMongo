import { useEffect, useState, type FormEvent } from 'react'
import { validarEmail } from '../../helpers/validacion.helpers'
import { Link, useNavigate, useLocation } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { api } from '../../api/axiosConfig'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { BotonGoogle } from '../../components/auth/BotonGoogle'

// =============================================
// LOGIN PAGE
// Formulario de inicio de sesión.
// =============================================

export function Login() {
  const { login, estaAutenticado } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [email, setEmail]             = useState('')
  const [password, setPassword]       = useState('')
  const [cargando, setCargando]       = useState(false)
  const [error, setError]             = useState('')
  const [errores, setErrores] = useState<{ email?: string; password?: string }>({})
  const [emailSinConfirmar, setEmailSinConfirmar] = useState(false)
  const [reenvioOk, setReenvioOk]     = useState(false)
  const [reenvioLoading, setReenvioLoading] = useState(false)

  // Redirigir a donde el usuario quería ir antes de ser enviado al login
  const destino = (location.state as { from?: string })?.from ?? '/'

  // Si ya hay sesión (ej. entró con Google desde el botón del encabezado), salir del login
  useEffect(() => {
    if (estaAutenticado) navigate(destino, { replace: true })
  }, [estaAutenticado, destino, navigate])

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')

    // Validación del lado del cliente antes de llamar a la API
    const nuevos = {
      email: validarEmail(email),
      password: password ? undefined : 'La contraseña es obligatoria.',
    }
    setErrores(nuevos)
    if (nuevos.email || nuevos.password) return

    setCargando(true)

    try {
      await login({ email: email.trim(), password })
      navigate(destino, { replace: true })
    } catch (err: unknown) {
      const mensaje =
        (err as { response?: { data?: { mensaje?: string } } })?.response?.data?.mensaje ?? ''

      // Detectar si el error es por email no confirmado
      if (mensaje.toLowerCase().includes('confirmar tu email')) {
        setEmailSinConfirmar(true)
        setError(mensaje)
      } else {
        setEmailSinConfirmar(false)
        setError(mensaje || 'Email o contraseña incorrectos. Intentá de nuevo.')
      }
    } finally {
      setCargando(false)
    }
  }

  const handleReenviarConfirmacion = async () => {
    setReenvioLoading(true)
    try {
      await api.post('/auth/reenviar-confirmacion', { email })
      setReenvioOk(true)
    } catch {
      // silencioso — el backend siempre responde OK
    } finally {
      setReenvioLoading(false)
    }
  }

  return (
    <div className="min-h-[calc(100vh-4rem)] flex items-center justify-center px-4 py-12">
      <div className="w-full max-w-sm">
        <div className="text-center mb-8">
          <h1 className="text-2xl font-bold text-gray-900">Bienvenida ✨</h1>
          <p className="text-sm text-gray-500 mt-1">Ingresá tu email y contraseña para continuar</p>
        </div>

        <div className="card p-6">
          {error && (
            <AlertaMensaje tipo="error" className="mb-4">
              {error}
              {emailSinConfirmar && !reenvioOk && (
                <button
                  type="button"
                  onClick={handleReenviarConfirmacion}
                  disabled={reenvioLoading}
                  className="block mt-2 text-xs font-medium underline opacity-80 hover:opacity-100"
                >
                  {reenvioLoading ? 'Enviando...' : 'Reenviar email de confirmación'}
                </button>
              )}
              {reenvioOk && (
                <span className="block mt-2 text-xs">✓ Email reenviado. Revisá tu bandeja.</span>
              )}
            </AlertaMensaje>
          )}

          <BotonGoogle
            texto="signin_with"
            onExito={() => navigate(destino, { replace: true })}
            onError={(m) => { setEmailSinConfirmar(false); setError(m) }}
          />

          <form onSubmit={handleSubmit} className="flex flex-col gap-4" noValidate>
            <Input
              label="Email"
              type="email"
              name="email"
              value={email}
              onChange={(e) => { setEmail(e.target.value); setErrores((x) => ({ ...x, email: undefined })) }}
              placeholder="tu@email.com"
              error={errores.email}
              required
              autoComplete="email"
            />
            <Input
              label="Contraseña"
              type="password"
              name="password"
              value={password}
              onChange={(e) => { setPassword(e.target.value); setErrores((x) => ({ ...x, password: undefined })) }}
              placeholder="••••••••"
              error={errores.password}
              required
              autoComplete="current-password"
            />
            <Button type="submit" cargando={cargando} className="w-full mt-2">
              Iniciar sesión
            </Button>

            <div className="text-center">
              <Link to="/olvide-password" className="text-xs text-gray-400 hover:text-glam-500 hover:underline">
                Olvidé mi contraseña
              </Link>
            </div>
          </form>
        </div>

        <p className="text-center text-sm text-gray-500 mt-4">
          ¿No tenés cuenta?{' '}
          <Link to="/registro" className="text-glam-600 font-medium hover:underline">
            Registrate gratis
          </Link>
        </p>
      </div>
    </div>
  )
}
