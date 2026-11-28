import { Link } from 'react-router-dom'
import type { ReactNode } from 'react'

// =============================================
// POLÍTICA DE PRIVACIDAD
// Página pública (/privacidad). También es el link que pide Google
// para el inicio de sesión con Google.
// =============================================

const EMAIL_CONTACTO = 'glamrosario.oficial@gmail.com'
const WHATSAPP = '+54 341 268-9793'
const ULTIMA_ACTUALIZACION = '22 de octubre de 2026'

function Seccion({ titulo, children }: { titulo: string; children: ReactNode }) {
  return (
    <section className="mb-8">
      <h2 className="text-lg font-semibold text-gray-900 mb-3">{titulo}</h2>
      <div className="flex flex-col gap-3 text-sm text-gray-600 leading-relaxed">{children}</div>
    </section>
  )
}

function Lista({ items }: { items: ReactNode[] }) {
  return (
    <ul className="list-disc pl-5 flex flex-col gap-1.5">
      {items.map((it, i) => <li key={i}>{it}</li>)}
    </ul>
  )
}

export function Privacidad() {
  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 py-10">
      <h1 className="text-2xl sm:text-3xl font-bold text-gray-900 mb-2">Política de privacidad</h1>
      <p className="text-sm text-gray-400 mb-8">Última actualización: {ULTIMA_ACTUALIZACION}</p>

      <div className="card p-5 sm:p-8">
        <Seccion titulo="1. Quiénes somos">
          <p>
            Glam (Glam Rosario) es una tienda de cosméticos, productos para uñas y maquillaje, con cursos de
            manicura, ubicada en Rosario, Santa Fe, Argentina. Esta política explica qué datos personales
            recolectamos en <strong>glamrosario.com.ar</strong>, para qué los usamos y qué derechos tenés sobre ellos,
            de acuerdo con la Ley N.º 25.326 de Protección de Datos Personales.
          </p>
          <p>
            Para cualquier consulta sobre tus datos podés escribirnos a{' '}
            <a href={`mailto:${EMAIL_CONTACTO}`} className="text-glam-600 hover:underline">{EMAIL_CONTACTO}</a>{' '}
            o por WhatsApp al {WHATSAPP}.
          </p>
        </Seccion>

        <Seccion titulo="2. Qué datos recolectamos">
          <p>Solo pedimos los datos necesarios para operar la tienda:</p>
          <Lista items={[
            <><strong>Datos de cuenta:</strong> nombre, apellido, email y contraseña (guardada cifrada, nunca en texto plano). Opcionalmente, DNI y teléfono.</>,
            <><strong>Datos de envío:</strong> las direcciones que cargues para recibir tus pedidos.</>,
            <><strong>Compras y cursos:</strong> historial de pedidos, productos comprados, montos, método de pago elegido, estado de envío y cursos a los que tenés acceso.</>,
            <><strong>Datos técnicos:</strong> fecha de registro y de último acceso, y los datos de sesión que tu navegador guarda para mantenerte conectado.</>,
          ]} />
          <p>
            <strong>No guardamos datos de tarjetas.</strong> Los pagos online los procesa Mercado Pago en su propia
            plataforma; nosotros solo recibimos la confirmación del pago.
          </p>
        </Seccion>

        <Seccion titulo="3. Inicio de sesión con Google">
          <p>
            Si elegís ingresar con tu cuenta de Google, Google nos comparte únicamente tu <strong>nombre</strong>,{' '}
            <strong>apellido</strong>, <strong>dirección de email</strong> (y si está verificada) y un identificador de tu cuenta.
            No accedemos a tu contraseña de Google, a tus contactos, a tu correo ni a ningún otro dato o servicio de tu cuenta.
          </p>
          <p>
            Usamos esos datos solo para crear tu cuenta en Glam o identificarte si ya tenías una con el mismo email.
            No los vendemos, no los usamos para publicidad y no los compartimos con terceros.
          </p>
          <p>
            El uso que hacemos de la información recibida de las APIs de Google cumple con la{' '}
            <a href="https://developers.google.com/terms/api-services-user-data-policy" target="_blank" rel="noopener noreferrer"
              className="text-glam-600 hover:underline">Política de Datos de Usuario de los Servicios de API de Google</a>,
            incluidos los requisitos de uso limitado.
          </p>
        </Seccion>

        <Seccion titulo="4. Para qué usamos tus datos">
          <Lista items={[
            'Crear y administrar tu cuenta e identificarte al ingresar.',
            'Procesar tus compras, pagos y envíos, y mostrarte tu historial de pedidos.',
            'Darte acceso a los cursos que compraste.',
            'Enviarte emails necesarios para el servicio: confirmación de cuenta, recuperación de contraseña y avisos sobre tus pedidos.',
            'Aplicar descuentos que correspondan a tu tipo de cliente.',
            'Cumplir obligaciones legales, contables e impositivas.',
          ]} />
          <p>No enviamos publicidad por email sin tu consentimiento.</p>
        </Seccion>

        <Seccion titulo="5. Con quién compartimos tus datos">
          <p>No vendemos ni alquilamos tus datos. Solo los compartimos, en lo estrictamente necesario, con:</p>
          <Lista items={[
            <><strong>Mercado Pago</strong>, para procesar los pagos online.</>,
            <><strong>El servicio de envío de emails</strong> que usamos para mandarte los correos de la cuenta y de tus pedidos.</>,
            <><strong>Empresas de envío o correo</strong>, con los datos de entrega de cada pedido.</>,
            <><strong>Autoridades</strong>, cuando una ley u orden judicial lo exija.</>,
          ]} />
        </Seccion>

        <Seccion titulo="6. Almacenamiento y seguridad">
          <p>
            Tus datos se guardan en nuestros servidores con medidas de seguridad razonables: conexión cifrada (HTTPS),
            contraseñas cifradas y acceso restringido al personal autorizado de Glam.
          </p>
          <p>
            Tu navegador guarda localmente los datos de tu sesión y el contenido del carrito para que no tengas que
            volver a ingresar en cada visita. No usamos cookies de publicidad ni herramientas de seguimiento de terceros.
          </p>
          <p>
            Conservamos tus datos mientras tengas una cuenta activa, y los datos de compras durante el tiempo que exijan
            las normas contables e impositivas.
          </p>
        </Seccion>

        <Seccion titulo="7. Tus derechos">
          <p>
            Podés pedirnos en cualquier momento <strong>acceder</strong> a tus datos, <strong>corregirlos</strong>,{' '}
            <strong>actualizarlos</strong> o <strong>eliminar tu cuenta</strong> y tus datos personales, escribiendo a{' '}
            <a href={`mailto:${EMAIL_CONTACTO}`} className="text-glam-600 hover:underline">{EMAIL_CONTACTO}</a>.
            Respondemos los pedidos de rectificación o supresión dentro de los plazos de la Ley 25.326.
            Si ingresaste con Google, también podés quitarle el acceso a Glam desde la configuración de tu cuenta de Google.
          </p>
          <p className="text-xs text-gray-500 bg-gray-50 rounded-lg p-3">
            El titular de los datos personales tiene la facultad de ejercer el derecho de acceso a los mismos en forma
            gratuita a intervalos no inferiores a seis meses, salvo que se acredite un interés legítimo al efecto conforme
            lo establecido en el artículo 14, inciso 3 de la Ley N.º 25.326. La Agencia de Acceso a la Información Pública,
            en su carácter de Órgano de Control de la Ley N.º 25.326, tiene la atribución de atender las denuncias y
            reclamos que interpongan quienes resulten afectados en sus derechos por incumplimiento de las normas vigentes
            en materia de protección de datos personales.
          </p>
        </Seccion>

        <Seccion titulo="8. Menores de edad">
          <p>
            La tienda está dirigida a mayores de 18 años. Si sos menor, usala con la autorización y supervisión de tu
            madre, padre o tutor.
          </p>
        </Seccion>

        <Seccion titulo="9. Cambios en esta política">
          <p>
            Podemos actualizar esta política. Si hacemos cambios importantes, lo vamos a avisar en el sitio. La fecha de la
            última actualización figura al principio de esta página.
          </p>
        </Seccion>

        <p className="text-sm text-gray-500 pt-2 border-t border-gray-100">
          <Link to="/" className="text-glam-600 hover:underline">Volver al inicio</Link>
        </p>
      </div>
    </div>
  )
}
