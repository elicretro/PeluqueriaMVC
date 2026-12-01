using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PeluqueriaCanina.Helpers;
using PeluqueriaCanina.Models;
using PeluqueriaCanina.Data;

namespace PeluqueriaCanina.Controllers
{
    [Authorize(Roles = "Cliente")]
    public class CarritosController : Controller
    {
        public IActionResult Index()
        {
            var carrito = HttpContext.Session
                .GetObjectFromJson<Carrito>("Carrito")
                ?? new Carrito();

            return View(carrito);
        }

        private readonly PeluqueriaContext _context;

        public CarritosController(PeluqueriaContext context)
        {
            _context = context;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Agregar(int id, int cantidad)
        {
            var producto = _context.Productos
                .FirstOrDefault(p => p.Id == id);

            if (producto == null)
            {
                return NotFound();
            }

            var carrito = HttpContext.Session
                .GetObjectFromJson<Carrito>("Carrito")
                ?? new Carrito();

            var itemExistente = carrito.Items
                .FirstOrDefault(item => item.ProductoId == id || item.Producto?.Id == id);
            var cantidadEnCarrito = itemExistente?.Cantidad ?? 0;

            if (cantidad <= 0)
            {
                TempData["Error"] = "La cantidad debe ser mayor que cero.";
                return RedirectToAction("Index", "Productos");
            }

            if (cantidadEnCarrito + cantidad > producto.Stock)
            {
                TempData["Error"] =
                    $"No hay stock suficiente de {producto.Nombre}. Disponible para agregar: {Math.Max(0, producto.Stock - cantidadEnCarrito)}.";
                return RedirectToAction("Index", "Productos");
            }

            if (itemExistente != null)
            {
                itemExistente.Cantidad += cantidad;
                itemExistente.Producto = producto;
                itemExistente.ProductoId = producto.Id;
            }
            else
            {
                carrito.Items.Add(new ItemCarrito
                {
                    Producto = producto,
                    ProductoId = producto.Id,
                    Cantidad = cantidad
                });
            }

            HttpContext.Session.SetObjectAsJson(
                "Carrito",
                carrito);

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Eliminar(int id)
        {
            var carrito = HttpContext.Session
                .GetObjectFromJson<Carrito>("Carrito")
                ?? new Carrito();

            var item = carrito.Items
                .FirstOrDefault(i => i.Producto.Id == id);

            if (item != null)
            {
                carrito.Items.Remove(item);
            }

            HttpContext.Session.SetObjectAsJson(
                "Carrito",
                carrito);

            return RedirectToAction(nameof(Index));
        }
        public IActionResult Vaciar()
        {
            HttpContext.Session.Remove("Carrito");

            return RedirectToAction(nameof(Index));
        }




    }
}