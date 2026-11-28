import { Link } from 'react-router-dom'

// =============================================
// FOOTER
// Pie de página con links útiles e info de contacto.
// =============================================

export function Footer() {
  return (
    <footer className="bg-glam-900 text-glam-100 mt-auto">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
        <div className="grid grid-cols-1 md:grid-cols-3 gap-8">

          {/* Marca */}
          <div>
            <h3 className="text-xl font-bold text-white mb-3">✨ Glam</h3>
            <p className="text-sm text-glam-300 leading-relaxed">
              Tu tienda de cosméticos, uñas y maquillaje. Calidad y estilo en cada producto.
            </p>
          </div>

          {/* Links */}
          <div>
            <h4 className="text-sm font-semibold text-white mb-3 uppercase tracking-wider">
              Navegación
            </h4>
            <ul className="flex flex-col gap-2">
              <li>
                <Link to="/catalogo" className="text-sm text-glam-300 hover:text-white transition-colors">
                  Productos
                </Link>
              </li>
              <li>
                <Link to="/cursos" className="text-sm text-glam-300 hover:text-white transition-colors">
                  Cursos
                </Link>
              </li>
            </ul>
          </div>

          {/* Contacto */}
          <div>
            <h4 className="text-sm font-semibold text-white mb-3 uppercase tracking-wider">
              Contacto
            </h4>
            <ul className="flex flex-col gap-2 text-sm text-glam-300">
              <li><a href="https://instagram.com/glamrosario" target="_blank" rel="noopener noreferrer">Instagram: @glamrosario</a></li>
              <li><a href="https://tiktok.com/@glamrosario" target="_blank" rel="noopener noreferrer">TikTok: @glamrosario</a></li>
              <li><a href="https://wa.me/543412689793" target="_blank" rel="noopener noreferrer">WhatsApp: +543412689793</a></li>
              <li><a href="mailto:glamrosario.oficial@gmail.com">glamrosario.oficial@gmail.com</a></li>
            </ul>
          </div>
        </div>

        <div className="mt-8 pt-6 border-t border-glam-800 text-center text-xs text-glam-400 flex flex-col sm:flex-row items-center justify-center gap-2 sm:gap-4">
          <span>© {new Date().getFullYear()} Glam. Todos los derechos reservados.</span>
          <Link to="/privacidad" className="hover:text-white transition-colors">Política de privacidad</Link>
        </div>
      </div>
    </footer>
  )
}
