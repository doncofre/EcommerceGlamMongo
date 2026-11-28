# ✨ Glam — E-commerce de cosmética y manicura

Trabajo Práctico Final — **Metodologías y Desarrollos Web** (UAI, 2026).

Tienda online con catálogo público, carrito, checkout, cursos en video y un panel de
administración completo (productos, categorías, cursos, descuentos, cupones, ventas,
reportes y sesiones). API REST en **.NET 10 + MongoDB** y frontend en **React + TypeScript**.

🌐 **Demo:** `https://<completar-url-de-render>` · 📚 **Swagger:** `https://<completar-url-de-render>/api/docs`

---

## 👥 Integrantes y modelos

| Integrante | GitHub | Modelo (CRUD) | Recurso REST | Baja |
|---|---|---|---|---|
| _Nombre Apellido_ | `@usuario` | **Producto** | `/api/productos` | lógica (`activo = false`) |
| _Nombre Apellido_ | `@usuario` | **Curso** | `/api/cursos` | lógica (`activo = false`) |
| _Nombre Apellido_ | `@usuario` | **Descuento** (+ Cupón) | `/api/descuentos` | física |

> Cada integrante desarrolló su modelo de punta a punta (entidad, DTOs con validaciones,
> repositorio, servicio, controlador, pantalla de admin) en su propia rama y Pull Request.

### Atributos de cada modelo

| Modelo | Atributos principales (tipos) |
|---|---|
| **Producto** | `nombre` (string), `marca` (string), `precioVenta` (decimal), `costo` (decimal), `stock` (int), `activo` (bool), `fechaCreacion` (DateTime), `categoriaId` (int) |
| **Curso** | `nombre` (string), `descripcion` (string), `precio` (decimal), `imagenUrl` (string), `activo` (bool), `videos` (array embebido) |
| **Descuento** | `descripcion` (string), `porcentaje` (decimal), `tipoDescuentoId` (int), `fechaInicio` / `fechaFin` (DateTime), `activo` (bool) |

---

## 🧰 Stack

| Capa | Tecnología |
|---|---|
| Backend | C# · .NET 10 · ASP.NET Core Web API · arquitectura en capas (API / Services / Data / Security / ExternalServices) |
| Base de datos | **MongoDB** (NoSQL) — driver oficial `MongoDB.Driver` · MongoDB Atlas en producción |
| Autenticación | JWT + refresh tokens persistidos (sesiones) · BCrypt · Login con Google (opcional) |
| Frontend | React 18 · TypeScript · Vite · Tailwind CSS · React Router 6 · Context API (estado global) · Axios |
| Documentación | Swagger 2.0 en `/api/docs` |
| Tests | xUnit + Moq |
| CI/CD | GitHub Actions (build + tests en cada PR) · Docker · Render |

---

## ✅ Funcionalidades según la consigna

- **CRUD REST** completo por modelo: `GET /api/<recurso>`, `GET /api/<recurso>/{id}`, `POST`, `PUT /{id}`, `DELETE /{id}`.
- **Códigos HTTP**: `201` al crear, `204` al eliminar, `400` validación (con mensajes por campo),
  `401` sin sesión, `403` sin permisos, `404` inexistente.
- **Baja lógica** (productos, cursos, categorías, usuarios) y **baja física** (descuentos, cupones).
- **Registro / login / logout** con usuarios y **sesiones guardadas en MongoDB** (colección `refreshTokens`).
  El logout revoca la sesión en la base y redirige al **inicio**.
- **Roles `user` y `admin`**: todo registro recibe `user`. `admin` entra al panel `/admin`; un `user`
  que intenta entrar es redirigido y la API responde `403`.
  > El sistema además guarda un *tipo de cliente* (Minorista, Mayorista, Cliente Habitual,
  > Empleado, Administrador) que se usa para precios y descuentos. El rol se deriva del tipo:
  > Administrador/Empleado → `admin`; el resto → `user`.
- **Frontend**: catálogo público con datos, validaciones en login/registro y en todos los
  formularios del admin, **modal de confirmación antes de cada eliminación**, rutas privadas que
  redirigen al login y estado global (Context API para sesión y carrito).

### Puntos opcionales implementados
- 🔐 **Login con Google** (`POST /api/auth/google`).
- 📄 **Paginación** `GET /api/productos?page=1&limit=12` (responde `items`, `page`, `limit`, `total`, `totalPages`).
- 🛡️ **Panel de sesiones y permisos**: `/admin/sesiones` lista las sesiones activas y permite cerrarlas;
  `/admin/clientes` permite cambiar el rol.
- 📚 **Swagger 2.0** en `/api/docs`.

---

## 🚀 Instalación local

### Requisitos
- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org)
- MongoDB: una base gratuita en [MongoDB Atlas](https://www.mongodb.com/atlas) **o** Docker (`docker compose up mongodb`)

### 1. Clonar
```bash
git clone https://github.com/<organizacion>/<repo>.git
cd <repo>
```

### 2. API
```bash
cd glam-api
cp Glam.API/appsettings.Development.example.json Glam.API/appsettings.Development.json
# Editar ConnectionStrings:MongoDb con tu cadena de MongoDB (y la clave JWT)
dotnet run --project Glam.API
```
La API queda en `http://localhost:50742` y Swagger en `http://localhost:50742/api/docs`.
Al arrancar crea sola las colecciones, índices y datos de ejemplo (no hay migraciones).

### 3. Frontend
```bash
cd glam-frontend
npm install
npm run dev
```
Abrir `http://localhost:3000` (Vite redirige `/api` a la API).

### 4. Tests
```bash
cd glam-api && dotnet test
```

### Usuarios de prueba (se crean con los datos de ejemplo)

| Rol | Email | Contraseña |
|---|---|---|
| admin | admin@glam.com | Admin123! |
| admin (empleado) | empleado@glam.com | Empleado123! |
| user | cliente@glam.com | Cliente123! |
| user (mayorista) | mayorista@glam.com | Mayorista123! |

---

## 🔑 Variables de entorno

Nunca se suben al repositorio (`.gitignore` excluye `.env` y `appsettings.Development.json`).
Ver [`glam-api/.env.example`](glam-api/.env.example) y [`glam-frontend/.env.example`](glam-frontend/.env.example).

| Variable (API) | Descripción | Obligatoria |
|---|---|---|
| `ConnectionStrings__MongoDb` | Cadena de conexión `mongodb+srv://...` de Atlas | ✅ |
| `MongoDb__DatabaseName` | Nombre de la base (default `GlamDB`) | |
| `JwtSettings__Secret` | Clave para firmar JWT (mín. 32 caracteres) | ✅ |
| `JwtSettings__Issuer` / `JwtSettings__Audience` | Emisor / audiencia del JWT | |
| `FrontendUrl` | URL pública del frontend (links de emails) | |
| `SembrarDatosDeEjemplo` | `true` carga datos de ejemplo si la base está vacía | |
| `Auth__RequerirConfirmacionEmail` | `true` exige confirmar el email (requiere SendGrid) | |
| `Google__ClientId` | Client ID de OAuth para login con Google | |
| `SendGrid__ApiKey` | API key de SendGrid (emails) | |
| `MercadoPago__AccessToken` | Token de Mercado Pago (pagos online) | |

| Variable (Frontend) | Descripción |
|---|---|
| `VITE_API_URL` | Solo si la API está en otro dominio. Por defecto usa `/api`. |

---

## ☁️ Deploy (Render + MongoDB Atlas)

Front y API se despliegan **juntos en un solo servicio**: el [`Dockerfile`](Dockerfile) de la raíz
compila el frontend y la API los sirve en la misma URL.

1. **MongoDB Atlas** → crear cluster gratuito (M0) → *Database Access*: crear usuario →
   *Network Access*: permitir `0.0.0.0/0` → *Connect → Drivers*: copiar la cadena `mongodb+srv://...`.
2. **Render** → *New → Blueprint* → elegir este repo (usa [`render.yaml`](render.yaml)).
   Completar `ConnectionStrings__MongoDb` y `FrontendUrl`.
3. Al primer arranque se cargan los datos de ejemplo y los usuarios de prueba.
4. (Login con Google) agregar la URL de Render en *Authorized JavaScript origins* del Client ID.

---

## 🔀 Flujo de trabajo (Git)

- `main` está protegida: **no se commitea directo**, todo entra por **Pull Request**.
- Una rama por funcionalidad: `feature/productos`, `feature/cursos`, `feature/descuentos`, `fix/...`.
- Commits chicos y descriptivos (`feat: ...`, `fix: ...`, `docs: ...`).
- Cada PR lleva descripción (qué cambia y cómo probarlo) y tiene que pasar el CI
  ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)): build + tests de la API, build del
  frontend y chequeo de que no haya archivos de secretos en el historial.

---

## 🗂️ Estructura

```
├── glam-api/                 API .NET 10
│   ├── Glam.API/             Controladores, middleware, Program.cs, Swagger
│   ├── Glam.Services/        Lógica de negocio y DTOs (con validaciones)
│   ├── Glam.Data/            Entidades, contexto MongoDB, repositorios
│   ├── Glam.Security/        JWT, BCrypt, Google, políticas por rol
│   ├── Glam.ExternalServices/ SendGrid, Mercado Pago
│   └── Glam.Tests/           Tests xUnit
├── glam-frontend/            React + TypeScript + Vite
│   └── src/ (api, components, context, hooks, pages, types)
├── Dockerfile                Imagen única front + API (deploy)
└── render.yaml               Blueprint de Render
```

### Cómo se guardan los datos en MongoDB
- Una colección por entidad (`productos`, `cursos`, `descuentos`, `usuarios`, `refreshTokens`, …), campos en camelCase.
- Documentos embebidos donde corresponde: los ítems de cada venta/compra y los videos de cada curso.
- Ids numéricos autoincrementales (colección `contadores`), importes en `Decimal128`, fechas en UTC.
- Colecciones con collation `es` (búsquedas sin distinguir mayúsculas) e índices únicos (email, código de cupón, token).
