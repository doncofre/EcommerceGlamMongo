import { useEffect, useRef, useState } from 'react'
import { Check } from 'lucide-react'
import { actualizarStock } from '../../api/productos.api'

// =============================================
// STOCK EDITABLE EN LA TABLA DE PRODUCTOS
// Clic en el número → se edita. Enter o salir del campo guarda, Escape cancela.
// =============================================

interface Props {
  productoId: number
  stock: number
  onGuardado: (nuevoStock: number) => void
}

export function StockEditable({ productoId, stock, onGuardado }: Props) {
  const [editando, setEditando] = useState(false)
  const [valor, setValor] = useState(String(stock))
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState(false)
  const [ok, setOk] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)

  useEffect(() => { if (!editando) setValor(String(stock)) }, [stock, editando])
  useEffect(() => { if (editando) inputRef.current?.select() }, [editando])

  const guardar = async () => {
    const nuevo = Number(valor)
    if (valor.trim() === '' || !Number.isInteger(nuevo) || nuevo < 0) { setError(true); return }
    if (nuevo === stock) { setEditando(false); return }
    setGuardando(true)
    setError(false)
    try {
      await actualizarStock(productoId, nuevo)
      onGuardado(nuevo)
      setEditando(false)
      setOk(true)
      setTimeout(() => setOk(false), 1500)
    } catch {
      setError(true)
    } finally {
      setGuardando(false)
    }
  }

  if (!editando) {
    return (
      <button type="button" onClick={() => setEditando(true)} title="Clic para modificar el stock"
        className={`inline-flex items-center gap-1 px-2 py-1 -mx-2 rounded-md border border-transparent hover:border-gray-200 hover:bg-white
          ${stock === 0 ? 'text-red-600 font-medium' : 'text-gray-600'}`}>
        {stock}
        {ok && <Check className="w-3.5 h-3.5 text-green-500" />}
      </button>
    )
  }

  return (
    <input
      ref={inputRef}
      type="number"
      inputMode="numeric"
      min={0}
      step={1}
      value={valor}
      disabled={guardando}
      onChange={(e) => { setValor(e.target.value); setError(false) }}
      onBlur={guardar}
      onKeyDown={(e) => {
        if (e.key === 'Enter') { e.preventDefault(); guardar() }
        if (e.key === 'Escape') { setValor(String(stock)); setError(false); setEditando(false) }
      }}
      className={`input w-20 py-1 text-sm ${error ? 'border-red-400 focus:ring-red-200' : ''}`}
      aria-label="Nuevo stock"
    />
  )
}
