import { useCallback, useRef, useState, type ReactNode } from 'react'
import { Modal } from '../components/ui/Modal'
import { Button } from '../components/ui/Button'

// =============================================
// useConfirmacion
// Modal de confirmación reutilizable (reemplaza al confirm() nativo del navegador).
// Uso:
//   const { confirmar, modalConfirmacion } = useConfirmacion()
//   if (!(await confirmar({ mensaje: '¿Eliminar?' }))) return
//   ...
//   return <>{...}{modalConfirmacion}</>
// =============================================

export interface OpcionesConfirmacion {
  titulo?: string
  mensaje: ReactNode
  textoConfirmar?: string
  textoCancelar?: string
  peligroso?: boolean
}

export function useConfirmacion() {
  const [opciones, setOpciones] = useState<OpcionesConfirmacion | null>(null)
  const resolverRef = useRef<((valor: boolean) => void) | null>(null)

  const confirmar = useCallback((opts: OpcionesConfirmacion) => {
    setOpciones(opts)
    return new Promise<boolean>((resolve) => {
      resolverRef.current = resolve
    })
  }, [])

  const cerrar = useCallback((resultado: boolean) => {
    resolverRef.current?.(resultado)
    resolverRef.current = null
    setOpciones(null)
  }, [])

  const cancelar = useCallback(() => cerrar(false), [cerrar])

  const modalConfirmacion = (
    <Modal abierto={opciones !== null} onCerrar={cancelar} titulo={opciones?.titulo ?? 'Confirmar eliminación'} tamaño="sm">
      <div className="flex flex-col gap-5">
        <div className="text-sm text-gray-600">{opciones?.mensaje}</div>
        <div className="flex gap-2 justify-end">
          <Button variante="secondary" type="button" onClick={cancelar}>
            {opciones?.textoCancelar ?? 'Cancelar'}
          </Button>
          <Button
            variante={opciones?.peligroso === false ? 'primary' : 'danger'}
            type="button"
            onClick={() => cerrar(true)}
            autoFocus
          >
            {opciones?.textoConfirmar ?? 'Eliminar'}
          </Button>
        </div>
      </div>
    </Modal>
  )

  return { confirmar, modalConfirmacion }
}
