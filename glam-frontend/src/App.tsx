import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import { AuthProvider } from './context/AuthContext'
import { CarritoProvider } from './context/CarritoContext'

// Layouts
import { PublicLayout } from './components/layout/PublicLayout'
import { AdminLayout } from './components/layout/AdminLayout'
import { RutaProtegida } from './components/layout/RutaProtegida'

// Páginas públicas
import { Home } from './pages/public/Home'
import { Catalogo } from './pages/public/Catalogo'
import { DetalleProducto } from './pages/public/DetalleProducto'
import { Cursos } from './pages/public/Cursos'
import { DetalleCurso } from './pages/public/DetalleCurso'
import { Login } from './pages/public/Login'
import { Registro } from './pages/public/Registro'
import { ConfirmarEmail } from './pages/public/ConfirmarEmail'
import { OlvidePassword } from './pages/public/OlvidePassword'
import { ResetPassword } from './pages/public/ResetPassword'
import { Privacidad } from './pages/public/Privacidad'

// Páginas de cliente (requieren sesión)
import { Carrito } from './pages/cliente/Carrito'
import { Checkout } from './pages/cliente/Checkout'
import { MiCuenta } from './pages/cliente/MiCuenta'
import { MisPedidos } from './pages/cliente/MisPedidos'
import { DetallePedido } from './pages/cliente/DetallePedido'
import { MisDirecciones } from './pages/cliente/MisDirecciones'
import { MisCursos } from './pages/cliente/MisCursos'

// Páginas de administración (requieren Admin/Empleado)
import { Dashboard } from './pages/admin/Dashboard'
import { AdminVentas } from './pages/admin/Ventas'
import { NuevaVenta } from './pages/admin/NuevaVenta'
import { AdminProductos } from './pages/admin/Productos'
import { AdminStock } from './pages/admin/Stock'
import { AdminCompras } from './pages/admin/Compras'
import { AdminClientes } from './pages/admin/Clientes'
import { AdminDescuentos } from './pages/admin/Descuentos'
import { AdminCursos } from './pages/admin/AdminCursos'
import { AdminReportes } from './pages/admin/Reportes'
import { AdminCategorias } from './pages/admin/Categorias'
import { DetalleVentaAdmin } from './pages/admin/DetalleVenta'
import { AdminConfiguracion } from './pages/admin/Configuracion'
import { AdminSesiones } from './pages/admin/Sesiones'

// =============================================
// APP - Árbol principal de rutas
// =============================================

export default function App() {
  return (
    <BrowserRouter>
      {/* AuthProvider y CarritoProvider envuelven todo para que cualquier
          componente pueda acceder al usuario y al carrito */}
      <AuthProvider>
        <CarritoProvider>
          <Routes>

            {/* ===================== RUTAS PÚBLICAS ===================== */}
            {/* PublicLayout agrega header y footer a todas estas rutas */}
            <Route element={<PublicLayout />}>
              <Route path="/" element={<Home />} />
              <Route path="/catalogo" element={<Catalogo />} />
              <Route path="/productos/:id" element={<DetalleProducto />} />
              <Route path="/cursos" element={<Cursos />} />
              <Route path="/cursos/:id" element={<DetalleCurso />} />
              <Route path="/login" element={<Login />} />
              <Route path="/registro" element={<Registro />} />
              <Route path="/confirmar-email" element={<ConfirmarEmail />} />
              <Route path="/olvide-password" element={<OlvidePassword />} />
              <Route path="/reset-password" element={<ResetPassword />} />
              <Route path="/privacidad" element={<Privacidad />} />

              {/* Carrito: público (cualquiera puede verlo, pero necesita sesión para comprar) */}
              <Route path="/carrito" element={<Carrito />} />

              {/* ============= RUTAS DE CLIENTE (sesión requerida) ============= */}
              {/* RutaProtegida redirige al login si no hay sesión */}
              <Route element={<RutaProtegida />}>
                <Route path="/checkout" element={<Checkout />} />
                <Route path="/mi-cuenta" element={<MiCuenta />} />
                <Route path="/mis-pedidos" element={<MisPedidos />} />
                <Route path="/mis-pedidos/:id" element={<DetallePedido />} />
                <Route path="/mis-direcciones" element={<MisDirecciones />} />
                <Route path="/mis-cursos" element={<MisCursos />} />
              </Route>
            </Route>

            {/* ============= RUTAS DE ADMINISTRACIÓN ============= */}
            {/* AdminLayout verifica rol admin/empleado y muestra el sidebar */}
            <Route path="/admin" element={<AdminLayout />}>
              <Route index element={<Dashboard />} />
              <Route path="ventas" element={<AdminVentas />} />
              <Route path="ventas/nueva" element={<NuevaVenta />} />
              <Route path="ventas/:id" element={<DetalleVentaAdmin />} />
              <Route path="productos" element={<AdminProductos />} />
              <Route path="stock" element={<AdminStock />} />
              <Route path="compras" element={<AdminCompras />} />
              <Route path="clientes" element={<AdminClientes />} />
              <Route path="descuentos" element={<AdminDescuentos />} />
              <Route path="cursos" element={<AdminCursos />} />
              <Route path="categorias" element={<AdminCategorias />} />
              <Route path="reportes" element={<AdminReportes />} />
              <Route path="configuracion" element={<AdminConfiguracion />} />
              <Route path="sesiones" element={<AdminSesiones />} />
            </Route>

            {/* Cualquier ruta desconocida → inicio */}
            <Route path="*" element={<Navigate to="/" replace />} />

          </Routes>
        </CarritoProvider>
      </AuthProvider>
    </BrowserRouter>
  )
}
