
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeluqueriaCanina.Models;
using PeluqueriaCanina.Data;
using PeluqueriaCanina.ViewModels;

[Authorize]
[Authorize(Roles = "Empleado")]
public class PersonasController : Controller
{
    private readonly PeluqueriaContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PersonasController(PeluqueriaContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: PERSONAS
    public async Task<IActionResult> Index()
    {
        return View(await _context.Personas.ToListAsync());
    }

    // GET: PERSONAS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        // Cargamos la persona e incluimos sus mascotas de forma explícita si es Cliente
        var persona = await _context.Personas
            .Include(p => (p as Cliente).Mascotas)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (persona == null) return NotFound();

        return View(persona);
    }

    // GET: Personas/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: PERSONAS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Nombre,Apellido,Dni,Telefono,Email")] Persona persona, string TipoPersona, string puestoInput, string especialidadInput)
    {
        // Forzamos la remoción de validaciones extras que puedan estar molestando en el ModelState
        ModelState.Remove("puestoInput");
        ModelState.Remove("especialidadInput");

        if (ModelState.IsValid)
        {
            if (TipoPersona == "Empleado")
            {
                // Mapeo manual a tu clase Empleado
                TipoServicio especialidadEnum;
                Enum.TryParse(especialidadInput, out especialidadEnum);

                var nuevoEmpleado = new Empleado
                {
                    Nombre = persona.Nombre,
                    Apellido = persona.Apellido,
                    Dni = persona.Dni,
                    Telefono = persona.Telefono,
                    Email = persona.Email,
                    Puesto = TipoPuesto.Peluquero,
                    Especialidad = especialidadEnum
                };
                _context.Add(nuevoEmpleado);
            }
            else
            {
                // Mapeo manual a tu clase Cliente (con su lista de mascotas vacía al inicio)
                var nuevoCliente = new Cliente
                {
                    Nombre = persona.Nombre,
                    Apellido = persona.Apellido,
                    Dni = persona.Dni,
                    Telefono = persona.Telefono,
                    Email = persona.Email,
                    Mascotas = new List<Mascota>()
                };
                _context.Add(nuevoCliente);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // Si llegó acá, es porque falló. 
        // TIP: Poné un punto de interrupción (breakpoint) acá para revisar qué propiedad tiene el error en ModelState
        return View(persona);
    }

    // GET: PERSONAS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var persona = await _context.Personas.FindAsync(id);
        if (persona == null)
        {
            return NotFound();
        }
        return View(persona);
    }

    // POST: PERSONAS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Nombre,Apellido,Dni,Telefono,Email")] Persona persona,
        string? puestoInput,
        string? especialidadInput)
    {
        if (id != persona.Id)
        {
            return NotFound();
        }

        var personaEnDb = await _context.Personas.FindAsync(id);
        if (personaEnDb == null)
        {
            return NotFound();
        }

        TipoPuesto puesto = default;
        TipoServicio especialidad = default;
        if (personaEnDb is Empleado)
        {
            if (!Enum.TryParse(puestoInput, true, out puesto) || !Enum.IsDefined(puesto))
            {
                ModelState.AddModelError(nameof(Empleado.Puesto), "Seleccioná un puesto válido.");
            }
            if (!Enum.TryParse(especialidadInput, true, out especialidad) || !Enum.IsDefined(especialidad))
            {
                ModelState.AddModelError(nameof(Empleado.Especialidad), "Seleccioná una especialidad válida.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(personaEnDb);
        }

        personaEnDb.Nombre = persona.Nombre;
        personaEnDb.Apellido = persona.Apellido;
        personaEnDb.Dni = persona.Dni;
        personaEnDb.Telefono = persona.Telefono;
        personaEnDb.Email = persona.Email;

        if (personaEnDb is Empleado empleado)
        {
            empleado.Puesto = puesto;
            empleado.Especialidad = especialidad;
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: Personas/PromoverEmpleado/5
    public async Task<IActionResult> PromoverEmpleado(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
        {
            return NotFound();
        }

        var existeEmpleadoConMismoDni = await _context.Empleados
            .AnyAsync(empleado => empleado.Dni == cliente.Dni);
        var tieneCuenta = await _context.Users.AnyAsync(user => user.PersonaId == cliente.Id);
        return View(CrearModeloPromocion(cliente, tieneCuenta, existeEmpleadoConMismoDni: existeEmpleadoConMismoDni));
    }

    // POST: Personas/PromoverEmpleado/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PromoverEmpleado(int id, PromoverEmpleadoViewModel model)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente == null)
        {
            return NotFound();
        }

        var existeEmpleadoConMismoDni = await _context.Empleados
            .AnyAsync(empleado => empleado.Dni == cliente.Dni);
        var usuarios = await _context.Users.Where(user => user.PersonaId == cliente.Id).ToListAsync();
        if (!Enum.IsDefined(model.Puesto))
        {
            ModelState.AddModelError(nameof(model.Puesto), "Seleccioná un puesto válido.");
        }
        if (!Enum.IsDefined(model.Especialidad))
        {
            ModelState.AddModelError(nameof(model.Especialidad), "Seleccioná una especialidad válida.");
        }
        if (!model.ConfirmarEliminacionDatosCliente)
        {
            ModelState.AddModelError(nameof(model.ConfirmarEliminacionDatosCliente), "Debés confirmar que se eliminarán las mascotas, turnos e historial de compras del cliente.");
        }
        if (usuarios.Count > 1)
        {
            ModelState.AddModelError(string.Empty, "No se puede cambiar el acceso porque hay varias cuentas vinculadas a este cliente.");
        }

        if (!ModelState.IsValid)
        {
            return View(CrearModeloPromocion(cliente, usuarios.Count == 1, model, existeEmpleadoConMismoDni));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var mascotasCliente = _context.Mascotas.Where(mascota => mascota.ClienteId == cliente.Id);
        var idsMascotasCliente = mascotasCliente.Select(mascota => mascota.Id);
        await _context.HistoriasClinicas
            .Where(historia => EF.Property<int>(historia, "VeterionarioId") == cliente.Id || idsMascotasCliente.Contains(EF.Property<int>(historia, "MascotaId")))
            .ExecuteDeleteAsync();
        await _context.Turnos
            .Where(turno => turno.ClienteId == cliente.Id || mascotasCliente.Any(mascota => mascota.Id == turno.MascotaId))
            .ExecuteDeleteAsync();
        await _context.Mascotas
            .Where(mascota => mascota.ClienteId == cliente.Id)
            .ExecuteDeleteAsync();

        var ventasCliente = _context.Ventas.Where(venta => venta.Cliente.Id == cliente.Id);
        await _context.ItemsCarrito
            .Where(item => ventasCliente.Any(venta => venta.Id == item.VentaId))
            .ExecuteDeleteAsync();
        await _context.Ventas
            .Where(venta => venta.Cliente.Id == cliente.Id)
            .ExecuteDeleteAsync();

        var legajo = (await _context.Empleados.MaxAsync(persona => (int?)persona.Legajo) ?? 0) + 1;
        var filasActualizadas = await _context.Database.ExecuteSqlRawAsync(
            "UPDATE [Personas] SET [Discriminator] = {0}, [NroCliente] = NULL, [Legajo] = {1}, [Puesto] = {2}, [Especialidad] = {3}, [Sueldo] = {4} WHERE [Id] = {5} AND [Discriminator] = {6};",
            "Empleado",
            legajo,
            (int)model.Puesto,
            (int)model.Especialidad,
            model.Sueldo,
            cliente.Id,
            "Cliente");

        if (filasActualizadas != 1)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "No se pudo convertir el registro de cliente. Actualizá la página e intentá nuevamente.");
            return View(CrearModeloPromocion(cliente, usuarios.Count == 1, model, existeEmpleadoConMismoDni));
        }

        if (usuarios.Count == 1)
        {
            var usuario = usuarios[0];
            var roles = await _userManager.GetRolesAsync(usuario);

            usuario.TipoUsuario = "Empleado";
            var actualizarUsuario = await _userManager.UpdateAsync(usuario);
            if (!actualizarUsuario.Succeeded)
            {
                ModelState.AddModelError(string.Empty, string.Join(" ", actualizarUsuario.Errors.Select(error => error.Description)));
                await transaction.RollbackAsync();
                return View(CrearModeloPromocion(cliente, true, model, existeEmpleadoConMismoDni));
            }

            if (roles.Contains("Cliente"))
            {
                var quitarRolCliente = await _userManager.RemoveFromRoleAsync(usuario, "Cliente");
                if (!quitarRolCliente.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, string.Join(" ", quitarRolCliente.Errors.Select(error => error.Description)));
                    await transaction.RollbackAsync();
                    return View(CrearModeloPromocion(cliente, true, model, existeEmpleadoConMismoDni));
                }
            }

            if (!roles.Contains("Empleado"))
            {
                var agregarRolEmpleado = await _userManager.AddToRoleAsync(usuario, "Empleado");
                if (!agregarRolEmpleado.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, string.Join(" ", agregarRolEmpleado.Errors.Select(error => error.Description)));
                    await transaction.RollbackAsync();
                    return View(CrearModeloPromocion(cliente, true, model, existeEmpleadoConMismoDni));
                }
            }

            var actualizarSelloSeguridad = await _userManager.UpdateSecurityStampAsync(usuario);
            if (!actualizarSelloSeguridad.Succeeded)
            {
                ModelState.AddModelError(string.Empty, string.Join(" ", actualizarSelloSeguridad.Errors.Select(error => error.Description)));
                await transaction.RollbackAsync();
                return View(CrearModeloPromocion(cliente, true, model, existeEmpleadoConMismoDni));
            }
        }

        await transaction.CommitAsync();
        TempData["Mensaje"] = usuarios.Count == 1
            ? "El registro se convirtió en empleado, se eliminaron los datos asociados al cliente y su cuenta de acceso fue actualizada. Deberá iniciar sesión nuevamente."
            : "El registro se convirtió en empleado y se eliminaron los datos asociados al cliente. No había una cuenta de acceso vinculada.";
        if (existeEmpleadoConMismoDni)
        {
            TempData["Advertencia"] = "La conversión se completó, pero ya existía otro registro de empleado con el mismo DNI. Revisá Personas para detectar y resolver ese duplicado.";
        }
        return RedirectToAction(nameof(Index));
    }

    private PromoverEmpleadoViewModel CrearModeloPromocion(
        Cliente cliente,
        bool tieneCuenta,
        PromoverEmpleadoViewModel? model = null,
        bool existeEmpleadoConMismoDni = false)
    {
        ViewBag.PersonaId = cliente.Id;
        model ??= new PromoverEmpleadoViewModel();
        model.NombreCompleto = cliente.NombreCompleto;
        model.Email = cliente.Email;
        model.TieneCuenta = tieneCuenta;
        model.ExisteEmpleadoConMismoDni = existeEmpleadoConMismoDni;
        return model;
    }

    // GET: Personas/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        // Buscamos a la persona en la base de datos
        var persona = await _context.Personas
            .FirstOrDefaultAsync(m => m.Id == id);

        if (persona == null)
        {
            return NotFound();
        }

        // Si la encuentra, le manda los datos a la vista Delete.cshtml
        return View(persona);
    }

    // POST: PERSONAS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var persona = await _context.Personas.FindAsync(id);

        if (persona != null)
        {
            // 1. Validamos si la persona que estamos intentando borrar es un Cliente
            if (persona is Cliente cliente)
            {
                // Cargamos las mascotas de la base de datos de forma explícita
                await _context.Entry(cliente).Collection(c => c.Mascotas).LoadAsync();

                // Si el cliente tiene aunque sea una mascota, tiramos el freno de mano
                if (cliente.Mascotas != null && cliente.Mascotas.Any())
                {
                    ModelState.AddModelError(string.Empty, "No se puede eliminar un cliente sin eliminar las mascotas primero.");

                    // Devolvemos la vista "Delete" con los datos para que muestre el error en el resumen
                    return View("Delete", persona);
                }
            }

            // 2. Si no entró al IF de arriba (porque es Empleado o Cliente sin mascotas), borra normalmente
            _context.Personas.Remove(persona);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // REINJECTÁ ESTE MÉTODO (que se voló al reemplazar el anterior)
    private bool PersonaExists(int? id)
    {
        return _context.Personas.Any(e => e.Id == id);
    }

} // <--- ESTA ÚLTIMA LLAVE CIERRA LA CLASE COMPLETAMENTE
