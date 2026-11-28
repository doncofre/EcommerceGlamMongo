using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Security.Helpers;

namespace Glam.API;

/// <summary>
/// Inserta datos de prueba en la base de datos si aún no existen.
/// Solo se ejecuta en Development. Incluye usuarios, productos, ventas, etc.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedAsync(GlamDbContext db)
    {
        // Todas las inserciones están protegidas por chequeos de existencia.
        // Si ya hay datos, no vuelve a insertar nada.

        await SeedCategoriasAsync(db);
        await SeedProveedoresAsync(db);
        await SeedProductosAsync(db);
        await SeedUsuariosAsync(db);
        await SeedDescuentosAsync(db);
        await SeedCursosAsync(db);
        await SeedVentasDePruebaAsync(db);
    }

    // ──────────────────────────────────────────
    // CATEGORÍAS
    // ──────────────────────────────────────────
    private static async Task SeedCategoriasAsync(GlamDbContext db)
    {
        if (await db.Categorias.AnyAsync()) return;

        // Categorías raíz
        var esmaltes  = new Categoria { Nombre = "Esmaltes y Lacas" };
        var maquillaje = new Categoria { Nombre = "Maquillaje" };
        var cuidadoUñas = new Categoria { Nombre = "Cuidado de Uñas" };
        var accesorios = new Categoria { Nombre = "Accesorios Manicura" };
        var decoracion = new Categoria { Nombre = "Decoración de Uñas" };
        var cuidadoFacial = new Categoria { Nombre = "Cuidado Facial" };

        db.Categorias.AddRange(esmaltes, maquillaje, cuidadoUñas, accesorios, decoracion, cuidadoFacial);
        await db.SaveChangesAsync();

        // Subcategorías de Esmaltes y Lacas
        db.Categorias.AddRange(
            new Categoria { Nombre = "Esmaltes Clásicos",        CategoriaPadreId = esmaltes.Id },
            new Categoria { Nombre = "Esmaltes Semipermanentes",  CategoriaPadreId = esmaltes.Id },
            new Categoria { Nombre = "Esmaltes Gel UV/LED",       CategoriaPadreId = esmaltes.Id },
            new Categoria { Nombre = "Base y Top Coat",           CategoriaPadreId = esmaltes.Id }
        );

        // Subcategorías de Maquillaje
        db.Categorias.AddRange(
            new Categoria { Nombre = "Rostro",  CategoriaPadreId = maquillaje.Id },
            new Categoria { Nombre = "Labios",  CategoriaPadreId = maquillaje.Id },
            new Categoria { Nombre = "Ojos",    CategoriaPadreId = maquillaje.Id }
        );

        // Subcategorías de Cuidado de Uñas
        db.Categorias.AddRange(
            new Categoria { Nombre = "Tratamientos",   CategoriaPadreId = cuidadoUñas.Id },
            new Categoria { Nombre = "Aceites y Cremas", CategoriaPadreId = cuidadoUñas.Id }
        );

        // Subcategorías de Decoración
        db.Categorias.AddRange(
            new Categoria { Nombre = "Glitter y Brillos", CategoriaPadreId = decoracion.Id },
            new Categoria { Nombre = "Nail Art",           CategoriaPadreId = decoracion.Id }
        );

        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────
    // PROVEEDORES
    // ──────────────────────────────────────────
    private static async Task SeedProveedoresAsync(GlamDbContext db)
    {
        if (await db.Proveedores.AnyAsync()) return;

        db.Proveedores.AddRange(
            new Proveedor { Nombre = "Distribuidora Belleza SA",  Email = "ventas@belleza.com",    Telefono = "011-4555-1234" },
            new Proveedor { Nombre = "Importaciones Glam SRL",    Email = "pedidos@iglamm.com",    Telefono = "011-4222-9876" },
            new Proveedor { Nombre = "ProNails Argentina",         Email = "info@pronails.com.ar",  Telefono = "011-4888-5555" }
        );
        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────
    // PRODUCTOS
    // ──────────────────────────────────────────
    private static async Task SeedProductosAsync(GlamDbContext db)
    {
        if (await db.Productos.AnyAsync()) return;

        // Obtenemos los IDs de las categorías para asignarlos
        var catEsmaltes   = (await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Esmaltes y Lacas"))!;
        var catMaquillaje = (await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Maquillaje"))!;
        var catCuidado    = (await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Cuidado de Uñas"))!;
        var catAccesorios = (await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Accesorios Manicura"))!;
        var catDeco       = (await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Decoración de Uñas"))!;
        var catFacial     = (await db.Categorias.FirstOrDefaultAsync(c => c.Nombre == "Cuidado Facial"))!;

        db.Productos.AddRange(
            // Esmaltes
            new Producto { Nombre = "Esmalte Rojo Pasión",       Marca = "OPI",        PrecioVenta = 2500,  Costo = 1200, Stock = 45, CategoriaId = catEsmaltes.Id,   CodigoBarra = "7791234000001", Descripcion = "Esmalte rojo intenso de larga duración. Fórmula 3-free." },
            new Producto { Nombre = "Esmalte Rosa Nude",         Marca = "Essie",      PrecioVenta = 2800,  Costo = 1350, Stock = 38, CategoriaId = catEsmaltes.Id,   CodigoBarra = "7791234000002", Descripcion = "Tono nude delicado, perfecta para looks naturales." },
            new Producto { Nombre = "Esmalte Negro Mate",        Marca = "OPI",        PrecioVenta = 2500,  Costo = 1200, Stock = 30, CategoriaId = catEsmaltes.Id,   CodigoBarra = "7791234000003", Descripcion = "Negro mate intenso de secado rápido." },
            new Producto { Nombre = "Base Coat Fortalecedora",   Marca = "Sally Hansen",PrecioVenta = 1800, Costo = 850,  Stock = 25,  CategoriaId = catEsmaltes.Id,   CodigoBarra = "7791234000004", Descripcion = "Fortalece y protege las uñas antes del esmalte." },
            new Producto { Nombre = "Top Coat Brillo Extremo",   Marca = "Seche Vite", PrecioVenta = 2200,  Costo = 1050, Stock = 20,  CategoriaId = catEsmaltes.Id,   CodigoBarra = "7791234000005", Descripcion = "Sella el esmalte y aporta brillo espejo." },
            new Producto { Nombre = "Esmalte Coral Verano",      Marca = "Essie",      PrecioVenta = 2800,  Costo = 1350, Stock = 3,CategoriaId = catEsmaltes.Id,   CodigoBarra = "7791234000006", Descripcion = "Naranja coral vibrante para la temporada." },

            // Maquillaje
            new Producto { Nombre = "Base Líquida Cobertura Total",  Marca = "L'Oreal",    PrecioVenta = 4500, Costo = 2100, Stock = 22, CategoriaId = catMaquillaje.Id, CodigoBarra = "7791234000010", Descripcion = "Cobertura total de larga duración. SPF 20." },
            new Producto { Nombre = "Corrector Antojeras Beige",     Marca = "Maybelline", PrecioVenta = 3200, Costo = 1500, Stock = 18, CategoriaId = catMaquillaje.Id, CodigoBarra = "7791234000011", Descripcion = "Corrector cremoso para ojeras y imperfecciones." },
            new Producto { Nombre = "Rubor Melocotón Natural",       Marca = "NYX",        PrecioVenta = 2800, Costo = 1300, Stock = 15, CategoriaId = catMaquillaje.Id, CodigoBarra = "7791234000012", Descripcion = "Rubor en polvo tono melocotón para un look fresco." },
            new Producto { Nombre = "Labial Rojo Clásico",           Marca = "MAC",        PrecioVenta = 5500, Costo = 2600, Stock = 12, CategoriaId = catMaquillaje.Id, CodigoBarra = "7791234000013", Descripcion = "El clásico rojo MAC Ruby Woo. Mate y de larga duración." },
            new Producto { Nombre = "Máscara de Pestañas Volumen",   Marca = "L'Oreal",    PrecioVenta = 3800, Costo = 1800, Stock = 28, CategoriaId = catMaquillaje.Id, CodigoBarra = "7791234000014", Descripcion = "Volumen extremo y efecto 24h." },

            // Cuidado de uñas
            new Producto { Nombre = "Aceite Cutículas Argán",        Marca = "CND",         PrecioVenta = 1500, Costo = 700,  Stock = 40, CategoriaId = catCuidado.Id,    CodigoBarra = "7791234000020", Descripcion = "Aceite nutritivo con argán para cutículas secas." },
            new Producto { Nombre = "Crema Manos Reparadora",        Marca = "Neutrogena",  PrecioVenta = 1800, Costo = 850,  Stock = 35, CategoriaId = catCuidado.Id,    CodigoBarra = "7791234000021", Descripcion = "Crema de reparación intensiva para manos agrietadas." },
            new Producto { Nombre = "Tratamiento Uñas Frágiles",     Marca = "Mavala",      PrecioVenta = 2200, Costo = 1000, Stock = 20,  CategoriaId = catCuidado.Id,    CodigoBarra = "7791234000022", Descripcion = "Fortalece uñas quebradizas desde la primera aplicación." },

            // Accesorios
            new Producto { Nombre = "Kit Manicura 7 Piezas",         Marca = "Tweezerman", PrecioVenta = 6500, Costo = 3100, Stock = 15, CategoriaId = catAccesorios.Id, CodigoBarra = "7791234000030", Descripcion = "Set completo: alicates, tijera, empujador, lima y más." },
            new Producto { Nombre = "Limas Buffer Profesional x5",   Marca = "OPI",         PrecioVenta = 800,  Costo = 350,  Stock = 60, CategoriaId = catAccesorios.Id, CodigoBarra = "7791234000031", Descripcion = "Bloque buffer cuatro caras para pulido perfecto." },
            new Producto { Nombre = "Alicate Cuticulas Acero",       Marca = "Solingen",   PrecioVenta = 3500, Costo = 1650, Stock = 8,CategoriaId = catAccesorios.Id, CodigoBarra = "7791234000032", Descripcion = "Acero inoxidable alemán. Corte preciso." },

            // Decoración
            new Producto { Nombre = "Glitter Mix 6 Colores",         Marca = "Glam",        PrecioVenta = 1200, Costo = 500,  Stock = 50, CategoriaId = catDeco.Id,       CodigoBarra = "7791234000040", Descripcion = "Set de 6 glitters en colores intensos para nail art." },
            new Producto { Nombre = "Piedras Strass Surtidas",       Marca = "Glam",        PrecioVenta = 900,  Costo = 380,  Stock = 70, CategoriaId = catDeco.Id,       CodigoBarra = "7791234000041", Descripcion = "Bolsa con 200 strass surtidos tamaños SS3 a SS10." },
            new Producto { Nombre = "Stamping Nail Art Set",         Marca = "Bundle Monster",PrecioVenta = 3200,Costo = 1500, Stock = 12,  CategoriaId = catDeco.Id,       CodigoBarra = "7791234000042", Descripcion = "Set completo de stamping: 10 placas + stamper + raspador." },

            // Cuidado facial
            new Producto { Nombre = "Sérum Vitamina C 30ml",         Marca = "The Ordinary", PrecioVenta = 5500, Costo = 2600, Stock = 20, CategoriaId = catFacial.Id,     CodigoBarra = "7791234000050", Descripcion = "Sérum antioxidante con vitamina C al 10%. Ilumina y unifica." },
            new Producto { Nombre = "Hidratante SPF 30 Ligera",      Marca = "Cetaphil",     PrecioVenta = 4200, Costo = 1950, Stock = 18, CategoriaId = catFacial.Id,     CodigoBarra = "7791234000051", Descripcion = "Hidratación diaria con protección solar. Textura ligera." }
        );

        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────
    // USUARIOS
    // Contraseñas en texto plano (para pruebas):
    //   Admin:     admin@glam.com     / Admin123!
    //   Empleado:  empleado@glam.com  / Empleado123!
    //   Mayorista: mayorista@glam.com / Mayorista123!
    //   Cliente:   cliente@glam.com   / Cliente123!
    // ──────────────────────────────────────────
    private static async Task SeedUsuariosAsync(GlamDbContext db)
    {
        if (await db.Usuarios.AnyAsync()) return;

        var usuarios = new List<Usuario>
        {
            new Usuario
            {
                Nombre       = "Lucas",
                Apellido     = "Admin",
                Email        = "admin@glam.com",
                PasswordHash = PasswordHelper.Hashear("Admin123!"),
                TipoUsuarioId = 1, // Administrador
                DNI          = "30000001",
                Telefono     = "1100000001",
                FechaCreacion = DateTime.UtcNow,
                Activo       = true,
                EmailConfirmado = true // usuarios de prueba: pueden iniciar sesión directo
            },
            new Usuario
            {
                Nombre       = "Sofía",
                Apellido     = "Empleada",
                Email        = "empleado@glam.com",
                PasswordHash = PasswordHelper.Hashear("Empleado123!"),
                TipoUsuarioId = 2, // Empleado
                DNI          = "30000002",
                Telefono     = "1100000002",
                FechaCreacion = DateTime.UtcNow,
                Activo       = true,
                EmailConfirmado = true // usuarios de prueba: pueden iniciar sesión directo
            },
            new Usuario
            {
                Nombre       = "María",
                Apellido     = "Mayorista",
                Email        = "mayorista@glam.com",
                PasswordHash = PasswordHelper.Hashear("Mayorista123!"),
                TipoUsuarioId = 3, // Mayorista
                DNI          = "30000003",
                Telefono     = "1100000003",
                FechaCreacion = DateTime.UtcNow,
                Activo       = true,
                EmailConfirmado = true // usuarios de prueba: pueden iniciar sesión directo
            },
            new Usuario
            {
                Nombre       = "Ana",
                Apellido     = "Cliente",
                Email        = "cliente@glam.com",
                PasswordHash = PasswordHelper.Hashear("Cliente123!"),
                TipoUsuarioId = 4, // Minorista
                DNI          = "30000004",
                Telefono     = "1100000004",
                FechaCreacion = DateTime.UtcNow,
                Activo       = true,
                EmailConfirmado = true // usuarios de prueba: pueden iniciar sesión directo
            },
            new Usuario
            {
                Nombre       = "Julia",
                Apellido     = "Habitual",
                Email        = "habitual@glam.com",
                PasswordHash = PasswordHelper.Hashear("Habitual123!"),
                TipoUsuarioId = 5, // Cliente Habitual
                DNI          = "30000005",
                Telefono     = "1100000005",
                FechaCreacion = DateTime.UtcNow,
                Activo       = true,
                EmailConfirmado = true // usuarios de prueba: pueden iniciar sesión directo
            }
        };

        db.Usuarios.AddRange(usuarios);
        await db.SaveChangesAsync();

        // Dirección del cliente de prueba
        var clienteId = (await db.Usuarios.FirstOrDefaultAsync(u => u.Email == "cliente@glam.com"))!.Id;
        db.DireccionesEnvio.Add(new DireccionEnvio
        {
            UsuarioId   = clienteId,
            Calle       = "Av. Corrientes",
            Ciudad      = "Buenos Aires",
            Provincia   = "Buenos Aires",
            CodigoPostal = "C1043",
            EsPrincipal = true
        });
        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────
    // DESCUENTOS Y CUPONES
    // ──────────────────────────────────────────
    private static async Task SeedDescuentosAsync(GlamDbContext db)
    {
        if (await db.Descuentos.AnyAsync()) return;

        db.Descuentos.AddRange(
            new Descuento
            {
                Descripcion = "Descuento Mayoristas",
                Porcentaje    = 15,
                TipoDescuentoId = 3, // Por Tipo de Cliente
                TipoUsuarioId = 3,   // Mayorista
                Activo        = true,
                FechaInicio = DateTime.UtcNow
            },
            new Descuento
            {
                Descripcion = "Descuento Clientes Habituales",
                Porcentaje    = 10,
                TipoDescuentoId = 3, // Por Tipo de Cliente
                TipoUsuarioId = 5,   // Cliente Habitual
                Activo        = true,
                FechaInicio = DateTime.UtcNow
            },
            new Descuento
            {
                Descripcion        = "Promo Esmaltes",
                Porcentaje    = 8,
                TipoDescuentoId = 2, // Por Categoría
                Activo        = true,
                FechaInicio = DateTime.UtcNow
            }
        );

        // Descuentos por método de pago
        db.Descuentos.AddRange(
            new Descuento
            {
                Descripcion = "Descuento Pago con Débito",
                Porcentaje = 5,
                TipoDescuentoId = 5, // Por Método de Pago
                MetodoPagoId = 2,    // Tarjeta Débito
                Activo = true,
                FechaInicio = DateTime.UtcNow
            },
            new Descuento
            {
                Descripcion = "Descuento Pago con Transferencia",
                Porcentaje = 8,
                TipoDescuentoId = 5, // Por Método de Pago
                MetodoPagoId = 5,    // Transferencia Bancaria
                Activo = true,
                FechaInicio = DateTime.UtcNow
            }
        );
        await db.SaveChangesAsync();

        db.Cupones.AddRange(
            new Cupon
            {
                Codigo           = "GLAM10",
                Porcentaje       = 10,
                UsoMaximo        = 100,
                UsoActual     = 5,
                FechaFin = DateTime.UtcNow.AddMonths(3),
                Activo           = true,
                FechaInicio    = DateTime.UtcNow
            },
            new Cupon
            {
                Codigo           = "BIENVENIDA20",
                Porcentaje       = 20,
                UsoMaximo        = 50,
                UsoActual     = 0,
                FechaFin = DateTime.UtcNow.AddMonths(1),
                Activo           = true,
                FechaInicio    = DateTime.UtcNow
            }
        );

        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────
    // CURSOS
    // ──────────────────────────────────────────
    private static async Task SeedCursosAsync(GlamDbContext db)
    {
        if (await db.Cursos.AnyAsync()) return;

        db.Cursos.AddRange(
            new Curso
            {
                Nombre      = "Manicura Básica para Principiantes",
                Descripcion = "Aprende las técnicas fundamentales: preparación, esmaltado y acabado profesional.",
                Precio      = 8500,
                Activo      = true
            },
            new Curso
            {
                Nombre      = "Nail Art: Técnicas Avanzadas",
                Descripcion = "Stamping, acuarela, degradados, flores en 3D y decoraciones con strass.",
                Precio      = 12000,
                Activo      = true
            },
            new Curso
            {
                Nombre      = "Esmaltado en Gel Semipermanente",
                Descripcion = "Todo sobre el gel: aplicación, sellado con lámpara UV/LED, remoción y mantenimiento.",
                Precio      = 10500,
                Activo      = true
            }
        );
        await db.SaveChangesAsync();

        // Agregar videos a cada curso (se guardan embebidos en el documento del curso)
        var cursos = await db.Cursos.ToListAsync();
        foreach (var curso in cursos)
        {
            curso.Videos = new List<Video>
            {
                new Video { CursoId = curso.Id, Titulo = "Introducción y materiales necesarios",  VideoUrl = "https://www.youtube.com/embed/dQw4w9WgXcQ", Orden = 1 },
                new Video { CursoId = curso.Id, Titulo = "Preparación de la uña y cutículas", VideoUrl = "https://www.youtube.com/embed/dQw4w9WgXcQ", Orden = 2 },
                new Video { CursoId = curso.Id, Titulo = "Técnica de esmaltado paso a paso", VideoUrl = "https://www.youtube.com/embed/dQw4w9WgXcQ", Orden = 3 },
                new Video { CursoId = curso.Id, Titulo = "Acabado y mantenimiento", VideoUrl = "https://www.youtube.com/embed/dQw4w9WgXcQ", Orden = 4 }
            };
        }
        await db.SaveChangesAsync();
    }

    // ──────────────────────────────────────────
    // VENTAS DE PRUEBA
    // ──────────────────────────────────────────
    private static async Task SeedVentasDePruebaAsync(GlamDbContext db)
    {
        if (await db.Ventas.AnyAsync()) return;

        var clienteId  = (await db.Usuarios.FirstOrDefaultAsync(u => u.Email == "cliente@glam.com"))!.Id;
        var mayorId    = (await db.Usuarios.FirstOrDefaultAsync(u => u.Email == "mayorista@glam.com"))!.Id;
        var direccionId = (await db.DireccionesEnvio.FirstOrDefaultAsync(d => d.UsuarioId == clienteId))!.Id;

        var esmalteRojo = (await db.Productos.FirstOrDefaultAsync(p => p.CodigoBarra == "7791234000001"))!;
        var esmalteNude = (await db.Productos.FirstOrDefaultAsync(p => p.CodigoBarra == "7791234000002"))!;
        var kit         = (await db.Productos.FirstOrDefaultAsync(p => p.CodigoBarra == "7791234000030"))!;
        var labial      = (await db.Productos.FirstOrDefaultAsync(p => p.CodigoBarra == "7791234000013"))!;
        var mascara     = (await db.Productos.FirstOrDefaultAsync(p => p.CodigoBarra == "7791234000014"))!;

        // ── Venta 1: cliente online, pagada con tarjeta ──
        var venta1 = new Venta
        {
            UsuarioId         = clienteId,
            EstadoVentaId = 2, // Completada
            EsVentaLocal      = false,
            FechaVenta     = DateTime.UtcNow.AddDays(-10),
            Total             = 10600
        };
        db.Ventas.Add(venta1);
        await db.SaveChangesAsync();

        venta1.Detalles = new List<DetalleVenta>
        {
            new DetalleVenta { VentaId = venta1.Id, ProductoId = esmalteRojo.Id, Cantidad = 2, PrecioVenta = 2500 },
            new DetalleVenta { VentaId = venta1.Id, ProductoId = esmalteNude.Id, Cantidad = 2, PrecioVenta = 2800 }
        };
        db.Pagos.Add(new Pago
        {
            VentaId            = venta1.Id,
            MetodoPagoId       = 3, // Tarjeta Crédito
            EstadoPagoId   = 2, // Aprobado
            Monto              = 10600,
            FechaPago          = DateTime.UtcNow.AddDays(-10),
            ReferenciaExterna  = "stripe_pi_test_001"
        });
        db.Envios.Add(new Envio
        {
            VentaId           = venta1.Id,
            DireccionEnvioId  = direccionId,
            EstadoEnvioId = 3, // Entregado
            NroSeguimiento = "AR123456789",
            FechaEntrega      = DateTime.UtcNow.AddDays(-5)
        });

        // ── Venta 2: mayorista, pagada en efectivo (venta local) ──
        var venta2 = new Venta
        {
            UsuarioId         = mayorId,
            EstadoVentaId = 2, // Completada
            EsVentaLocal      = true,
            FechaVenta     = DateTime.UtcNow.AddDays(-5),
            Total             = 19500
        };
        db.Ventas.Add(venta2);
        await db.SaveChangesAsync();

        venta2.Detalles = new List<DetalleVenta>
        {
            new DetalleVenta { VentaId = venta2.Id, ProductoId = kit.Id,    Cantidad = 2, PrecioVenta = 6500 },
            new DetalleVenta { VentaId = venta2.Id, ProductoId = labial.Id, Cantidad = 1, PrecioVenta = 5500 }
        };
        db.Pagos.Add(new Pago
        {
            VentaId          = venta2.Id,
            MetodoPagoId     = 1, // Efectivo
            EstadoPagoId = 2, // Aprobado
            Monto            = 19500,
            FechaPago        = DateTime.UtcNow.AddDays(-5)
        });

        // ── Venta 3: cliente, pendiente de pago ──
        var venta3 = new Venta
        {
            UsuarioId         = clienteId,
            EstadoVentaId = 1, // Pendiente
            EsVentaLocal      = false,
            FechaVenta     = DateTime.UtcNow.AddDays(-1),
            Total             = 3800
        };
        db.Ventas.Add(venta3);
        await db.SaveChangesAsync();

        venta3.Detalles = new List<DetalleVenta>
        {
            new DetalleVenta { VentaId = venta3.Id, ProductoId = mascara.Id, Cantidad = 1, PrecioVenta = 3800 }
        };

        await db.SaveChangesAsync();
    }
}
