import { Link } from 'react-router-dom'
import { ShoppingBag, Star, Video } from 'lucide-react'
import { Button } from '../../components/ui/Button'

// =============================================
// HOME PAGE
// Landing page pública. No requiere autenticación.
// =============================================

export function Home() {
  return (
    <div className="flex flex-col">

      {/* Hero */}
      <section className="bg-gradient-to-br from-glam-50 to-glam-100 py-20 px-4">
        <div className="max-w-4xl mx-auto text-center">
          <h1 className="text-4xl md:text-5xl font-bold text-glam-800 mb-4 leading-tight">
            Tu tienda de belleza ✨
          </h1>
          <p className="text-lg text-glam-600 mb-8 max-w-xl mx-auto">
            Cosméticos, esmaltes, accesorios de uñas y cursos de manicura profesional.
            Todo en un solo lugar.
          </p>
          <div className="flex flex-col sm:flex-row gap-3 justify-center">
            <Link to="/catalogo">
              <Button tamaño="lg">
                <ShoppingBag className="w-5 h-5" />
                Ver productos
              </Button>
            </Link>
            <Link to="/cursos">
              <Button variante="secondary" tamaño="lg">
                <Video className="w-5 h-5" />
                Cursos de manicura
              </Button>
            </Link>
          </div>
        </div>
      </section>

      {/* Beneficios */}
      <section className="py-16 px-4 bg-white">
        <div className="max-w-5xl mx-auto">
          <h2 className="text-2xl font-bold text-gray-800 text-center mb-10">
            ¿Por qué elegirnos?
          </h2>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-8">
            <div className="text-center">
              <div className="w-14 h-14 bg-glam-100 rounded-full flex items-center justify-center mx-auto mb-4">
                <Star className="w-6 h-6 text-glam-600" />
              </div>
              <h3 className="font-semibold text-gray-800 mb-2">Productos de calidad</h3>
              <p className="text-sm text-gray-500">
                Seleccionamos los mejores productos del mercado para vos.
              </p>
            </div>
            <div className="text-center">
              <div className="w-14 h-14 bg-glam-100 rounded-full flex items-center justify-center mx-auto mb-4">
                <ShoppingBag className="w-6 h-6 text-glam-600" />
              </div>
              <h3 className="font-semibold text-gray-800 mb-2">Envíos a todo el país</h3>
              <p className="text-sm text-gray-500">
                Comprá online y recibilo en la puerta de tu casa.
              </p>
            </div>
            <div className="text-center">
              <div className="w-14 h-14 bg-glam-100 rounded-full flex items-center justify-center mx-auto mb-4">
                <Video className="w-6 h-6 text-glam-600" />
              </div>
              <h3 className="font-semibold text-gray-800 mb-2">Cursos online</h3>
              <p className="text-sm text-gray-500">
                Aprendé técnicas de manicura con nuestros tutoriales en video.
              </p>
            </div>
          </div>
        </div>
      </section>

      {/* CTA Registro */}
      
    </div>
  )
}
