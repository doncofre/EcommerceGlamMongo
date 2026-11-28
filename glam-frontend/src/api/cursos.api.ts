import { api } from './axiosConfig'
import type { CursoPublico, Curso, CrearCursoRequest, Video } from '../types/curso.types'

// =============================================
// CURSOS API
// =============================================

// =============================================
// ENDPOINTS PÚBLICOS
// =============================================

// Listar todos los cursos disponibles (vista pública, sin videos).
export const getCursosPublicos = async (): Promise<CursoPublico[]> => {
  const response = await api.get<CursoPublico[]>('/cursos')
  return response.data
}

// Ver detalle de un curso (sin videos si el usuario no lo compró).
export const getCursoPublico = async (id: number): Promise<CursoPublico> => {
  const response = await api.get<CursoPublico>(`/cursos/${id}`)
  return response.data
}

// =============================================
// ENDPOINTS PARA USUARIOS REGISTRADOS
// =============================================

// Obtener los cursos comprados por el usuario autenticado.
export const getMisCursos = async (): Promise<CursoPublico[]> => {
  const response = await api.get<CursoPublico[]>('/cursos/mis-cursos')
  return response.data
}

// Ver los videos de un curso (solo si el usuario lo compró o es admin).
export const getVideosDeCurso = async (cursoId: number): Promise<Video[]> => {
  const response = await api.get<Video[]>(`/cursos/${cursoId}/videos`)
  return response.data
}

// Comprar un curso. Inicia el proceso de pago.
// Devuelve los datos de la venta creada o URL de MP si aplica.
export const comprarCurso = async (
  cursoId: number,
  metodoPagoId: number
): Promise<{ ventaId: number; urlPago?: string }> => {
  const response = await api.post<{ ventaId: number; urlPago?: string }>(`/cursos/${cursoId}/comprar`, {
    metodoPagoId,
  })
  return response.data
}

// =============================================
// ADMINISTRACIÓN DE CURSOS (Admin/Empleado)
// =============================================

// Listar todos los cursos incluyendo los inactivos (ruta: GET /cursos/admin).
export const getCursos = async (): Promise<Curso[]> => {
  const response = await api.get<Curso[]>('/cursos/admin')
  return response.data
}

// Crear un nuevo curso (ruta: POST /cursos).
export const crearCurso = async (datos: CrearCursoRequest): Promise<Curso> => {
  const payload = { ...datos, videos: datos.videos ?? [] }
  const response = await api.post<Curso>('/cursos', payload)
  return response.data
}

// Actualizar un curso existente (ruta: PUT /cursos/{id}).
export const actualizarCurso = async (
  id: number,
  datos: Partial<CrearCursoRequest>
): Promise<Curso> => {
  const payload = { ...datos, videos: datos.videos ?? [] }
  const response = await api.put<Curso>(`/cursos/${id}`, payload)
  return response.data
}

// Dar de baja (soft delete) un curso (ruta: DELETE /cursos/{id}).
export const eliminarCurso = async (id: number): Promise<void> => {
  await api.delete(`/cursos/${id}`)
}

// Agregar un video a un curso (ruta: POST /cursos/{id}/videos).
export const agregarVideo = async (
  cursoId: number,
  datos: Omit<Video, 'id'>
): Promise<Video> => {
  const response = await api.post<Video>(`/cursos/${cursoId}/videos`, datos)
  return response.data
}

// Actualizar un video (ruta: PUT /cursos/{id}/videos/{videoId}).
export const actualizarVideo = async (
  cursoId: number,
  videoId: number,
  datos: Partial<Omit<Video, 'id'>>
): Promise<Video> => {
  const response = await api.put<Video>(`/cursos/${cursoId}/videos/${videoId}`, datos)
  return response.data
}

// Eliminar un video de un curso (ruta: DELETE /cursos/{id}/videos/{videoId}).
export const eliminarVideo = async (cursoId: number, videoId: number): Promise<void> => {
  await api.delete(`/cursos/${cursoId}/videos/${videoId}`)
}
