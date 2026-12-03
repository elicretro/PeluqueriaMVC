using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PeluqueriaCanina.Models;
using PeluqueriaCanina.Data;

[Authorize(Roles = "Cliente,Empleado")]
public class TurnosController : Controller
{
    private readonly PeluqueriaContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TurnosController(
        PeluqueriaContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: Turnos
    public async Task<IActionResult> Index()
    {
        var consulta = _context.Turnos.AsQueryable();

        if (!User.IsInRole("Empleado"))
        {
            var cliente = await ObtenerClienteActualAsync();
            if (cliente == null)
            {
                return Forbid();
            }

            consulta = consulta.Where(t => t.ClienteId == cliente.Id);
        }

        var turnos = await consulta
            .Include(t => t.Cliente)
            .Include(t => t.Mascota)
            .Include(t => t.Empleado)
            .ToListAsync();

        return View(turnos);
    }

    // GET: Turnos/Details/5
    public async Task<IActionResult> Details(int? idturno)
    {
        if (idturno == null)
        {
            return NotFound();
        }

        var consulta = _context.Turnos.AsQueryable();
        if (!User.IsInRole("Empleado"))
        {
            var cliente = await ObtenerClienteActualAsync();
            if (cliente == null)
            {
                return Forbid();
            }

            consulta = consulta.Where(t => t.ClienteId == cliente.Id);
        }

        var turno = await consulta
            .Include(t => t.Cliente)
            .Include(t => t.Mascota)
            .Include(t => t.Empleado)
            .FirstOrDefaultAsync(m => m.IdTurno == idturno);

        if (turno == null)
        {
            return NotFound();
        }

        return View(turno);
    }

    // GET: Turnos/Create
    public async Task<IActionResult> Create()
    {
        if (!User.IsInRole("Empleado") && await ObtenerClienteActualAsync() == null)
        {
            return Forbid();
        }

        await CargarDesplegablesConFiltro();
        return View();
    }

    // POST: Turnos/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("IdTurno,FechaHora,ClienteId,MascotaId,EmpleadoId,Estado,Tipo")] Turno turno)
    {
        bool esEmpleado = User.IsInRole("Empleado");
        Cliente? clienteActual = null;

        if (!esEmpleado)
        {
            clienteActual = await ObtenerClienteActualAsync();
            if (clienteActual == null)
            {
                return Forbid();
            }

            turno.ClienteId = clienteActual.Id;
            turno.Estado = EstadoTurno.Pendiente;

            ModelState.Remove("Estado");
            ModelState.Remove("ClienteId");
        }

        var clienteSeleccionado = await _context.Clientes.FindAsync(turno.ClienteId);
        var mascotaSeleccionada = await _context.Mascotas.FindAsync(turno.MascotaId);
        if (clienteSeleccionado == null || mascotaSeleccionada == null || mascotaSeleccionada.ClienteId != turno.ClienteId)
        {
            ModelState.AddModelError("MascotaId", "La mascota seleccionada no pertenece al cliente indicado.");
        }

        // =========================================================
        // SOLUCIÓN: Removemos las propiedades de navegación del validador
        // =========================================================
        ModelState.Remove("Cliente");
        ModelState.Remove("Mascota");
        ModelState.Remove("Empleado");
        // =========================================================

        // 1. Validación de compatibilidad de servicio y empleado en el servidor
        var empleado = await _context.Empleados.FindAsync(turno.EmpleadoId);
        if (empleado != null)
        {
            if (!EsEmpleadoAptoParaServicio(empleado.Puesto, turno.Tipo))
            {
                ModelState.AddModelError("EmpleadoId", $"El empleado {empleado.Nombre} {empleado.Apellido} ({empleado.Puesto}) no realiza el servicio de {turno.Tipo}.");
            }
        }
        else
        {
            ModelState.AddModelError("EmpleadoId", "El empleado seleccionado no es válido.");
        }

        // 2. La fecha del turno no puede ser anterior al día actual.
        if (turno.FechaHora.Date < DateTime.Today)
        {
            ModelState.AddModelError("FechaHora", "No se pueden programar turnos con fecha anterior al día actual.");
        }

        // 3. Validación de rango de atención (08:00 a 19:00 hs)
        int hora = turno.FechaHora.Hour;
        if (hora < 8 || hora >= 19)
        {
            ModelState.AddModelError("FechaHora", "El horario del turno debe estar entre las 08:00 y las 19:00 hs.");
        }

        // 4. Evitar solapamiento de horarios (Duración estimada: 1 hora)
        if (ModelState.IsValid)
        {
            DateTime inicioNuevo = turno.FechaHora;
            DateTime finNuevo = turno.FechaHora.AddHours(1);

            bool empleadoOcupado = await _context.Turnos.AnyAsync(t =>
                t.EmpleadoId == turno.EmpleadoId &&
                t.FechaHora < finNuevo &&
                t.FechaHora.AddHours(1) > inicioNuevo
            );

            if (empleadoOcupado)
            {
                ModelState.AddModelError("FechaHora", "El empleado seleccionado ya tiene un turno asignado que se superpone con este horario.");
            }

            bool mascotaOcupada = await _context.Turnos.AnyAsync(t =>
                t.MascotaId == turno.MascotaId &&
                t.FechaHora < finNuevo &&
                t.FechaHora.AddHours(1) > inicioNuevo
            );

            if (mascotaOcupada)
            {
                ModelState.AddModelError("MascotaId", "Esta mascota ya tiene otro turno programado en un horario que se superpone.");
            }
        }

        if (ModelState.IsValid)
        {
            _context.Add(turno);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await CargarDesplegablesConFiltro(turno);
        return View(turno);
    }

    // GET: Turnos/Edit/5
    public async Task<IActionResult> Edit(int? idturno)
    {
        if (idturno == null)
        {
            return NotFound();
        }

        var consulta = _context.Turnos.AsQueryable();
        if (!User.IsInRole("Empleado"))
        {
            var cliente = await ObtenerClienteActualAsync();
            if (cliente == null)
            {
                return Forbid();
            }

            consulta = consulta.Where(t => t.ClienteId == cliente.Id);
        }

        var turno = await consulta.FirstOrDefaultAsync(t => t.IdTurno == idturno);
        if (turno == null)
        {
            return NotFound();
        }

        await CargarDesplegablesConFiltro(turno);
        return View(turno);
    }
    // POST: Turnos/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? idturno, [Bind("IdTurno,FechaHora,ClienteId,MascotaId,EmpleadoId,Estado,Tipo")] Turno turno)
    {
        if (idturno != turno.IdTurno)
        {
            return NotFound();
        }

        var turnoExistente = await _context.Turnos.FindAsync(turno.IdTurno);
        if (turnoExistente == null)
        {
            return NotFound();
        }

        bool esEmpleado = User.IsInRole("Empleado");
        if (!esEmpleado)
        {
            var cliente = await ObtenerClienteActualAsync();
            if (cliente == null)
            {
                return Forbid();
            }

            if (turnoExistente.ClienteId != cliente.Id)
            {
                return NotFound();
            }

            turno.ClienteId = turnoExistente.ClienteId;
            turno.Estado = turnoExistente.Estado;
            ModelState.Remove("Estado");
            ModelState.Remove("ClienteId");
        }

        var clienteSeleccionado = await _context.Clientes.FindAsync(turno.ClienteId);
        var mascotaSeleccionada = await _context.Mascotas.FindAsync(turno.MascotaId);
        if (clienteSeleccionado == null || mascotaSeleccionada == null || mascotaSeleccionada.ClienteId != turno.ClienteId)
        {
            ModelState.AddModelError("MascotaId", "La mascota seleccionada no pertenece al cliente indicado.");
        }

        // =================================================================
        // SOLUCIÓN: Evitamos que Entity Framework exija los objetos completos 
        // de navegación que causaban los errores de validación.
        // =================================================================
        ModelState.Remove("Cliente");
        ModelState.Remove("Mascota");
        ModelState.Remove("Empleado");
        // =================================================================

        // 1. Validación de puesto del empleado en edición
        var empleado = await _context.Empleados.FindAsync(turno.EmpleadoId);
        if (empleado != null)
        {
            if (!EsEmpleadoAptoParaServicio(empleado.Puesto, turno.Tipo))
            {
                ModelState.AddModelError("EmpleadoId", $"El empleado {empleado.Nombre} {empleado.Apellido} ({empleado.Puesto}) no realiza el servicio de {turno.Tipo}.");
            }
        }
        else
        {
            ModelState.AddModelError("EmpleadoId", "El empleado seleccionado no es válido.");
        }

        // 2. La fecha del turno no puede ser anterior al día actual.
        if (turno.FechaHora.Date < DateTime.Today)
        {
            ModelState.AddModelError("FechaHora", "No se pueden programar turnos con fecha anterior al día actual.");
        }

        // 3. Validación de rango de atención (08:00 a 19:00 hs)
        int hora = turno.FechaHora.Hour;
        if (hora < 8 || hora >= 19)
        {
            ModelState.AddModelError("FechaHora", "El horario del turno debe estar entre las 08:00 y las 19:00 hs.");
        }

        // 4. Evitar solapamiento de horarios (excluyendo el turno actual que se está editando)
        if (ModelState.IsValid)
        {
            DateTime inicioNuevo = turno.FechaHora;
            DateTime finNuevo = turno.FechaHora.AddHours(1);

            // Verificamos si el empleado está ocupado (pero ignoramos este mismo turno que estamos editando)
            bool empleadoOcupado = await _context.Turnos.AnyAsync(t =>
                t.IdTurno != turno.IdTurno &&
                t.EmpleadoId == turno.EmpleadoId &&
                t.FechaHora < finNuevo &&
                t.FechaHora.AddHours(1) > inicioNuevo
            );

            if (empleadoOcupado)
            {
                ModelState.AddModelError("FechaHora", "El empleado seleccionado ya tiene un turno asignado que se superpone con este horario.");
            }

            // Verificamos si la mascota está ocupada (ignorando este mismo turno)
            bool mascotaOcupada = await _context.Turnos.AnyAsync(t =>
                t.IdTurno != turno.IdTurno &&
                t.MascotaId == turno.MascotaId &&
                t.FechaHora < finNuevo &&
                t.FechaHora.AddHours(1) > inicioNuevo
            );

            if (mascotaOcupada)
            {
                ModelState.AddModelError("MascotaId", "Esta mascota ya tiene otro turno programado en un horario que se superpone.");
            }
        }

        if (ModelState.IsValid)
        {
            try
            {
                turnoExistente.FechaHora = turno.FechaHora;
                turnoExistente.MascotaId = turno.MascotaId;
                turnoExistente.EmpleadoId = turno.EmpleadoId;
                turnoExistente.Tipo = turno.Tipo;

                if (esEmpleado)
                {
                    turnoExistente.ClienteId = turno.ClienteId;
                    turnoExistente.Estado = turno.Estado;
                }

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!TurnoExists(turno.IdTurno))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // Si llegó acá por un error de validación, recargamos los combos respetando lo seleccionado
        await CargarDesplegablesConFiltro(turno);
        return View(turno);
    }

    // GET: Turnos/Delete/5
    public async Task<IActionResult> Delete(int? idturno)
    {
        if (idturno == null)
        {
            return NotFound();
        }

        var consulta = _context.Turnos.AsQueryable();
        if (!User.IsInRole("Empleado"))
        {
            var cliente = await ObtenerClienteActualAsync();
            if (cliente == null)
            {
                return Forbid();
            }

            consulta = consulta.Where(t => t.ClienteId == cliente.Id);
        }

        var turno = await consulta
            .Include(t => t.Cliente)
            .Include(t => t.Mascota)
            .Include(t => t.Empleado)
            .FirstOrDefaultAsync(m => m.IdTurno == idturno);

        if (turno == null)
        {
            return NotFound();
        }

        return View(turno);
    }

    // POST: Turnos/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? idturno)
    {
        if (idturno == null)
        {
            return NotFound();
        }

        var consulta = _context.Turnos.AsQueryable();
        if (!User.IsInRole("Empleado"))
        {
            var cliente = await ObtenerClienteActualAsync();
            if (cliente == null)
            {
                return Forbid();
            }

            consulta = consulta.Where(t => t.ClienteId == cliente.Id);
        }

        var turno = await consulta.FirstOrDefaultAsync(t => t.IdTurno == idturno);
        if (turno == null)
        {
            return NotFound();
        }

        _context.Turnos.Remove(turno);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // =========================================================
    // ENDPOINT AJAX: Retorna los empleados aptos según el TipoServicio elegido
    // =========================================================
    [HttpGet]
    public async Task<IActionResult> GetEmpleadosPorServicio(TipoServicio tipoServicio)
    {
        var todosLosEmpleados = await _context.Empleados.ToListAsync();

        // Filtramos en memoria aplicando la regla de negocio
        var empleadosFiltrados = todosLosEmpleados
            .Where(e => EsEmpleadoAptoParaServicio(e.Puesto, tipoServicio))
            .Select(e => new {
                id = e.Id,
                nombreCompleto = $"{e.Apellido}, {e.Nombre} ({e.Puesto})"
            })
            .ToList();

        return Json(empleadosFiltrados);
    }

    // =========================================================
    // MÉTODOS AUXILIARES PRIVADOS
    // =========================================================

    private async Task<Cliente?> ObtenerClienteActualAsync()
    {
        var usuario = await _userManager.GetUserAsync(User);
        if (usuario?.PersonaId == null)
        {
            return null;
        }

        return await _context.Clientes.FindAsync(usuario.PersonaId.Value);
    }

    private bool TurnoExists(int? idturno)
    {
        return _context.Turnos.Any(e => e.IdTurno == idturno);
    }

    // Carga los desplegables aplicando filtros dinámicos iniciales si ya hay un turno con datos
    private async Task CargarDesplegablesConFiltro(Turno turno = null)
    {
        bool esEmpleado = User.IsInRole("Empleado");

        if (esEmpleado)
        {
            var clientes = await _context.Personas.OfType<Cliente>().ToListAsync();
            ViewData["ClienteId"] = new SelectList(clientes, "Id", "Apellido", turno?.ClienteId);
            ViewData["MascotaId"] = new SelectList(_context.Mascotas, "Id", "Nombre", turno?.MascotaId);
        }
        else
        {
            var clienteLogueado = await ObtenerClienteActualAsync();

            ViewData["ClienteId"] = new SelectList(
                new[] { clienteLogueado }.Where(c => c != null),
                "Id",
                "Apellido",
                clienteLogueado?.Id);

            var mascotasDelCliente = clienteLogueado == null
                ? new List<Mascota>()
                : await _context.Mascotas
                    .Where(m => m.ClienteId == clienteLogueado.Id)
                    .ToListAsync();
            ViewData["MascotaId"] = new SelectList(mascotasDelCliente, "Id", "Nombre", turno?.MascotaId);
        }

        // Si ya hay un tipo de servicio preseleccionado, filtramos los empleados iniciales, si no, traemos a los no-recepcionistas
        List<Empleado> empleadosDisponibles;
        if (turno != null)
        {
            var todos = await _context.Empleados.ToListAsync();
            empleadosDisponibles = todos.Where(e => EsEmpleadoAptoParaServicio(e.Puesto, turno.Tipo)).ToList();
        }
        else
        {
            empleadosDisponibles = await _context.Empleados.Where(e => e.Puesto != TipoPuesto.Recepcionista).ToListAsync();
        }

        ViewData["EmpleadoId"] = new SelectList(empleadosDisponibles, "Id", "Apellido", turno?.EmpleadoId);
        ViewData["TipoServicioList"] = new SelectList(Enum.GetValues(typeof(TipoServicio)), turno?.Tipo);
        ViewData["EstadoTurnoList"] = new SelectList(Enum.GetValues(typeof(EstadoTurno)), turno?.Estado);
    }

    // Regla de compatibilidad centralizada (Para no repetir lógica en Create, Edit y Endpoint AJAX)
    private static bool EsEmpleadoAptoParaServicio(TipoPuesto puesto, TipoServicio servicio)
    {
        // El recepcionista nunca trabaja en servicios estéticos o de salud
        if (puesto == TipoPuesto.Recepcionista) return false;

        // Adaptá los nombres de tus Enums de TipoServicio si se llaman diferente
        switch (servicio)
        {
            case TipoServicio.Peluqueria:
                return puesto == TipoPuesto.Peluquero;

            case TipoServicio.Veterinaria:
                return puesto == TipoPuesto.Veterinario;

            default:
                return false;
        }
    }
}