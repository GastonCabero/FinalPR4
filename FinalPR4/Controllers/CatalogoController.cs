using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ventas.Data;
using Ventas.Models;

namespace Ventas.Controllers;

[Authorize]
public class CatalogoController(VentasDb db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Clientes = await db.Clientes.Where(c => c.Activo).OrderBy(c => c.Nombre).ToListAsync();
        ViewBag.Categorias = await db.Categorias.Where(c =>
            !db.Productos.Any(p => p.CategoriaId == c.Id) ||
            db.Productos.Any(p => p.CategoriaId == c.Id && p.Activo)).OrderBy(c => c.Nombre).ToListAsync();
        return View(await db.Productos.Where(p => p.Activo).Include(p => p.Categoria).OrderBy(p => p.Nombre).ToListAsync());
    }

    [HttpGet, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Producto(int? id)
    {
        if (id == null) return await Formulario(new FormularioProducto());
        var producto = await db.Productos.FindAsync(id);
        if (producto == null || !producto.Activo) return NotFound();
        return await Formulario(new FormularioProducto
        {
            Nombre = producto.Nombre, CategoriaId = producto.CategoriaId,
            Precio = producto.PrecioCentavos / 100m, Stock = producto.Stock
        });
    }

    [HttpPost, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Producto(int? id, FormularioProducto formulario)
    {
        if (!await db.Categorias.AnyAsync(c => c.Id == formulario.CategoriaId))
            ModelState.AddModelError(nameof(formulario.CategoriaId), "Selecciona una categoría existente.");
        if (decimal.Round(formulario.Precio, 2) != formulario.Precio)
            ModelState.AddModelError(nameof(formulario.Precio), "Usa hasta dos decimales.");
        if (!ModelState.IsValid) return await Formulario(formulario);

        var producto = id == null ? new Producto() : await db.Productos.FindAsync(id);
        if (producto == null || !producto.Activo) return NotFound();
        producto.Nombre = formulario.Nombre.Trim();
        producto.CategoriaId = formulario.CategoriaId;
        producto.PrecioCentavos = (int)(formulario.Precio * 100);
        producto.Stock = formulario.Stock;
        if (id == null) db.Productos.Add(producto);
        await db.SaveChangesAsync();
        TempData["Mensaje"] = "Producto guardado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> EliminarProducto(int id)
    {
        var producto = await db.Productos.FindAsync(id);
        if (producto == null || !producto.Activo) return NotFound();
        db.Productos.Remove(producto);
        try
        {
            await db.SaveChangesAsync();
            TempData["Mensaje"] = "Producto eliminado.";
        }
        catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 787 or 1811 })
        {
            TempData["Mensaje"] = "El producto tiene ventas registradas y se conserva en el catálogo.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Categoria(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            TempData["Mensaje"] = "Escribe un nombre de categoría de hasta 100 caracteres.";
        else
        {
            db.Categorias.Add(new Categoria { Nombre = nombre.Trim() });
            await db.SaveChangesAsync();
            TempData["Mensaje"] = "Categoría registrada.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cliente(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 100)
            TempData["Mensaje"] = "Escribe un nombre de cliente de hasta 100 caracteres.";
        else
        {
            db.Clientes.Add(new Cliente { Nombre = nombre.Trim() });
            await db.SaveChangesAsync();
            TempData["Mensaje"] = "Cliente registrado.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Formulario(FormularioProducto formulario)
    {
        ViewBag.Categorias = await db.Categorias.OrderBy(c => c.Nombre).ToListAsync();
        return View("Producto", formulario);
    }
}
