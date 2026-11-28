import { useEffect, useState, type FormEvent } from 'react'
import { validarEmail, validarPassword, validarTexto, validarDni, limpiarErrores, mensajeDeError, type Errores } from '../../helpers/validacion.helpers'
import { Link, useNavigate } from 'react-router-dom'
import { CheckCircle } from 'lucide-react'
import { useAuth } from '../../hooks/useAuth'
import { Input } from '../../components/ui/Input'
import { Button } from '../../components/ui/Button'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { BotonGoogle } from '../../components/auth/BotonGoogle'

// =============================================
// REGISTRO PAGE
// Formulario para crear cuenta de cliente.
// =============================================

type CampoRegistro = 'nombre' | 'apellido' | 'dni' | 'email' | 'telefono' | 'password' | 'confirmarPassword'

export function Registro() {
  const { registrar, login, estaAutenticado } = useAuth()
  const navigate = useNavigate()

  // Si ya hay sesión (ej. entró con Google desde el botón del encabezado), ir al inicio
  useEffect(() => {
    if (estaAutenticado) navigate('/', { replace: true })
  }, [estaAutenticado, navigate])
  const [registroExitoso, setRegistroExitoso] = useState(false)
  const [emailRegistrado, setEmailRegistrado] = useState('')

  const [form, setForm] = useState({
    nombre: '',
    apellido: '',
    dni: '',
    email: '',
    telefono: '',
    password: '',
    confirmarPassword: '',
  })
  const [cargando, setCargando] = useState(false)
  const [error, setError] = useState('')
  const [errores, setErrores] = useState<Errores<CampoRegistro>>({})

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setForm({ ...form, [e.target.name]: e.target.value })
    // Al corregir un campo se borra su error
    if (errores[e.target.name as CampoRegistro]) setErrores({ ...errores, [e.target.name]: undefined })
  }

  const validar = (): boolean => {
    const nuevos = limpiarErrores<CampoRegistro>({
      nombre: validarTexto(form.nombre, 'El nombre'),
      apellido: validarTexto(form.apellido, 'El apellido'),
      email: validarEmail(form.email),
      dni: validarDni(form.dni),
      telefono: form.telefono && !/^[\d\s+()-]{6,30}$/.test(form.telefono)
        ? 'El teléfono solo puede tener números, espacios, +, ( ) y guiones.' : undefined,
      password: validarPassword(form.password),
      confirmarPassword: form.password !== form.confirmarPassword ? 'Las contraseñas no coinciden.' : undefined,
    })
    setErrores(nuevos)
    return Object.keys(nuevos).length === 0
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')

    if (!validar()) return

    setCargando(true)
    try {
      await registrar({
        nombre: form.nombre.trim(),
        apellido: form.apellido.trim(),
        dni: form.dni.trim(),
        email: form.email.trim(),
        telefono: form.telefono || undefined,
        password: form.password,
      })
      // Si la API no exige confirmar el email, se inicia sesión directamente (rol "user").
      // Si lo exige, el login falla y se muestra la pantalla de "revisá tu email".
      try {
        await login({ email: form.email.trim(), password: form.password })
        navigate('/', { replace: true })
      } catch {
        setEmailRegistrado(form.email)
        setRegistroExitoso(true)
      }
    } catch (err: unknown) {
      setError(mensajeDeError(err, 'No se pudo crear la cuenta. Intentá de nuevo.'))
    } finally {
      setCargando(false)
    }
  }

  // Pantalla post-registro: confirmar email
  if (registroExitoso) {
    return (
      <div className="max-w-md mx-auto px-4 py-20 text-center">
        <div className="w-20 h-20 rounded-full bg-glam-50 flex items-center justify-center mx-auto mb-6">
          <CheckCircle className="w-10 h-10 text-glam-500" strokeWidth={1.5} />
        </div>
        <h1 className="text-2xl font-bold text-gray-900 mb-2">¡Cuenta creada!</h1>
        <p className="text-gray-500 mb-2">
          Te enviamos un email a <strong>{emailRegistrado}</strong> para confirmar tu cuenta.
        </p>
        <p className="text-sm text-gray-400 mb-8">
          Revisá tu bandeja de entrada (y la carpeta de spam). El link es válido por 24 hs.
        </p>
        <Link to="/login" className="text-glam-600 underline text-sm">
          Ya confirmé mi email → Iniciar sesión
        </Link>
      </div>
    )
  }

  return (
    <div className="min-h-[calc(100vh-4rem)] flex items-center justify-center px-4 py-12">
      <div className="w-full max-w-md">
        <div className="text-center mb-8">
          <h1 className="text-2xl font-bold text-gray-900">Crear cuenta ✨</h1>
          <p className="text-sm text-gray-500 mt-1">
            Completá tus datos para registrarte
          </p>
        </div>

        <div className="card p-6">
          {error && (
            <AlertaMensaje tipo="error" className="mb-4">
              {error}
            </AlertaMensaje>
          )}

          <BotonGoogle
            texto="signup_with"
            onExito={() => navigate('/', { replace: true })}
            onError={setError}
          />

          <form onSubmit={handleSubmit} className="flex flex-col gap-4" noValidate>
            <div className="grid grid-cols-2 gap-3">
              <Input
                label="Nombre"
                name="nombre"
                value={form.nombre}
                onChange={handleChange}
                placeholder="María"
                error={errores.nombre}
                required
              />
              <Input
                label="Apellido"
                name="apellido"
                value={form.apellido}
                onChange={handleChange}
                placeholder="González"
                error={errores.apellido}
                required
              />
            </div>

            <Input
              label="Email"
              type="email"
              name="email"
              value={form.email}
              onChange={handleChange}
              placeholder="tu@email.com"
              error={errores.email}
              required
            />

            <Input
              label="DNI"
              name="dni"
              value={form.dni}
              onChange={handleChange}
              placeholder="12345678"
              inputMode="numeric"
              error={errores.dni}
              required
            />

            <Input
              label="Teléfono"
              type="tel"
              name="telefono"
              value={form.telefono}
              onChange={handleChange}
              placeholder="11 1234-5678"
              error={errores.telefono}
              helper="Opcional. Lo usamos solo para contacto sobre tus pedidos."
            />

            <Input
              label="Contraseña"
              type="password"
              name="password"
              value={form.password}
              onChange={handleChange}
              placeholder="Mínimo 8 caracteres, con letras y números"
              error={errores.password}
              required
            />

            <Input
              label="Confirmar contraseña"
              type="password"
              name="confirmarPassword"
              value={form.confirmarPassword}
              onChange={handleChange}
              placeholder="Repetí tu contraseña"
              error={errores.confirmarPassword}
              required
            />

            <Button type="submit" cargando={cargando} className="w-full mt-2">
              Crear cuenta
            </Button>
          </form>
        </div>

        <p className="text-center text-sm text-gray-500 mt-4">
          ¿Ya tenés cuenta?{' '}
          <Link to="/login" className="text-glam-600 font-medium hover:underline">
            Iniciar sesión
          </Link>
        </p>
      </div>
    </div>
  )
}
