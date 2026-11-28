import { useState, useEffect } from 'react'
import { useParams, Link, useNavigate } from 'react-router-dom'
import { Video, Lock, Play, ArrowLeft } from 'lucide-react'
import { getCursoPublico, getMisCursos, getVideosDeCurso, comprarCurso } from '../../api/cursos.api'
import { getMetodosPago } from '../../api/ventas.api'
import type { CursoPublico, Video as VideoType } from '../../types/curso.types'
import type { MetodoPago } from '../../types/venta.types'
import { useAuth } from '../../hooks/useAuth'
import { Button } from '../../components/ui/Button'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// DETALLE CURSO PAGE
// Muestra info del curso. Si el usuario lo compró, muestra los videos.
// Si no, muestra el botón para comprarlo.
// =============================================

export function DetalleCurso() {
  const { id } = useParams<{ id: string }>()
  const { estaAutenticado } = useAuth()
  const navigate = useNavigate()

  const [curso, setCurso] = useState<CursoPublico | null>(null)
  const [videos, setVideos] = useState<VideoType[]>([])
  const [metodosPago, setMetodosPago] = useState<MetodoPago[]>([])
  const [yaComprado, setYaComprado] = useState(false)
  const [cargando, setCargando] = useState(true)
  const [comprando, setComprando] = useState(false)
  const [error, setError] = useState('')
  const [metodoPagoId, setMetodoPagoId] = useState<number>(4) // MercadoPago por defecto

  useEffect(() => {
    if (!id) return
    const cursoId = Number(id)

    Promise.all([
      getCursoPublico(cursoId),
      estaAutenticado ? getMisCursos() : Promise.resolve([]),
      estaAutenticado ? getMetodosPago() : Promise.resolve([]),
    ])
      .then(async ([datosCurso, misCursos, pagos]) => {
        setCurso(datosCurso)
        setMetodosPago(pagos)

        const comprado = misCursos.some((c) => c.id === cursoId)
        setYaComprado(comprado)

        if (comprado) {
          // Si ya lo compró, cargar los videos
          const vids = await getVideosDeCurso(cursoId)
          setVideos(vids)
        }
      })
      .catch(() => setError('No se pudo cargar el curso.'))
      .finally(() => setCargando(false))
  }, [id, estaAutenticado])

  const handleComprar = async () => {
    if (!estaAutenticado) {
      navigate('/login', { state: { from: `/cursos/${id}` } })
      return
    }
    setComprando(true)
    setError('')
    try {
      const resultado = await comprarCurso(Number(id), metodoPagoId)
      if (resultado.urlPago) {
        // MercadoPago: redirigir al checkout externo
        window.location.href = resultado.urlPago
      } else {
        // Pago directo (efectivo/transferencia): ir a mis cursos
        navigate('/mis-cursos')
      }
    } catch {
      setError('No se pudo procesar el pago. Intentá de nuevo.')
    } finally {
      setComprando(false)
    }
  }

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>
  if (!curso) return null

  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <Link to="/cursos" className="inline-flex items-center gap-1 text-sm text-glam-600 hover:underline mb-6">
        <ArrowLeft className="w-4 h-4" />
        Volver a cursos
      </Link>

      {error && <AlertaMensaje tipo="error" className="mb-4">{error}</AlertaMensaje>}

      <div className="grid grid-cols-1 md:grid-cols-3 gap-8">
        {/* Info principal */}
        <div className="md:col-span-2 flex flex-col gap-4">
          <h1 className="text-2xl font-bold text-gray-900">{curso.nombre}</h1>
          {curso.descripcion && <p className="text-gray-600 leading-relaxed">{curso.descripcion}</p>}

          {/* Lista de videos (bloqueados o disponibles) */}
          <div className="mt-4">
            <h2 className="font-semibold text-gray-800 mb-3">Contenido del curso</h2>
            {yaComprado ? (
              // Videos desbloqueados
              <div className="flex flex-col gap-2">
                {videos.map((video) => (
                  <a
                    key={video.id}
                    href={video.videoUrl}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="flex items-center gap-3 p-3 rounded-lg border border-glam-100 hover:bg-glam-50 transition-colors"
                  >
                    <Play className="w-4 h-4 text-glam-500 shrink-0" />
                    <div>
                      <p className="text-sm font-medium text-gray-800">{video.titulo}</p>
                      {video.descripcion && (
                        <p className="text-xs text-gray-400">{video.descripcion}</p>
                      )}
                    </div>
                    {video.duracionMinutos && (
                      <span className="ml-auto text-xs text-gray-400">{video.duracionMinutos} min</span>
                    )}
                  </a>
                ))}
              </div>
            ) : (
              // Videos bloqueados: mostrar cantidad pero no los títulos
              <div className="flex flex-col gap-2">
                {Array.from({ length: curso.cantidadVideos }).map((_, i) => (
                  <div
                    key={i}
                    className="flex items-center gap-3 p-3 rounded-lg border border-gray-100 bg-gray-50 text-gray-400"
                  >
                    <Lock className="w-4 h-4 shrink-0" />
                    <span className="text-sm">Video {i + 1}</span>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>

        {/* Panel de compra */}
        <div className="card p-5 h-fit">
          <div className="text-2xl font-bold text-glam-700 mb-4">
            {formatearPrecio(curso.precio)}
          </div>

          {yaComprado ? (
            <AlertaMensaje tipo="exito">
              ✓ Ya tenés acceso a este curso. ¡Disfrutalo!
            </AlertaMensaje>
          ) : (
            <>
              <div className="flex flex-col gap-3 mb-4">
                <label className="text-sm font-medium text-gray-700">Método de pago</label>
                <select
                  value={metodoPagoId}
                  onChange={(e) => setMetodoPagoId(Number(e.target.value))}
                  className="input"
                >
                  {metodosPago.map((mp) => (
                    <option key={mp.id} value={mp.id}>{mp.descripcion}</option>
                  ))}
                </select>
              </div>
              <Button onClick={handleComprar} cargando={comprando} className="w-full">
                <Video className="w-4 h-4" />
                {estaAutenticado ? 'Comprar curso' : 'Iniciar sesión para comprar'}
              </Button>
            </>
          )}

          <div className="mt-4 flex flex-col gap-1 text-xs text-gray-400">
            <span>✓ Acceso de por vida</span>
            <span>✓ Videos en alta calidad</span>
            <span>✓ {curso.cantidadVideos} videos incluidos</span>
          </div>
        </div>
      </div>
    </div>
  )
}
