using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ventas.Data;
using Ventas.Models;

namespace Ventas.Controllers;

[Authorize(Roles = "Administrador")]
public class TiposClienteController(VentasDb db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.TiposCliente.OrderBy(t => t.Id).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Guardar(int? id, string? nombre, int? porcentaje)
    {
        nombre = nombre?.Trim();
        if (string.IsNullOrEmpty(nombre) || nombre.Length > 60 || porcentaje is not (>= 0 and <= 100))
        {
            TempData["Mensaje"] = "Escribe un nombre y un porcentaje entero entre 0 y 100.";
            return RedirectToAction(nameof(Index));
        }

        var tipo = id == null ? new TipoCliente() : await db.TiposCliente.FindAsync(id);
        if (tipo == null) return NotFound();

        if (await db.TiposCliente.AnyAsync(t => t.Id != tipo.Id && t.Nombre == nombre))
        {
            TempData["Mensaje"] = "Ya existe un tipo de cliente con ese nombre.";
            return RedirectToAction(nameof(Index));
        }

        tipo.Nombre = nombre;
        tipo.Porcentaje = porcentaje.Value;
        if (id == null) db.TiposCliente.Add(tipo);
        try
        {
            await db.SaveChangesAsync();
            TempData["Mensaje"] = "Tipo de cliente guardado.";
        }
        catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            TempData["Mensaje"] = "Ya existe un tipo de cliente con ese nombre.";
        }
        return RedirectToAction(nameof(Index));
    }
}
