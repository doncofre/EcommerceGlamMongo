import { api } from './axiosConfig'
import type { Producto, ProductoListado, CrearProductoRequest, Categoria } from '../types/producto.types'
import type { PaginaApi } from '../types/paginacion.types'

// =============================================
// PRODUCTOS API
// =============================================

// Parámetros de búsqueda/filtro para el catálogo
export type OrdenProductos =
  | 'relevancia' | 'nuevos' | 'antiguos' | 'nombre_asc' | 'nombre_desc' | 'precio_asc' | 'precio_desc'

export interface FiltrosProducto {
  busqueda?: string
  categoriaId?: number
  soloConStock?: boolean
  orden?: OrdenProductos
  pagina?: number
  porPagina?: number
}

// Respuesta paginada del catálogo
export interface PaginaProductos {
  items: ProductoListado[]
  totalItems: number
  pagina: number
  porPagina: number
  totalPaginas: number
}

// =============================================
// ENDPOINTS PÚBLICOS (sin autenticación)
// =============================================

// Obtener catálogo público con filtros y paginación.
export const getProductos = async (filtros: FiltrosProducto = {}): Promise<PaginaProductos> => {
  const response = await api.get<PaginaProductos>('/productos', { params: filtros })
  return response.data
}

// Obtener detalle de un producto por ID.
export const getProducto = async (id: number): Promise<Producto> => {
  const response = await api.get<Producto>(`/productos/${id}`)
  return response.data
}

// Obtener todas las categorías (árbol).
export const getCategorias = async (): Promise<Categoria[]> => {
  const response = await api.get<Categoria[]>('/categorias')
  return response.data
}

// Obtener una página de categorías raíz (cada una con sus subcategorías).
export const getCategoriasPaginadas = async (page: number, limit: number): Promise<PaginaApi<Categoria>> => {
  const response = await api.get<PaginaApi<Categoria>>('/categorias', { params: { page, limit } })
  return response.data
}

// =============================================
// ENDPOINTS DE ADMINISTRACIÓN (requieren Admin/Empleado)
// =============================================

// Crear un nuevo producto.
export const crearProducto = async (datos: CrearProductoRequest): Promise<Producto> => {
  const response = await api.post<Producto>('/productos', datos)
  return response.data
}

// Actualizar un producto existente.
export const actualizarProducto = async (
  id: number,
  datos: Partial<CrearProductoRequest>
): Promise<Producto> => {
  const response = await api.put<Producto>(`/productos/${id}`, datos)
  return response.data
}

// Dar de baja (soft delete) un producto.
export const eliminarProducto = async (id: number): Promise<void> => {
  await api.delete(`/productos/${id}`)
}

// Actualizar precio de venta de un producto.
export const actualizarPrecio = async (
  id: number,
  nuevoPrecio: number
): Promise<void> => {
  await api.patch(`/productos/${id}/precio`, { nuevoPrecio })
}

// Actualizar stock de un producto (para correcciones manuales).
export const actualizarStock = async (
  id: number,
  nuevoStock: number
): Promise<void> => {
  await api.patch(`/productos/${id}/stock`, { nuevoStock })
}

// Subir imagen de producto al servidor.
// Devuelve la URL relativa almacenada en la base de datos (ej: /imagenes/productos/abc.jpg).
// En desarrollo Vite la proxea; en producción el servidor la sirve directamente.
export const subirImagen = async (archivo: File): Promise<string> => {
  const formData = new FormData()
  formData.append('archivo', archivo)
  const response = await api.post<{ url: string }>('/productos/imagen', formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  })
  return response.data.url
}

// =============================================
// CATEGORÍAS (administración)
// =============================================

// Crear categoría (puede ser subcategoría si se pasa categoriaPadreId).
export const crearCategoria = async (datos: {
  nombre: string
  descripcion?: string
  categoriaPadreId?: number
}): Promise<Categoria> => {
  const response = await api.post<Categoria>('/categorias', datos)
  return response.data
}

// Actualizar nombre de categoría.
export const actualizarCategoria = async (
  id: number,
  nombre: string,
  descripcion?: string
): Promise<Categoria> => {
  const response = await api.put<Categoria>(`/categorias/${id}`, { nombre, descripcion })
  return response.data
}

// Eliminar categoría (solo si no tiene productos asociados).
export const eliminarCategoria = async (id: number): Promise<void> => {
  await api.delete(`/categorias/${id}`)
}
