import { createContext, useState, useCallback, type ReactNode } from 'react'
import type { ItemCarrito } from '../types/venta.types'
import type { ProductoListado } from '../types/producto.types'

// =============================================
// CARRITO CONTEXT
// Maneja el carrito de compras en memoria.
// No persiste en localStorage (simplifica el código).
// =============================================

interface CarritoContextType {
  items: ItemCarrito[]
  agregarItem: (producto: ProductoListado, cantidad?: number) => void
  quitarItem: (productoId: number) => void
  actualizarCantidad: (productoId: number, cantidad: number) => void
  vaciarCarrito: () => void
  totalItems: number
  subtotal: number
}

export const CarritoContext = createContext<CarritoContextType>({} as CarritoContextType)

interface Props {
  children: ReactNode
}

export function CarritoProvider({ children }: Props) {
  const [items, setItems] = useState<ItemCarrito[]>([])

  // Agregar un producto al carrito.
  // Si ya existe, suma la cantidad en lugar de duplicarlo.
  const agregarItem = useCallback((producto: ProductoListado, cantidad = 1) => {
    setItems((prev) => {
      const existente = prev.find((i) => i.productoId === producto.id)

      if (existente) {
        // Ya estaba: sumar cantidad (respetando stock disponible)
        return prev.map((i) =>
          i.productoId === producto.id
            ? { ...i, cantidad: Math.min(i.cantidad + cantidad, producto.stock) }
            : i
        )
      }

      // Nuevo ítem
      return [
        ...prev,
        {
          productoId: producto.id,
          nombre: producto.nombre,
          variante: producto.variante,
          precioUnitario: producto.precioVenta,
          cantidad,
        },
      ]
    })
  }, [])

  // Quitar un producto completamente del carrito.
  const quitarItem = useCallback((productoId: number) => {
    setItems((prev) => prev.filter((i) => i.productoId !== productoId))
  }, [])

  // Cambiar la cantidad de un ítem. Si llega a 0, lo quita.
  const actualizarCantidad = useCallback((productoId: number, cantidad: number) => {
    if (cantidad <= 0) {
      setItems((prev) => prev.filter((i) => i.productoId !== productoId))
      return
    }
    setItems((prev) =>
      prev.map((i) => (i.productoId === productoId ? { ...i, cantidad } : i))
    )
  }, [])

  // Vaciar el carrito por completo (al finalizar la compra).
  const vaciarCarrito = useCallback(() => {
    setItems([])
  }, [])

  // Cantidad total de ítems en el carrito (suma de cantidades)
  const totalItems = items.reduce((acc, i) => acc + i.cantidad, 0)

  // Subtotal antes de aplicar descuentos
  const subtotal = items.reduce((acc, i) => acc + i.precioUnitario * i.cantidad, 0)

  return (
    <CarritoContext.Provider
      value={{ items, agregarItem, quitarItem, actualizarCantidad, vaciarCarrito, totalItems, subtotal }}
    >
      {children}
    </CarritoContext.Provider>
  )
}
