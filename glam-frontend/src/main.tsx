import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App'

// =============================================
// ENTRY POINT
// Monta la app React en el div#root del index.html
// StrictMode ayuda a detectar errores en desarrollo
// =============================================

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>
)
