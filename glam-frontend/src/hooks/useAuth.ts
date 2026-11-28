import { useContext } from 'react'
import { AuthContext } from '../context/AuthContext'

// =============================================
// useAuth Hook
// Simplifica el acceso al contexto de autenticación.
// Uso: const { usuario, login, logout } = useAuth()
// =============================================

export function useAuth() {
  return useContext(AuthContext)
}
