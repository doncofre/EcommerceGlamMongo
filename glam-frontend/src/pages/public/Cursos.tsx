import { useState, useEffect } from 'react'
import { Link } from 'react-router-dom'
import { Video, Clock } from 'lucide-react'
import { getCursosPublicos } from '../../api/cursos.api'
import type { CursoPublico } from '../../types/curso.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'
import { formatearPrecio } from '../../helpers/formato.helpers'

// =============================================
// CURSOS PAGE
// Lista de cursos disponibles. Accesible para todos.
// Los videos solo se muestran si el usuario compró el curso.
// =============================================

export function Cursos() {
  const [cursos, setCursos] = useState<CursoPublico[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    getCursosPublicos()
      .then(setCursos)
      .catch(() => setError('No se pudieron cargar los cursos. Intentá de nuevo.'))
      .finally(() => setCargando(false))
  }, [])

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  return (
    <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="text-center mb-10">
        <h1 className="text-3xl font-bold text-gray-900 mb-2">Cursos de Manicura 💅</h1>
        <p className="text-gray-500 max-w-md mx-auto">
          Aprendé técnicas profesionales de la mano de nuestras expertas. Videos exclusivos de alta calidad.
        </p>
      </div>

      {error && <AlertaMensaje tipo="error" className="mb-6">{error}</AlertaMensaje>}

      {cursos.length === 0 && !error && (
        <div className="text-center py-16 text-gray-400">
          Próximamente disponibles. ¡Seguinos para no perderte nada!
        </div>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
        {cursos.map((curso) => (
          <div key={curso.id} className="card p-0 overflow-hidden flex flex-col">
            {/* Imagen del curso */}
            <div className="aspect-video bg-glam-100 relative">
              {curso.imagenUrl ? (
                <img src={curso.imagenUrl} alt={curso.nombre} className="w-full h-full object-cover" />
              ) : (
                <div className="w-full h-full flex items-center justify-center">
                  <Video className="w-12 h-12 text-glam-300" />
                </div>
              )}
              {/* Badge de cantidad de videos */}
              {curso.cantidadVideos > 0 && (
                <span className="absolute top-2 right-2 bg-black/60 text-white text-xs px-2 py-1 rounded-full flex items-center gap-1">
                  <Clock className="w-3 h-3" />
                  {curso.cantidadVideos} videos
                </span>
              )}
            </div>

            {/* Info */}
            <div className="p-4 flex flex-col gap-2 flex-1">
              <h2 className="font-semibold text-gray-900">{curso.nombre}</h2>
              {curso.descripcion && (
                <p className="text-sm text-gray-500 line-clamp-2">{curso.descripcion}</p>
              )}

              <div className="flex items-center justify-between mt-auto pt-3">
                <span className="text-lg font-bold text-glam-700">
                  {formatearPrecio(curso.precio)}
                </span>
                <Link
                  to={`/cursos/${curso.id}`}
                  className="btn-primary text-sm px-4 py-2 rounded-lg"
                >
                  Ver curso
                </Link>
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  )
}
