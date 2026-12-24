using Microsoft.EntityFrameworkCore;
using Ventas.Models;

namespace Ventas.Data;

public class VentaRepository(VentasDb db)
{
    private IQueryable<Venta> Consulta(int? vendedorId) => db.Ventas.AsNoTracking()
        .Include(v => v.Cliente).Include(v => v.Usuario)
        .Where(v => vendedorId == null || v.UsuarioId == vendedorId);

    public Task<List<Venta>> Listar(int? vendedorId) =>
        Consulta(vendedorId).OrderByDescending(v => v.Id).ToListAsync();

    public Task<Venta?> Buscar(int id, int? vendedorId) => Consulta(vendedorId)
        .Include(v => v.Detalles).Include(v => v.Pago).Include(v => v.Descuento)
        .FirstOrDefaultAsync(v => v.Id == id);

    public void Agregar(Venta venta) => db.Ventas.Add(venta);
}
