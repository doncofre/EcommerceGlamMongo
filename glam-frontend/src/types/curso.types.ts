// =============================================
// TIPOS DE CURSOS Y VIDEOS
// =============================================

export interface Video {
  id: number
  titulo: string
  descripcion?: string
  orden: number
  duracionMinutos?: number
  /** Solo disponible si el usuario tiene acceso al curso */
  videoUrl?: string
}

export interface CursoPublico {
  id: number
  nombre: string
  descripcion?: string
  precio: number
  imagenUrl?: string
  cantidadVideos: number
}

export interface Curso extends CursoPublico {
  tieneAcceso: boolean
  videos: Video[]
}

export interface CrearCursoRequest {
  nombre: string
  descripcion?: string
  precio: number
  imagenUrl?: string
  videos: {
    titulo: string
    descripcion?: string
    videoUrl: string
    orden: number
    duracionMinutos?: number
  }[]
}
