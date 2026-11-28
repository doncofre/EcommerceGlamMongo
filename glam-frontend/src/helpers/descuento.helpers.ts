// =============================================
// HELPERS DE DESCUENTO
// Cálculos locales de descuentos para mostrar en UI.
// Los cálculos definitivos siempre los hace el servidor.
// =============================================

// Aplicar un porcentaje de descuento a un monto.
// Ejemplo: aplicarDescuento(1000, 30) → 700
export function aplicarDescuento(monto: number, porcentaje: number): number {
  if (porcentaje <= 0) return monto
  const descuento = monto * (porcentaje / 100)
  return monto - descuento
}

// Calcular el monto ahorrado con un descuento.
// Ejemplo: calcularAhorro(1000, 30) → 300
export function calcularAhorro(monto: number, porcentaje: number): number {
  return monto * (porcentaje / 100)
}

// Calcular el precio final combinando descuento principal + cupón.
// REGLA: se toma el mayor descuento disponible y se SUMA el cupón.
// Ejemplo: monto=1000, principal=30%, cupon=5% → 1000 * (1 - 0.35) = 650
export function calcularPrecioFinal(
  monto: number,
  descuentoPrincipal: number,
  descuentoCupon: number
): number {
  const totalPorcentaje = descuentoPrincipal + descuentoCupon
  return aplicarDescuento(monto, totalPorcentaje)
}

// Determinar si un descuento está vigente según las fechas.
export function estaVigente(fechaInicio?: string, fechaFin?: string): boolean {
  const ahora = new Date()

  if (fechaInicio && new Date(fechaInicio) > ahora) return false
  if (fechaFin && new Date(fechaFin) < ahora) return false

  return true
}

// Formatear el porcentaje para mostrarlo en pantalla.
// Ejemplo: 30 → "30%", 5.5 → "5.5%"
export function formatearPorcentaje(porcentaje: number): string {
  const redondeado = Number.isInteger(porcentaje)
    ? porcentaje
    : parseFloat(porcentaje.toFixed(1))
  return `${redondeado}%`
}
