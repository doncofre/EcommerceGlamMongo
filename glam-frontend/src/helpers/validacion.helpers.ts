// =============================================
// VALIDACIONES DE FORMULARIOS (lado cliente)
// Mismas reglas que valida la API (DataAnnotations de los DTOs),
// así el usuario ve el error antes de enviar.
// =============================================

export type Errores<T extends string = string> = Partial<Record<T, string>>

const REGEX_EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/

export function validarEmail(email: string): string | undefined {
  if (!email.trim()) return 'El email es obligatorio.'
  if (!REGEX_EMAIL.test(email.trim())) return 'Ingresá un email válido (ej: nombre@dominio.com).'
  return undefined
}

export function validarPassword(password: string): string | undefined {
  if (!password) return 'La contraseña es obligatoria.'
  if (password.length < 8) return 'La contraseña debe tener al menos 8 caracteres.'
  if (!/[A-Za-z]/.test(password) || !/\d/.test(password))
    return 'La contraseña debe tener al menos una letra y un número.'
  return undefined
}

export function validarTexto(valor: string, campo: string, min = 2, max = 100): string | undefined {
  const v = valor.trim()
  if (!v) return `${campo} es obligatorio.`
  if (v.length < min) return `${campo} debe tener al menos ${min} caracteres.`
  if (v.length > max) return `${campo} no puede superar ${max} caracteres.`
  return undefined
}

export function validarDni(dni: string): string | undefined {
  if (!dni.trim()) return 'El DNI es obligatorio.'
  if (!/^\d{7,8}$/.test(dni.trim())) return 'El DNI debe tener 7 u 8 dígitos, sin puntos.'
  return undefined
}

export function validarNumero(
  valor: number | string | undefined | null,
  campo: string,
  { min = 0, max, entero = false, obligatorio = true }: { min?: number; max?: number; entero?: boolean; obligatorio?: boolean } = {},
): string | undefined {
  if (valor === '' || valor === undefined || valor === null || Number.isNaN(Number(valor)))
    return obligatorio ? `${campo} es obligatorio.` : undefined
  const n = Number(valor)
  if (entero && !Number.isInteger(n)) return `${campo} debe ser un número entero.`
  if (n < min) return min === 0 ? `${campo} no puede ser negativo.` : `${campo} debe ser mayor o igual a ${min}.`
  if (max !== undefined && n > max) return `${campo} no puede ser mayor a ${max}.`
  return undefined
}

/** Devuelve solo las claves con error (para saber si el formulario es válido). */
export function limpiarErrores<T extends string>(errores: Errores<T>): Errores<T> {
  return Object.fromEntries(Object.entries(errores).filter(([, v]) => !!v)) as Errores<T>
}

/** Extrae el mensaje de error que devuelve la API ({ mensaje }) de un error de axios. */
export function mensajeDeError(err: unknown, porDefecto: string): string {
  return (err as { response?: { data?: { mensaje?: string } } })?.response?.data?.mensaje || porDefecto
}
