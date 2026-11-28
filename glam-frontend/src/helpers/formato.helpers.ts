// =============================================
// HELPERS DE FORMATO
// Funciones para formatear números, fechas y texto.
// =============================================

// Formatear un número como precio en pesos argentinos.
// Ejemplo: 1234.5 → "$1.234,50"
export function formatearPrecio(valor: number): string {
  return new Intl.NumberFormat('es-AR', {
    style: 'currency',
    currency: 'ARS',
    minimumFractionDigits: 2,
  }).format(valor)
}

// Formatear una fecha ISO a formato legible en español.
// Ejemplo: "2024-03-15T10:30:00" → "15/03/2024"
export function formatearFecha(fechaIso: string): string {
  const utc = fechaIso.endsWith('Z') || fechaIso.includes('+') ? fechaIso : fechaIso + 'Z'
  return new Intl.DateTimeFormat('es-AR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone: 'America/Argentina/Buenos_Aires',
  }).format(new Date(utc))
}

// Formatear fecha y hora.
// Ejemplo: "2024-03-15T10:30:00" → "15/03/2024, 10:30 p. m."
// Las fechas del backend vienen en UTC sin 'Z'. Se le agrega 'Z' para forzar
// interpretación UTC correcta y se muestra en zona horaria Argentina (UTC-3).
export function formatearFechaHora(fechaIso: string): string {
  const utc = fechaIso.endsWith('Z') || fechaIso.includes('+') ? fechaIso : fechaIso + 'Z'
  return new Intl.DateTimeFormat('es-AR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZone: 'America/Argentina/Buenos_Aires',
  }).format(new Date(utc))
}

// Capitalizar la primera letra de un string.
// Ejemplo: "hola mundo" → "Hola mundo"
export function capitalizar(texto: string): string {
  if (!texto) return ''
  return texto.charAt(0).toUpperCase() + texto.slice(1).toLowerCase()
}

// Truncar un texto largo con puntos suspensivos.
// Ejemplo: truncar("Hola mundo cruel", 8) → "Hola mun..."
export function truncar(texto: string, largo: number): string {
  if (texto.length <= largo) return texto
  return texto.slice(0, largo) + '...'
}

// Formatear un número de teléfono argentino.
// Ejemplo: "1112345678" → "+54 11 1234-5678"
export function formatearTelefono(tel: string): string {
  const limpio = tel.replace(/\D/g, '')
  if (limpio.length === 10) {
    return `+54 ${limpio.slice(0, 2)} ${limpio.slice(2, 6)}-${limpio.slice(6)}`
  }
  return tel
}
