// =============================================
// PAGINACIÓN ESTÁNDAR (?page=&limit=)
// Respuesta de los listados paginados del backend.
// =============================================

export interface PaginaApi<T> {
  items: T[]
  totalItems: number
  pagina: number
  porPagina: number
  totalPaginas: number
  // Alias en inglés que también devuelve el backend
  page: number
  limit: number
  total: number
  totalPages: number
}
