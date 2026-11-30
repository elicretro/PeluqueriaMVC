# Informe de funcionamiento y arquitectura — Peluquería Canina

## 1. Resumen para la presentación

**Peluquería Canina** es una aplicación web para administrar clientes, empleados, mascotas, turnos y productos, además de registrar compras de productos. Está construida como una aplicación **ASP.NET Core MVC con Razor**: el servidor procesa las solicitudes, consulta la base de datos mediante Entity Framework Core y devuelve páginas HTML. Las vistas usan Bootstrap y JavaScript local para la interfaz.

La aplicación distingue principalmente dos roles:

- **Cliente:** puede acceder a sus mascotas y turnos, consultar productos, usar el carrito, confirmar compras y consultar sus compras.
- **Empleado:** puede gestionar información del negocio, como personas, productos, turnos y compras.

El flujo arquitectónico principal es:

```text
Navegador
   │ solicitud HTTP
   ▼
ASP.NET Core: rutas y autorización
   │
   ▼
Controller ── usa ──► PeluqueriaContext / Entity Framework Core
   │                             │
   │                             ▼
   │                         SQL Server
   ▼
Vista Razor (.cshtml) + Layout + Bootstrap/CSS/JavaScript
   │ HTML renderizado
   ▼
Navegador
```

## 2. Tecnologías y dependencias

### Plataforma y backend

| Tecnología / paquete declarado | Versión o configuración | Función en el proyecto |
|---|---:|---|
| .NET / ASP.NET Core Web SDK | `net10.0` | Plataforma para ejecutar la aplicación web y sus componentes MVC. |
| C# | Incluido en el SDK .NET | Lenguaje de controladores, modelos, configuración y lógica de negocio. |
| ASP.NET Core MVC y Razor | Incluidos en el Web SDK | Controladores, rutas, Tag Helpers y generación de páginas HTML desde vistas `.cshtml`. |
| ASP.NET Core Identity EntityFrameworkCore | `10.0.10` | Usuarios, contraseñas, roles, inicio/cierre de sesión y almacenamiento de identidad en EF Core. |
| Entity Framework Core | `10.0.10` | Mapeo objeto-relacional y consultas/guardado de entidades. |
| Entity Framework Core Relational | `10.0.10` | Funcionalidad relacional usada por el proveedor de base de datos. |
| Entity Framework Core SQL Server | `10.0.10` | Proveedor que conecta EF Core con SQL Server. |
| Entity Framework Core InMemory | `10.0.10` | Proveedor de base en memoria declarado; `StartUp.cs` configura SQL Server para la ejecución normal. |
| Entity Framework Core Tools | `10.0.10` | Herramientas de diseño para crear y aplicar migraciones. |
| Microsoft.VisualStudio.Web.CodeGeneration.Design | `10.0.2` | Herramientas de scaffolding para generar componentes MVC durante desarrollo. |
| NuGet.Packaging | `7.6.0` | Biblioteca de manejo de paquetes NuGet declarada por el proyecto. |
| NuGet.Protocol | `7.6.0` | Biblioteca de acceso a protocolos y fuentes NuGet declarada por el proyecto. |

Los paquetes NuGet aparecen declarados en `PeluqueriaCanina/PeluqueriaCanina.csproj`. Su presencia no implica que todos participen del flujo de usuario en tiempo de ejecución.

### Interfaz y recursos del navegador

| Recurso | Versión identificada en los archivos locales | Función |
|---|---:|---|
| Bootstrap | `5.3.3` | Diseño responsive, grillas, formularios, navegación, tablas, botones y componentes visuales. |
| jQuery | `3.7.1` | Biblioteca JavaScript disponible localmente; se carga desde el layout. |
| jQuery Validation | `1.21.0` | Validación de formularios en el navegador cuando las vistas incluyen los scripts correspondientes. |
| jQuery Validation Unobtrusive | Copia local; el archivo no publica versión en su encabezado | Conecta las reglas de validación de ASP.NET Core con jQuery Validation. |
| JavaScript propio | `wwwroot/js/site.js` | Espacio para código global del cliente; actualmente contiene solo el archivo base generado por la plantilla. |

Las bibliotecas se sirven desde `wwwroot/lib`; el layout no depende de CDN externos para Bootstrap o jQuery. No se encontró una aplicación frontend SPA ni un flujo npm/Vite en la estructura revisada.

## 3. Organización de carpetas y archivos

### Raíz del repositorio

- **`PeluqueriaCaninaApp.slnx`**: solución de Visual Studio; incluye el proyecto web.
- **`PeluqueriaCanina/`**: proyecto principal de la aplicación.
- **`.gitignore` / `.gitattributes`**: reglas de Git para archivos ignorados y atributos del repositorio.
- **`INFORME_FUNCIONAMIENTO_PROYECTO.md`**: este documento de referencia para exposición.
- **`INFORME_POSIBLES_ERRORES.md`**: observaciones y riesgos detectados en una revisión estática; no reemplaza pruebas funcionales.
- **`BRIEF_FRONTEND_PARA_IA.md`**: contexto y alcance sugerido para continuar el trabajo visual.

### Proyecto `PeluqueriaCanina`

- **`PeluqueriaCanina.csproj`**: define .NET objetivo, nullable/implicit usings y dependencias NuGet.
- **`Program.cs`**: punto de entrada. Construye la aplicación con `StartUp`, ejecuta la inicialización de roles/datos y luego inicia el servidor.
- **`StartUp.cs`**: registra servicios de base de datos, Identity, sesión y MVC; configura cookies y la tubería HTTP (HTTPS, routing, sesión, autenticación, autorización y ruta MVC predeterminada).
- **`appsettings.json`**: configuración general y cadena de conexión de desarrollo. No se deben incluir contraseñas ni datos sensibles al compartir este informe.
- **`appsettings.Development.json`**: ajustes específicos del entorno de desarrollo.
- **`Properties/launchSettings.json`**: perfiles de ejecución local de Visual Studio/dotnet, con URLs y entorno Development.

### Capas de código

- **`Controllers/`**: recibe solicitudes, aplica controles de acceso, coordina reglas y operaciones de datos y elige una vista o redirección. Controladores principales:
  - `AuthController`: inicio/cierre de sesión, registro y páginas relacionadas.
  - `PersonasController`: gestión de personas, clientes y empleados; permite registrar como empleado a un cliente y actualizar el rol y la asociación de su cuenta vinculada.
  - `MascotasController`: consulta y gestión de mascotas.
  - `TurnosController`: agenda, validaciones de servicio/horario y administración de turnos.
  - `ProductosController`: catálogo y administración de productos.
  - `CarritosController`: agrega, elimina y consulta artículos del carrito.
  - `VentasController`: compras, checkout, historial de cliente y administración de ventas.
  - `HomeController`: portada, privacidad y error general.
- **`Models/`**: entidades, enumeraciones y validaciones. Ejemplos: `Persona`, `Cliente`, `Empleado`, `Mascota`, `Turno`, `Producto`, `Venta`, `ItemCarrito` y `ApplicationUser`. Las anotaciones de datos (`Required`, `Range`, `Display`, etc.) describen reglas de validación que pueden usar MVC y Razor.
- **`ViewModels/`**: modelos específicos de formularios y vistas; por ejemplo, `PromoverEmpleadoViewModel` valida los datos laborales requeridos para registrar a un empleado.
- **`Data/PeluqueriaContext.cs`**: contexto EF Core; hereda de `IdentityDbContext<ApplicationUser>`, expone los `DbSet` del negocio y configura relaciones y reglas de borrado.
- **`Services/SeedData.cs`**: crea roles requeridos y configura un usuario inicial de administración si corresponde.
- **`Helpers/SessionExtensions.cs`**: serializa y deserializa objetos JSON en la sesión HTTP; se utiliza para guardar el carrito.
- **`Migrations/`**: migraciones EF Core y snapshot que representan cambios de esquema. Incluye la migración consolidada `EstadoActual`, el cambio de `Puesto` a enumeración y una migración de activación de cuentas de empleados.

### Vistas y recursos web

- **`Views/`**: vistas Razor organizadas por controlador (`Auth`, `Home`, `Mascotas`, `Personas`, `Productos`, `Turnos`, `Ventas`, etc.). Los nombres de carpetas y vistas se corresponden normalmente con controlador y acción; por ejemplo, `Turnos/Edit.cshtml` es la vista de edición de turnos.
- **`Views/Shared/_Layout.cshtml`**: estructura común: `<head>`, navegación, contenido de página, pie y carga de CSS/JavaScript compartidos.
- **`Views/_ViewImports.cshtml`**: imports Razor y activación de Tag Helpers MVC.
- **`Views/_ViewStart.cshtml`**: selecciona el layout compartido para las vistas.
- **`Views/Shared/_ValidationScriptsPartial.cshtml`**: scripts compartidos de validación en el cliente.
- **`wwwroot/css/site.css`**: estilos globales propios.
- **`Views/Shared/_Layout.cshtml.css`**: estilos scoped asociados al layout.
- **`wwwroot/js/site.js`**: JavaScript global propio.
- **`wwwroot/lib/`**: librerías estáticas locales (Bootstrap, jQuery y validación).
- **`wwwroot/favicon.ico`**: icono del sitio.

`bin/` y `obj/` son directorios generados durante compilación/restauración; no son código fuente que se edite manualmente.

## 4. Modelo de datos y relaciones principales

`PeluqueriaContext` unifica el acceso a entidades del negocio y las tablas de Identity:

- **Persona → Cliente / Empleado**: `Cliente` y `Empleado` heredan de `Persona`; comparten datos personales y agregan campos propios (por ejemplo, número de cliente o legajo/puesto).
- **Cliente → Mascota**: cada mascota tiene `ClienteId`; un cliente agrupa sus mascotas.
- **Turno → Cliente, Mascota y Empleado**: un turno guarda las claves de cliente, mascota y empleado asignado, junto con fecha/hora, estado y tipo de servicio.
- **Venta → Cliente**: una venta registra cliente, fecha, total y método de pago.
- **Venta → ItemCarrito → Producto**: las líneas de compra guardan producto y cantidad. `Subtotal` se calcula con el precio del producto multiplicado por la cantidad.
- **ApplicationUser → Persona**: `PersonaId` vincula la cuenta de Identity con los datos del cliente o empleado. Identity administra los roles y credenciales; `TipoUsuario` identifica el tipo en el modelo.
- **HistoriaClinica**: existe modelo y `DbSet` para asociar información clínica a mascotas/veterinarios; en la lista de controladores revisada no aparece un controlador dedicado a su gestión.

Los tipos de negocio se representan también con enumeraciones, como `EstadoTurno`, `TipoServicio`, `TipoPuesto`, `TipoMascota`, `CategoriasProductos` y `MetodoDePago`.

## 5. Recorrido de las operaciones

### Arranque

1. `Program.Main` llama a `StartUp.InicializarApp`.
2. `StartUp` configura servicios y middleware, registra SQL Server/EF Core, Identity, sesión y MVC.
3. `SeedData.InitializeAsync` crea roles y prepara la cuenta inicial si no existe.
4. ASP.NET Core comienza a escuchar en la dirección del perfil seleccionado.

### Una solicitud MVC

1. El usuario navega a una ruta como `/Productos` o `/Turnos/Edit/5`.
2. El routing selecciona el controlador y la acción.
3. Identity/autorización comprueban autenticación y roles cuando la acción lo requiere.
4. El controlador consulta o modifica entidades usando `PeluqueriaContext`.
5. MVC renderiza la vista Razor correspondiente; `_Layout.cshtml` envuelve el contenido.
6. El navegador recibe HTML y carga Bootstrap, CSS y JavaScript local.

### Registro e inicio de sesión

- Las vistas de `Auth` envían datos a `AuthController`.
- Identity valida credenciales y administra el cookie de autenticación.
- El registro público actual crea cuentas de cliente; los roles son la base de autorización de operaciones de cliente/empleado.
- La persona asociada a la cuenta se conecta mediante `ApplicationUser.PersonaId`.

### Turnos

- La vista `Turnos/Create` permite elegir fecha/hora, mascota, tipo de servicio y empleado.
- El servidor vuelve a validar fecha, rango horario, disponibilidad y compatibilidad entre puesto y servicio; la lista de empleados también puede actualizarse mediante `GetEmpleadosPorServicio`.
- El cliente autenticado queda asociado a sus propios turnos; las acciones de turnos permiten empleados y clientes, con consultas y cambios limitados por propiedad para clientes.

### Catálogo, carrito y compra

1. `Productos/Index` presenta artículos disponibles y acciones del rol correspondiente.
2. `CarritosController` guarda los artículos en la sesión del navegador mediante `SessionExtensions`; el total se calcula desde los subtotales.
3. `Ventas/Checkout` presenta el carrito y las opciones de método de pago.
4. `Ventas/ConfirmarCompra` comprueba stock, registra la venta y sus líneas, descuenta inventario y limpia la sesión.
5. `Ventas/CompraRealizada` informa el resultado y vuelve a `MisCompras` después de unos segundos.
6. El cliente consulta su historial en `Ventas/MisCompras`; empleados pueden acceder a la lista administrativa y editar datos de ventas según las reglas implementadas.

**Alcance del pago:** las opciones de pago se guardan como `MetodoDePago`; en el código revisado no se encontró integración con una pasarela bancaria o proveedor externo. La confirmación registra la compra en la aplicación, no constituye por sí misma una autorización/cobro real del medio de pago.

## 6. Autenticación y permisos en el estado actual

- `PersonasController` requiere el rol `Empleado`. Desde Personas se puede crear un registro laboral para un cliente; se conserva el registro original y sus relaciones. Si tiene una cuenta vinculada, se cambia al rol `Empleado` y se asocia al nuevo registro, por lo que deberá iniciar sesión nuevamente. Si no tiene cuenta, se crea solo el registro laboral.
- `ProductosController` restringe las operaciones administrativas de alta/edición/eliminación al rol `Empleado`; catálogo y detalle son consultables según las acciones disponibles.
- `TurnosController` requiere roles `Cliente` o `Empleado`; clientes quedan limitados a sus propios turnos y empleados gestionan el conjunto.
- `VentasController` requiere `Empleado` para lista administrativa, creación manual, edición y eliminación; clientes pueden consultar sus propias compras y utilizar checkout.
- `MascotasController` requiere autenticación. Su listado separa clientes de empleados; para un análisis de permisos completo conviene revisar específicamente la comprobación de propiedad en cada acción individual.

La autorización debe estar en el servidor. Ocultar un botón en Razor mejora la interfaz, pero no protege una URL o petición enviada directamente.

## 7. Configuración y ejecución para una demostración

1. Abrir `PeluqueriaCaninaApp.slnx` en Visual Studio o usar el proyecto `PeluqueriaCanina/PeluqueriaCanina.csproj`.
2. Seleccionar el perfil `https` o `http` definido en `Properties/launchSettings.json`.
3. Comprobar que SQL Server LocalDB esté disponible y que la base de datos tenga las migraciones requeridas.
4. Ejecutar el proyecto y probar el flujo con cuentas de cliente y empleado separadas.
5. Para una compilación desde la raíz:

```powershell
dotnet build .\PeluqueriaCanina\PeluqueriaCanina.csproj
```

Los perfiles locales usan puertos de desarrollo; pueden variar entre equipos. No se deben presentar como URLs públicas de producción.

## 8. Consideraciones y límites conocidos para explicar con precisión

- El proyecto apunta a .NET 10; se necesita un SDK compatible para compilar.
- La cadena de conexión del archivo de configuración apunta a SQL Server LocalDB de desarrollo. Un despliegue necesitaría configurar su propio servidor/secretos.
- El carrito se almacena en sesión en memoria; no es una base de datos de carrito ni una pasarela de pago.
- `SeedData.cs` contiene lógica de inicialización de cuenta administrativa. Antes de publicar el sistema hay que retirar credenciales predeterminadas del código y usar configuración segura/rotación de secretos.
- Existe una dependencia EF Core InMemory declarada, pero la configuración normal observada selecciona SQL Server.
- En el inventario revisado no se encontró un proyecto de pruebas automatizadas separado. La compilación correcta confirma que el código compila, pero no demuestra por sí sola el comportamiento de cada flujo.
- El informe describe estructura y código inspeccionados; no afirma que se hayan probado en producción ni que haya una pasarela de pago integrada.

## 9. Guion sugerido para exponerlo

1. **Problema que resuelve:** centraliza clientes, mascotas, agenda de turnos y venta de productos.
2. **Tecnología:** ASP.NET Core MVC en .NET 10, C#, Razor, EF Core y SQL Server; Bootstrap para la interfaz.
3. **Arquitectura:** explicar la ruta navegador → controller → context/base de datos → view Razor.
4. **Datos:** mostrar la relación cliente-mascota-turno y venta-productos.
5. **Perfiles:** diferenciar operaciones de cliente y empleado usando Identity/roles.
6. **Demostración funcional:** entrar como cliente, ver productos, agregar al carrito y confirmar; luego mostrar Mis Compras. Como empleado, mostrar la gestión de turnos/productos/ventas.
7. **Cierre y mejoras:** aclarar que el pago es registro interno, la base local es de desarrollo y quedan aspectos de pruebas/despliegue por preparar.

## Validación de este informe

Se revisaron el proyecto, configuración, contexto, modelos, controladores, vistas, migraciones y recursos locales. La compilación de `PeluqueriaCanina.csproj` finalizó correctamente al elaborar este documento. No se ejecutó una prueba integral de navegación con usuarios ni un despliegue.
