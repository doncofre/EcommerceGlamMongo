import { useRef, useState } from 'react'
import { FileUp, Download, X, AlertTriangle } from 'lucide-react'
import { getProductos } from '../../api/productos.api'
import type { ProductoListado } from '../../types/producto.types'
import { Button } from '../ui/Button'

// =============================================
// IMPORTAR CSV DE COMPRA
// 1) Muestra el formato esperado y permite bajar una plantilla.
// 2) Lee el CSV y deja mapear qué columna es cada dato.
// 3) Busca los productos por código de barras y devuelve las líneas
//    para cargarlas en el formulario de ingreso (no guarda nada solo).
// =============================================

export interface LineaCsvCompra {
  producto: ProductoListado
  cantidad: number
  precioUnitario: number
}

interface Props {
  onImportar: (lineas: LineaCsvCompra[]) => void
}

type Campo = 'codigo' | 'cantidad' | 'costo' | 'nombre'

const CAMPOS: { campo: Campo; texto: string; requerido: boolean; ayuda: string; alias: string[] }[] = [
  { campo: 'codigo', texto: 'Código de barras', requerido: true, ayuda: 'Para encontrar el producto', alias: ['codigo', 'codigobarra', 'codigodebarras', 'codbarra', 'ean', 'barcode', 'cod'] },
  { campo: 'cantidad', texto: 'Cantidad', requerido: true, ayuda: 'Unidades que ingresan', alias: ['cantidad', 'cant', 'unidades', 'qty'] },
  { campo: 'costo', texto: 'Costo unitario', requerido: false, ayuda: 'Si falta, se usa el costo actual del producto', alias: ['costo', 'costounitario', 'preciounitario', 'precio', 'preciocosto', 'unitario'] },
  { campo: 'nombre', texto: 'Nombre', requerido: false, ayuda: 'Solo informativo, para identificar filas', alias: ['nombre', 'producto', 'descripcion', 'detalle'] },
]

const PLANTILLA = 'codigo_barras;cantidad;costo_unitario;nombre\n6901234567890;12;850;Esmalte rojo\n6909876543210;5;1200,50;Lima 180/240\n'

const normalizar = (t: string) =>
  t.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^a-z0-9]/g, '')

// Parser CSV simple: detecta ; , o tab, respeta comillas
function parsearCsv(texto: string): string[][] {
  const limpio = texto.replace(/^﻿/, '')
  const primera = limpio.split(/\r?\n/)[0] ?? ''
  const sep = [';', '\t', ','].sort((a, b) => primera.split(b).length - primera.split(a).length)[0]
  const filas: string[][] = []
  let fila: string[] = [], celda = '', comillas = false
  for (let i = 0; i < limpio.length; i++) {
    const c = limpio[i]
    if (comillas) {
      if (c === '"' && limpio[i + 1] === '"') { celda += '"'; i++ }
      else if (c === '"') comillas = false
      else celda += c
    } else if (c === '"') comillas = true
    else if (c === sep) { fila.push(celda.trim()); celda = '' }
    else if (c === '\n' || c === '\r') {
      if (c === '\r' && limpio[i + 1] === '\n') i++
      fila.push(celda.trim()); celda = ''
      if (fila.some((x) => x !== '')) filas.push(fila)
      fila = []
    } else celda += c
  }
  fila.push(celda.trim())
  if (fila.some((x) => x !== '')) filas.push(fila)
  return filas
}

// Acepta "1200,50", "1.200,50", "1200.50", "$ 1.200"
function parsearNumero(t: string | undefined): number | null {
  if (!t) return null
  let s = t.replace(/[$\s]/g, '')
  if (s.includes(',')) s = s.replace(/\./g, '').replace(',', '.')
  else if (/^\d{1,3}(\.\d{3})+$/.test(s)) s = s.replace(/\./g, '')
  const n = Number(s)
  return Number.isFinite(n) ? n : null
}

// Excel a veces convierte códigos largos a notación científica (6.90123E+12)
const codigoValido = (t: string) => /^\d+$/.test(t)

export function ImportarCsvCompra({ onImportar }: Props) {
  const inputRef = useRef<HTMLInputElement>(null)
  const [abierto, setAbierto] = useState(false)
  const [nombreArchivo, setNombreArchivo] = useState('')
  const [encabezados, setEncabezados] = useState<string[]>([])
  const [filas, setFilas] = useState<string[][]>([])
  const [mapeo, setMapeo] = useState<Record<Campo, number>>({ codigo: -1, cantidad: -1, costo: -1, nombre: -1 })
  const [procesando, setProcesando] = useState(false)
  const [problemas, setProblemas] = useState<string[]>([])
  const [error, setError] = useState('')

  const reiniciar = () => {
    setNombreArchivo(''); setEncabezados([]); setFilas([]); setProblemas([]); setError('')
    setMapeo({ codigo: -1, cantidad: -1, costo: -1, nombre: -1 })
    if (inputRef.current) inputRef.current.value = ''
  }

  const descargarPlantilla = () => {
    const blob = new Blob(['﻿' + PLANTILLA], { type: 'text/csv;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url; a.download = 'plantilla_compra.csv'; a.click()
    URL.revokeObjectURL(url)
  }

  const leerArchivo = async (archivo: File) => {
    reiniciar()
    const datos = parsearCsv(await archivo.text())
    if (datos.length < 2) { setError('El archivo está vacío o solo tiene encabezados.'); return }
    const [enc, ...resto] = datos
    // Mapeo automático por nombre de columna
    const auto: Record<Campo, number> = { codigo: -1, cantidad: -1, costo: -1, nombre: -1 }
    CAMPOS.forEach(({ campo, alias }) => {
      auto[campo] = enc.findIndex((h) => alias.includes(normalizar(h)))
    })
    setNombreArchivo(archivo.name)
    setEncabezados(enc)
    setFilas(resto)
    setMapeo(auto)
  }

  const valor = (fila: string[], campo: Campo) => (mapeo[campo] >= 0 ? fila[mapeo[campo]] ?? '' : '')

  const aplicar = async () => {
    setProcesando(true); setError(''); setProblemas([])
    try {
      // Traemos el catálogo una vez y armamos un índice por código de barras
      const { items } = await getProductos({ porPagina: 100000 })
      const porCodigo = new Map<string, ProductoListado[]>()
      items.forEach((p) => {
        const c = p.codigoBarra?.trim()
        if (c) porCodigo.set(c, [...(porCodigo.get(c) ?? []), p])
      })

      const lineas: LineaCsvCompra[] = []
      const errores: string[] = []
      filas.forEach((fila, i) => {
        const nro = i + 2 // +1 encabezado, +1 base 1 (como lo ve Excel)
        const codigo = valor(fila, 'codigo').trim()
        const nombre = valor(fila, 'nombre')
        const ref = `Fila ${nro}${nombre ? ` (${nombre})` : ''}`
        if (!codigo) { errores.push(`${ref}: sin código de barras.`); return }
        if (!codigoValido(codigo)) { errores.push(`${ref}: código "${codigo}" inválido (¿Excel lo pasó a notación científica?).`); return }
        const cantidad = parsearNumero(valor(fila, 'cantidad'))
        if (cantidad === null || cantidad <= 0 || !Number.isInteger(cantidad)) { errores.push(`${ref}: cantidad inválida.`); return }
        const encontrados = porCodigo.get(codigo) ?? []
        if (encontrados.length === 0) { errores.push(`${ref}: no existe un producto activo con código ${codigo}.`); return }
        if (encontrados.length > 1) { errores.push(`${ref}: hay ${encontrados.length} productos con código ${codigo}, cargalo a mano.`); return }
        const producto = encontrados[0]
        const costoCsv = mapeo.costo >= 0 ? parsearNumero(valor(fila, 'costo')) : null
        if (mapeo.costo >= 0 && valor(fila, 'costo') && (costoCsv === null || costoCsv < 0)) {
          errores.push(`${ref}: costo inválido.`); return
        }
        lineas.push({ producto, cantidad, precioUnitario: costoCsv ?? producto.costo ?? 0 })
      })

      setProblemas(errores)
      if (lineas.length > 0) onImportar(lineas)
      if (errores.length === 0) { reiniciar(); setAbierto(false) }
    } catch {
      setError('No se pudo procesar el archivo. Intentá de nuevo.')
    } finally {
      setProcesando(false)
    }
  }

  const mapeoCompleto = CAMPOS.every((c) => !c.requerido || mapeo[c.campo] >= 0)

  if (!abierto) {
    return (
      <button type="button" onClick={() => setAbierto(true)}
        className="self-start flex items-center gap-2 text-sm text-glam-600 hover:text-glam-700 font-medium">
        <FileUp className="w-4 h-4" /> Importar desde CSV
      </button>
    )
  }

  return (
    <div className="border border-glam-200 rounded-xl p-4 bg-glam-50/40 flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <p className="text-sm font-semibold text-glam-700 flex items-center gap-2">
          <FileUp className="w-4 h-4" /> Importar desde CSV
        </p>
        <button type="button" onClick={() => { reiniciar(); setAbierto(false) }} className="text-gray-400 hover:text-gray-600">
          <X className="w-4 h-4" />
        </button>
      </div>

      {/* Formato esperado */}
      <div className="text-xs text-gray-600 bg-white rounded-lg border border-gray-100 p-3">
        <p className="font-medium text-gray-700 mb-1">Formato esperado (separado por <code>;</code> o <code>,</code>, con encabezados):</p>
        <pre className="bg-gray-50 rounded px-2 py-1.5 overflow-x-auto text-[11px] leading-relaxed">{PLANTILLA.trim()}</pre>
        <ul className="mt-2 space-y-0.5">
          {CAMPOS.map((c) => (
            <li key={c.campo}><strong>{c.texto}</strong>{c.requerido ? ' (obligatorio)' : ' (opcional)'}: {c.ayuda}.</li>
          ))}
        </ul>
        <p className="mt-1 text-gray-400">Los nombres de columna no tienen que ser exactos: después de subir el archivo elegís qué columna es cada dato.</p>
        <button type="button" onClick={descargarPlantilla} className="mt-2 flex items-center gap-1.5 text-glam-600 hover:text-glam-700 font-medium">
          <Download className="w-3.5 h-3.5" /> Descargar plantilla
        </button>
      </div>

      <input ref={inputRef} type="file" accept=".csv,text/csv,.txt"
        onChange={(e) => { const f = e.target.files?.[0]; if (f) leerArchivo(f) }}
        className="text-sm file:mr-3 file:rounded-lg file:border-0 file:bg-glam-100 file:px-3 file:py-1.5 file:text-glam-700 file:font-medium" />

      {error && <p className="text-xs text-red-600">{error}</p>}

      {/* Mapeo de columnas */}
      {encabezados.length > 0 && (
        <>
          <p className="text-xs text-gray-500">{nombreArchivo}: {filas.length} fila(s). Elegí qué columna corresponde a cada dato:</p>
          <div className="grid grid-cols-2 gap-2">
            {CAMPOS.map((c) => (
              <label key={c.campo} className="text-xs text-gray-600">
                {c.texto}{c.requerido && ' *'}
                <select value={mapeo[c.campo]} onChange={(e) => setMapeo({ ...mapeo, [c.campo]: Number(e.target.value) })}
                  className="input w-full text-sm mt-0.5">
                  <option value={-1}>{c.requerido ? 'Elegí una columna…' : '(no usar)'}</option>
                  {encabezados.map((h, i) => <option key={i} value={i}>{h || `Columna ${i + 1}`}</option>)}
                </select>
              </label>
            ))}
          </div>

          {/* Vista previa */}
          <div className="overflow-x-auto border border-gray-100 rounded-lg bg-white">
            <table className="w-full text-xs">
              <thead className="bg-gray-50 text-gray-400">
                <tr>{CAMPOS.map((c) => <th key={c.campo} className="text-left px-2 py-1 font-medium">{c.texto}</th>)}</tr>
              </thead>
              <tbody>
                {filas.slice(0, 5).map((f, i) => (
                  <tr key={i} className="border-t border-gray-50">
                    {CAMPOS.map((c) => <td key={c.campo} className="px-2 py-1 text-gray-700">{valor(f, c.campo) || <span className="text-gray-300">—</span>}</td>)}
                  </tr>
                ))}
              </tbody>
            </table>
            {filas.length > 5 && <p className="text-[11px] text-gray-400 px-2 py-1">…y {filas.length - 5} fila(s) más</p>}
          </div>

          <Button type="button" tamaño="sm" onClick={aplicar} cargando={procesando} disabled={!mapeoCompleto}>
            Cargar productos en el ingreso
          </Button>
        </>
      )}

      {problemas.length > 0 && (
        <div className="text-xs bg-amber-50 border border-amber-200 rounded-lg p-3 text-amber-800">
          <p className="font-medium flex items-center gap-1.5 mb-1">
            <AlertTriangle className="w-3.5 h-3.5" /> {problemas.length} fila(s) no se cargaron (el resto sí):
          </p>
          <ul className="list-disc pl-4 space-y-0.5 max-h-32 overflow-y-auto">
            {problemas.map((p, i) => <li key={i}>{p}</li>)}
          </ul>
        </div>
      )}
    </div>
  )
}
