import { useState, useEffect } from 'react'
import { Link } from 'react-router-dom'
import { Video } from 'lucide-react'
import { getMisCursos } from '../../api/cursos.api'
import type { CursoPublico } from '../../types/curso.types'
import { Spinner } from '../../components/ui/Spinner'
import { AlertaMensaje } from '../../components/ui/AlertaMensaje'

// =============================================
// MIS CURSOS PAGE
// Lista de cursos que compró el usuario autenticado.
// =============================================

export function MisCursos() {
  const [cursos, setCursos] = useState<CursoPublico[]>([])
  const [cargando, setCargando] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    getMisCursos()
      .then(setCursos)
      .catch(() => setError('No se pudieron cargar tus cursos.'))
      .finally(() => setCargando(false))
  }, [])

  if (cargando) return <div className="flex justify-center py-20"><Spinner tamaño="lg" /></div>

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <h1 className="text-2xl font-bold text-gray-900 mb-6">Mis cursos</h1>

      {error && <AlertaMensaje tipo="error">{error}</AlertaMensaje>}

      {!error && cursos.length === 0 && (
        <div className="text-center py-12 text-gray-400">
          <Video className="w-10 h-10 mx-auto mb-3 text-glam-200" />
          <p className="mb-4">Todavía no compraste ningún curso.</p>
          <Link to="/cursos" className="text-glam-600 hover:underline text-sm">
            Ver cursos disponibles →
          </Link>
        </div>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
        {cursos.map((curso) => (
          <Link
            key={curso.id}
            to={`/cursos/${curso.id}`}
            className="card p-0 overflow-hidden hover:border-glam-300 transition-colors"
          >
            {/* Imagen */}
            <div className="aspect-video bg-glam-100">
              {curso.imagenUrl ? (
                <img src={curso.imagenUrl} alt={curso.nombre} className="w-full h-full object-cover" />
              ) : (
                <div className="w-full h-full flex items-center justify-center">
                  <Video className="w-10 h-10 text-glam-300" />
                </div>
              )}
            </div>
            {/* Info */}
            <div className="p-4">
              <h2 className="font-semibold text-gray-800 mb-1">{curso.nombre}</h2>
              <p className="text-xs text-glam-500">
                {curso.cantidadVideos} video{curso.cantidadVideos !== 1 ? 's' : ''} · Acceso desbloqueado ✓
              </p>
            </div>
          </Link>
        ))}
      </div>
    </div>
  )
}
