import { useContext } from 'react'
import { CarritoContext } from '../context/CarritoContext'

// =============================================
// useCarrito Hook
// Simplifica el acceso al contexto del carrito.
// Uso: const { items, agregarItem, subtotal } = useCarrito()
// =============================================

export function useCarrito() {
  return useContext(CarritoContext)
}
