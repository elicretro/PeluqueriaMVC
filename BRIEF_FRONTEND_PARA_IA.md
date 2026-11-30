# Brief de inicio — etapa de frontend y estilo

## Encargo para la IA que continúe el trabajo

Actúa como desarrollador/a frontend con experiencia en ASP.NET Core MVC y Razor. Tu objetivo es iniciar una renovación visual coherente, responsive y accesible para **Peluquería Canina**, sin alterar reglas de negocio, rutas, modelos ni permisos del servidor.

Antes de editar, lee este brief y `INFORME_POSIBLES_ERRORES.md`. Ese informe enumera riesgos que deben tenerse presentes, pero esta etapa es visual: no aproveches el trabajo de estilos para hacer cambios de backend. Si un defecto visual depende de corregir seguridad, autorización o persistencia, documéntalo y sepáralo del cambio de frontend.

## Contexto técnico confirmado

- Aplicación ASP.NET Core MVC con vistas Razor; proyecto `PeluqueriaCanina/PeluqueriaCanina.csproj`, objetivo `net10.0`.
- Bootstrap y jQuery están instalados localmente bajo `PeluqueriaCanina/wwwroot/lib/`; no se identifica una cadena de compilación npm/Vite ni un frontend SPA.
- Layout compartido: `PeluqueriaCanina/Views/Shared/_Layout.cshtml`.
- Estilos globales: `PeluqueriaCanina/wwwroot/css/site.css`; estilos scoped del layout: `PeluqueriaCanina/Views/Shared/_Layout.cshtml.css`.
- JavaScript existente: `PeluqueriaCanina/wwwroot/js/site.js`. Los scripts específicos de vista se agregan mediante `@section Scripts`.
- Las vistas usan Tag Helpers de MVC (`asp-controller`, `asp-action`, `asp-route-*`) y modelos de servidor. Mantén ese patrón y conserva los nombres de campos que enlazan con los controladores.
- El layout ya incluye Bootstrap local, `site.css`, `PeluqueriaCanina.styles.css`, jQuery y Bootstrap JS. No dupliques esas dependencias.
- El sitio tiene áreas de inicio, autenticación, mascotas, personas/empleados, productos, carrito, ventas/compras y turnos. La navegación varía según roles `Cliente` y `Empleado`.
- La configuración de desarrollo usa SQL Server LocalDB según `appsettings.json`; para previsualizar, asegúrate de que el proyecto pueda iniciar y no publiques valores de configuración sensibles.

## Resultado esperado para esta etapa

Construir primero una base visual reutilizable y una página inicial presentable. Propuesta de dirección visual (sujeta a ajustar al branding que exista en el repositorio): cálida, limpia y confiable, con referencias sutiles al cuidado animal; buena legibilidad, jerarquía clara y sin saturar de adornos.

1. Revisa las vistas y CSS antes de proponer o duplicar componentes.
2. Define tokens CSS reutilizables para color, tipografía del sistema, espaciado, radios, sombras y ancho de contenido. Mantén el alcance en CSS local; no agregues paquetes ni dependencias externas.
3. Renueva `Views/Shared/_Layout.cshtml`: navegación, marca textual, estados activo/hover/focus, adaptación móvil y pie. Conserva los enlaces y los bloques condicionales de roles existentes. No presentes enlaces de acciones protegidas como sustituto de controles del servidor.
4. Renueva `Views/Home/Index.cshtml` como portada en español: encabezado/hero, propuesta del servicio y accesos visuales a catálogo y turnos. No inventes teléfonos, direcciones, precios, horarios o testimonios; usa solo información del proyecto o contenido claramente reemplazable.
5. Como siguiente slice, mejora catálogo y carrito/checkout; después aborda turnos, mascotas y formularios CRUD. Reutiliza patrones visuales (encabezados, tarjetas, tablas, formularios, alertas, botones y estados vacíos) sin cambiar cómo se envían los datos.
6. Si una vista requiere CSS o JS específico, manténlo local y pequeño. Evita estilos inline salvo una necesidad demostrable.

## Reglas que no se deben romper

- No cambiar acciones MVC, rutas, nombres de parámetros, modelos, validaciones, roles ni flujos de autenticación/compra.
- No quitar `asp-*`, antifalsificación de formularios POST, resúmenes de validación, mensajes `TempData` ni condiciones de rol.
- No convertir formularios POST en enlaces GET ni ocultar errores para que la interfaz “se vea bien”.
- No reemplazar Razor/Bootstrap por React, otro framework SPA, CDN, fuentes externas o paquetes nuevos.
- No incluir datos personales o de ejemplo que parezcan reales. No agregar imágenes remotas rotas; si no hay recursos de marca en el proyecto, preferir una solución visual sin imagen hasta que se aporten activos.
- Mantener la interfaz en español, incluyendo títulos, botones, etiquetas y estados vacíos, salvo nombres técnicos o marcas.
- No editar `bin/`, `obj/`, `.vs/` ni dependencias vendorizadas en `wwwroot/lib/`.

## Accesibilidad y responsive

- Usar HTML semántico y mantener etiquetas asociadas a sus campos; no depender solo del placeholder.
- Contraste suficiente, foco de teclado claramente visible, navegación usable sin ratón y botones/enlaces con propósito comprensible.
- Comprobar anchos móvil, tablet y escritorio; tablas deben tener una presentación usable en pantallas estrechas.
- Diseñar estados vacío, error y validación cuando la vista ya tenga esos datos disponibles. No inventar estados de carga ni éxito que el servidor no produce.
- Respetar `prefers-reduced-motion` si se añaden transiciones; no usar animación decorativa como requisito para entender la interfaz.

## Cómo iniciar y verificar

1. En Visual Studio, establecer `PeluqueriaCanina` como proyecto de inicio y usar un perfil disponible en `PeluqueriaCanina/Properties/launchSettings.json`; también puede iniciarse con `dotnet run --project PeluqueriaCanina/PeluqueriaCanina.csproj` desde la raíz.
2. Si el arranque falla por base de datos o datos iniciales, informar el error como prerrequisito de ejecución; no cambiar conexiones ni migraciones como parte de la tarea visual.
3. Compilar el proyecto y revisar las páginas principales en escritorio y móvil. Verificar inicio anónimo, navegación como cliente y navegación como empleado sin crear permisos nuevos.
4. Informar los archivos tocados, páginas verificadas, resultado de compilación y limitaciones encontradas. No afirmar que una página fue probada si no se abrió realmente.

## Entrega incremental recomendada

Comenzar solo por tokens globales, layout y portada. Mostrar el resultado antes de extender el sistema visual al catálogo, carrito y resto de vistas. Mantener el diff acotado y evitar reformatear o reescribir vistas completas sin necesidad. El objetivo inicial es una base visual consistente que pueda evolucionar sin modificar el backend.
