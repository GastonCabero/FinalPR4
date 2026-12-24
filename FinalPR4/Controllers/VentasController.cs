using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ventas.Data;
using Ventas.Models;
using Ventas.Services;

namespace Ventas.Controllers;

[Authorize]
public class VentasController(VentasDb db, VentaRepository ventas, VentaService servicio) : Controller
{
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private int? Filtro => User.IsInRole("Administrador") ? null : UsuarioId;

    public async Task<IActionResult> Index() => View(await ventas.Listar(Filtro));

    public async Task<IActionResult> Detalle(int id)
    {
        var venta = await ventas.Buscar(id, Filtro);
        return venta == null ? NotFound() : View(venta);
    }

    [HttpGet]
    public Task<IActionResult> Nueva() => Formulario(new FormularioVenta());

    [HttpPost]
    public async Task<IActionResult> Nueva(FormularioVenta formulario, string? operacion, int? quitar,
        int? categoria, int? agregarProducto)
    {
        if (categoria is int categoriaId)
        {
            formulario.CategoriaSeleccionadaId = categoriaId;
            ModelState.Remove(nameof(formulario.CategoriaSeleccionadaId));
            return await Formulario(formulario);
        }

        if (operacion == "calcular")
            return await Formulario(formulario, calcularCambio: true);

        if (operacion == "descuento")
            return await Formulario(formulario);

        if (agregarProducto is int productoId)
        {
            if (formulario.CantidadNueva is < 1 or > 1000 ||
                !await db.Productos.AnyAsync(p => p.Id == productoId && p.Activo))
            {
                ModelState.AddModelError("", "Selecciona un producto y escribe una cantidad entre 1 y 1000.");
                return await Formulario(formulario);
            }

            var linea = formulario.Lineas.Find(l => l.ProductoId == productoId);
            var cantidad = (long)(linea?.Cantidad ?? 0) + formulario.CantidadNueva;
            if (cantidad > 1000)
            {
                ModelState.AddModelError("", "Puedes añadir hasta 1000 unidades del mismo producto.");
                return await Formulario(formulario);
            }

            if (linea == null)
                formulario.Lineas.Add(new LineaVenta { ProductoId = productoId, Cantidad = formulario.CantidadNueva });
            else
                linea.Cantidad = (int)cantidad;

            formulario.CantidadNueva = 1;
            ModelState.Remove(nameof(formulario.CantidadNueva));
            ModelState.Remove("Lineas");
            foreach (var clave in ModelState.Keys.Where(k => k.StartsWith("Lineas[")).ToList())
                ModelState.Remove(clave);
            return await Formulario(formulario);
        }

        if (quitar is int indice && indice >= 0 && indice < formulario.Lineas.Count)
        {
            formulario.Lineas.RemoveAt(indice);
            foreach (var clave in ModelState.Keys.Where(k => k.StartsWith("Lineas[")).ToList())
                ModelState.Remove(clave);
            return await Formulario(formulario);
        }

        if (ModelState.IsValid)
        {
            try
            {
                var id = await servicio.Registrar(formulario, UsuarioId);
                return RedirectToAction(nameof(Detalle), new { id });
            }
            catch (ReglaDeVentaException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }
        return await Formulario(formulario);
    }

    private async Task<IActionResult> Formulario(FormularioVenta formulario, bool calcularCambio = false)
    {
        ViewBag.Clientes = await db.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Categorias = await db.Categorias.Where(c =>
            !db.Productos.Any(p => p.CategoriaId == c.Id) ||
            db.Productos.Any(p => p.CategoriaId == c.Id && p.Activo)).OrderBy(c => c.Nombre).ToListAsync();
        var productos = await db.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync();
        ViewBag.Productos = productos;
        var tipos = await db.TiposCliente.OrderBy(t => t.Id).ToListAsync();
        ViewBag.TiposCliente = tipos;
        var tipo = tipos.Find(t => t.Id == formulario.TipoClienteId);
        var precios = productos.ToDictionary(p => p.Id, p => p.PrecioCentavos);
        var subtotal = formulario.Lineas.Sum(l => (long)precios.GetValueOrDefault(l.ProductoId) * (l.Cantidad ?? 0));
        var resumen = new ResumenDescuento(subtotal, tipo?.Porcentaje ?? 0);
        ViewBag.Resumen = resumen;
        if (calcularCambio && ModelState.IsValid)
        {
            try
            {
                if (formulario.Metodo != "Efectivo")
                    throw new ReglaDeVentaException("El cambio se calcula para pagos en efectivo.");
                if (formulario.Lineas.Count == 0 ||
                    formulario.Lineas.Any(l => !precios.ContainsKey(l.ProductoId) || l.Cantidad is not (>= 1 and <= 1000)))
                    throw new ReglaDeVentaException("Añade un producto válido antes de calcular el cambio.");

                if (tipo == null)
                    throw new ReglaDeVentaException("Selecciona un tipo de cliente válido.");
                var pago = servicio.PrepararPago(formulario, resumen.TotalCentavos);
                ViewBag.CambioCentavos = pago.CambioCentavos(resumen.TotalCentavos);
            }
            catch (ReglaDeVentaException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }
        return View("Nueva", formulario);
    }
}
