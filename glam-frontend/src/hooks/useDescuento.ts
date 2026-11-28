import { useState, useEffect, useRef } from 'react'
import { calcularDescuento } from '../api/descuentos.api'
import type { ResultadoDescuento } from '../types/descuento.types'

// =============================================
// useDescuento
// Hook que centraliza toda la lógica de descuentos.
// Úsalo en cualquier componente que necesite calcular descuentos:
// checkout web, nueva venta presencial, etc.
//
// Reglas de negocio encapsuladas:
//   - El descuento automático (por método de pago, tipo cliente, etc.)
//     se recalcula al cambiar monto, método de pago o cupón.
//   - El descuento manual reemplaza al automático (no se acumulan).
//   - El cupón siempre se suma por encima.
// =============================================

interface UseDescuentoOptions {
  montoBase: number
  tipoUsuarioId?: number   // Para descuentos por tipo de cliente
}

interface UseDescuentoReturn {
  // Estado
  metodoPagoId: number
  codigoCupon: string
  descuentoManual: string          // % como string (para el input)
  descuentoCalculado: ResultadoDescuento | null

  // Setters
  setMetodoPagoId: (id: number) => void
  setCodigoCupon: (codigo: string) => void
  setDescuentoManual: (pct: string) => void

  // Valores derivados
  pctManual: number                // porcentaje manual parseado
  totalFinal: number
  descuentoAplicado: number        // monto ahorrado en $
}

export function useDescuento({ montoBase, tipoUsuarioId }: UseDescuentoOptions): UseDescuentoReturn {
  const [metodoPagoId, setMetodoPagoIdState] = useState(1)
  const [codigoCupon, setCodigoCuponState] = useState('')
  const [descuentoManual, setDescuentoManualState] = useState('')
  const [descuentoCalculado, setDescuentoCalculado] = useState<ResultadoDescuento | null>(null)

  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null)

  // Recalcular automáticamente cuando cambian monto, método, cupón o manual.
  // Si hay descuento manual, el automático no aplica (el manual lo reemplaza).
  useEffect(() => {
    if (montoBase <= 0) {
      setDescuentoCalculado(null)
      return
    }
    if (descuentoManual) {
      // El descuento manual reemplaza al automático: no hace falta llamar al backend
      setDescuentoCalculado(null)
      return
    }

    // Debounce de 200ms para evitar llamadas en cada keystroke del cupón
    if (timerRef.current) clearTimeout(timerRef.current)
    timerRef.current = setTimeout(() => {
      calcularDescuento({
        montoBase,
        tipoUsuarioId,
        metodoPagoId,
        codigoCupon: codigoCupon.trim().toUpperCase() || undefined,
      })
        .then(setDescuentoCalculado)
        .catch(() => {})
    }, 200)

    return () => {
      if (timerRef.current) clearTimeout(timerRef.current)
    }
  }, [montoBase, metodoPagoId, codigoCupon, descuentoManual, tipoUsuarioId])

  // Al cambiar el método de pago, limpiar el descuento manual
  // (el usuario eligió un método con descuento automático → se activa ese)
  const setMetodoPagoId = (id: number) => {
    setMetodoPagoIdState(id)
    setDescuentoManualState('')
  }

  // Al escribir un descuento manual, limpiar el cupón (son mutuamente exclusivos)
  const setDescuentoManual = (pct: string) => {
    setDescuentoManualState(pct)
    setCodigoCuponState('')
  }

  // Al cambiar el cupón, limpiar el descuento manual
  const setCodigoCupon = (codigo: string) => {
    setCodigoCuponState(codigo)
    setDescuentoManualState('')
  }

  // Valores derivados
  const pctManual = descuentoManual ? parseFloat(descuentoManual) : 0
  const totalFinal = pctManual > 0
    ? Math.round(montoBase * (1 - pctManual / 100) * 100) / 100
    : (descuentoCalculado?.montoFinal ?? montoBase)
  const descuentoAplicado = montoBase - totalFinal

  return {
    metodoPagoId,
    codigoCupon,
    descuentoManual,
    descuentoCalculado,
    setMetodoPagoId,
    setCodigoCupon,
    setDescuentoManual,
    pctManual,
    totalFinal,
    descuentoAplicado,
  }
}
