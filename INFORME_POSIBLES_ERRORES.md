# Informe de posibles errores — PeluqueriaMVC

## Alcance y método

Revisión estática de los controladores, modelos, configuración y vistas principales del proyecto `PeluqueriaCanina`. Los puntos siguientes son hallazgos observables en el código o riesgos concretos que conviene validar; no se modificó código ni se ejecutaron pruebas como parte de esta revisión. Las prioridades indican el orden sugerido de atención, no una evaluación formal de impacto en producción.

## Hallazgos

### 1. Endpoints de productos y ventas no restringen el acceso

**Prioridad: Alta**  
**Archivos:** `PeluqueriaCanina/Controllers/ProductosController.cs` (líneas 7–161), `PeluqueriaCanina/Controllers/VentasController.cs` (líneas 10–160).  

Ninguno de esos controladores declara `[Authorize]` ni se observa una política global de autorización en `StartUp.cs`. Por lo tanto, acciones de lectura y escritura como crear, editar o eliminar productos y ventas pueden quedar disponibles sin iniciar sesión. Las vistas que ocultan botones por rol no protegen las acciones del servidor.

**Impacto posible:** cambios no autorizados al catálogo/inventario y acceso a ventas de otros clientes.  
**Estado de productos:** se añadieron restricciones `[Authorize(Roles = "Empleado")]` a las acciones de alta, edición y eliminación, tanto GET como POST, y el detalle ya no muestra el enlace de edición a clientes. El catálogo y la consulta de detalles permanecen disponibles.

**Estado de ventas:** `Index`, `Create`, `Edit` y `Delete` requieren el rol `Empleado` en servidor. `Details` permite clientes y empleados, pero a cada cliente solo le muestra su propia compra. El menú de empleados incluye acceso a `Ventas`; la edición permite actualizar fecha, total y método de pago, preservando cliente y productos comprados. `MisCompras` y checkout se mantienen para clientes; luego de confirmar, la aplicación muestra la compra realizada y vuelve a `MisCompras`.

### 2. Turnos accesibles sin autorización y edición sin comprobar propietario

**Prioridad: Alta**  
**Archivo:** `PeluqueriaCanina/Controllers/TurnosController.cs` (líneas 7–316; especialmente 17, 29, 177–275 y 283–316).

El controlador no tiene `[Authorize]`. Además de dejar listados, detalles y operaciones de turnos expuestos, el POST de edición recibe `ClienteId`, `MascotaId` y `Estado` desde el modelo. Para usuarios que no son empleados se quita la validación de `Estado`, pero no se fuerza el estado guardado ni se verifica que el turno y la mascota pertenezcan al cliente autenticado. Quitar errores de `ModelState` no elimina los valores ya enlazados.

**Impacto posible:** consulta, creación, modificación o eliminación de turnos de terceros, y cambios de estado enviados directamente al servidor.  
**Siguiente paso:** exigir autenticación; separar permisos de empleado/cliente; para cliente, cargar el turno existente y validar el vínculo con su cliente y mascota; permitir cambiar solo los campos autorizados.

### 3. Acceso a mascotas no está limitado al cliente propietario

**Prioridad: Alta**  
**Archivo:** `PeluqueriaCanina/Controllers/MascotasController.cs` (líneas 8–9, 45–60, 147–220 y 226–266).

El controlador requiere inicio de sesión, y el listado filtra las mascotas del cliente, pero `Details`, `Edit` y `Delete` buscan por ID sin comprobar que el animal pertenezca al usuario. En la edición, se carga y actualiza la entidad por ID; en la eliminación, se elimina por ID. La autorización general no reemplaza la comprobación de propiedad.

**Impacto posible:** cualquier usuario autenticado podría consultar, editar o eliminar mascotas ajenas si conoce o adivina su identificador.  
**Siguiente paso:** en cada acción, comprobar que el propietario coincide con el cliente autenticado; conservar una vía específica para empleados y probar ambos roles.

### 4. La compra se confirma con validación antifalsificación y consistencia incompletas

**Prioridad: Media-Alta**  
**Archivo:** `PeluqueriaCanina/Controllers/VentasController.cs` (líneas 192–275); formulario en `PeluqueriaCanina/Views/Ventas/Checkout.cshtml` (línea 33).

`ConfirmarCompra` es POST, pero no declara `[ValidateAntiForgeryToken]`. La aplicación muestra un formulario Razor, pero la generación de un token en el formulario no basta si el servidor no valida el token y no hay un filtro global que lo haga. Además, se persiste la venta en la línea 253 y luego se descuenta stock y persisten los ítems en otra operación (línea 271). Si la segunda operación falla, puede quedar una venta incompleta. La comprobación de stock también ocurre antes de esos guardados, fuera de una operación atómica, por lo que dos compras concurrentes pueden competir por las últimas unidades.

**Impacto posible:** confirmaciones cruzadas desde otro sitio y ventas/inventario desincronizados ante fallos o concurrencia.  
**Siguiente paso:** validar antifalsificación y realizar comprobación, venta, detalles y descuento dentro de una única transacción; revisar el stock dentro de esa misma operación.

### 5. Las operaciones del carrito cambian estado mediante GET y permiten agregar productos sin stock

**Prioridad: Media**  
**Archivo:** `PeluqueriaCanina/Controllers/CarritosController.cs` (líneas 24–95); enlaces en `PeluqueriaCanina/Views/Productos/Index.cshtml` y `PeluqueriaCanina/Views/Carritos/Index.cshtml`.

`Agregar`, `Eliminar` y `Vaciar` son acciones que modifican el carrito y se invocan por enlaces GET. GET no es apropiado para cambios de estado y hace más fácil que enlaces precargados o solicitudes cruzadas ejecuten esas operaciones. También, cuando el producto aún no está en el carrito, `Agregar` lo incorpora con cantidad uno sin comprobar que `Stock > 0`; la comprobación de stock solo está en la rama del ítem ya existente.

**Impacto posible:** cambios no intencionales del carrito y productos agotados disponibles para checkout (aunque la confirmación vuelve a comprobar stock).  
**Siguiente paso:** mover mutaciones a POST con antifalsificación, y verificar stock antes de insertar un ítem nuevo y al incrementar una cantidad.

### 6. Una ruta de agregado al carrito redirige a un controlador inexistente

**Prioridad: Media**  
**Archivo:** `PeluqueriaCanina/Controllers/ProductosController.cs` (líneas 88–94).

`AgregarAlCarrito` redirige al controlador `Carrito` (singular), pero el controlador del proyecto se llama `CarritosController` (plural). Si se usa la acción `Productos/AgregarAlCarrito`, el destino no coincide con la ruta implementada. La vista actual de productos enlaza directamente a `Carritos/Agregar`, de modo que el defecto puede quedar oculto en el flujo actual.

**Siguiente paso:** alinear el nombre de controlador con la ruta real y verificar la acción desde una solicitud directa y desde la interfaz.

### 7. El registro puede dejar personas sin usuario de Identity

**Prioridad: Media**  
**Archivo:** `PeluqueriaCanina/Controllers/AuthController.cs` (líneas 197–214).

Primero se guarda la entidad `Persona` y después se crea el usuario de Identity. Si `CreateAsync` falla (por ejemplo, por una política de contraseña o un correo no aceptado), el método vuelve a la vista, pero no elimina ni revierte la persona que ya persistió. También se ignora el resultado de `AddToRoleAsync` (línea 214), por lo que un fallo al asignar rol podría dejar una cuenta creada en un estado distinto al esperado.

**Impacto posible:** registros huérfanos o cuentas sin el rol necesario.  
**Siguiente paso:** hacer atómicas/compensables las operaciones de creación y tratar explícitamente los errores de asignación de rol; añadir una prueba para cada fallo intermedio.

### 8. La portada y algunos textos siguen siendo contenido de plantilla

**Prioridad: Baja (experiencia de usuario)**  
**Archivos:** `PeluqueriaCanina/Views/Home/Index.cshtml`, `PeluqueriaCanina/Views/Shared/_Layout.cshtml` y varias vistas de catálogo.

La portada muestra “Welcome” y texto genérico de ASP.NET; el menú y algunas acciones mezclan inglés y español. No es un fallo del servidor, pero hace que el sitio parezca incompleto y afecta la coherencia de la experiencia.

**Siguiente paso:** incluir la portada y la navegación en la primera etapa de diseño visual; mantener las rutas y condiciones de rol existentes.

## Actualización — protección de turnos

Se modificó `TurnosController` para requerir los roles `Cliente` o `Empleado`, filtrar listados y operaciones de consulta/edición/eliminación por el cliente autenticado y actualizar entidades cargadas desde la base, preservando `ClienteId` y `Estado` para clientes. También se valida que la mascota pertenezca al cliente asignado al turno. El registro público ahora solo crea clientes, y se retiró el enlace para auto-registrarse como empleado, ya que permitir ese rol habría eludido la separación de permisos.

La compilación del proyecto pasó. No se ejecutaron pruebas HTTP con cuentas de distintos roles. Las cuentas con rol `Empleado` creadas antes de este cambio requieren revisión administrativa; no se desactivaron automáticamente para no bloquear empleados legítimos.

## Validación pendiente

- Ejecutar pruebas de autorización para usuario anónimo, cliente propietario, cliente no propietario y empleado; incluir intentos de alterar `ClienteId`, `Estado` y seleccionar mascotas de otro cliente.
- Probar fallos entre creación de persona/usuario y entre guardado de venta/descuento de stock.
- Probar carrito con stock cero, con stock agotado después de agregar y con compras concurrentes.
- La revisión original fue estática; la corrección de turnos se compiló, pero esos escenarios no se afirman como probados.
