using Microsoft.EntityFrameworkCore;
using Ventas.Data;
using Ventas.Models;

namespace Ventas.Services;

public class VentaService(VentasDb db, VentaRepository ventas, IEnumerable<FormaDePago> formas)
{
    public Pago PrepararPago(FormularioVenta formulario, long totalCentavos)
    {
        if (totalCentavos == 0)
        {
            if (formulario.Recibido is not (null or 0))
                throw new ReglaDeVentaException("Para una venta sin cargo, deja el monto vacío o escribe cero.");
            return new Pago { Metodo = "Sin cargo", RecibidoCentavos = 0 };
        }

        var forma = formas.SingleOrDefault(f => f.Nombre == formulario.Metodo)
            ?? throw new ReglaDeVentaException("Selecciona un método de pago válido.");
        return forma.Crear(formulario, totalCentavos);
    }

    public async Task<int> Registrar(FormularioVenta formulario, int usuarioId)
    {
        var lineas = formulario.Lineas
            .Where(l => l.ProductoId != 0 || l.Cantidad.HasValue).ToList();
        if (lineas.Count == 0 ||
            lineas.Any(l => l.ProductoId <= 0 || l.Cantidad is not (>= 1 and <= 1000)))
            throw new ReglaDeVentaException("Añade al menos un producto con cantidad entre 1 y 1000.");

        // SQLite reserva la escritura antes de consultar el stock. El pago y el descuento se guardan juntos.
        await using var transaccion = await db.Database.BeginTransactionAsync();
        if (formulario.ClienteId is not int clienteId || !await db.Clientes.AnyAsync(c => c.Id == clienteId && c.Activo))
            throw new ReglaDeVentaException("Selecciona un cliente válido.");

        var tipo = await db.TiposCliente.FindAsync(formulario.TipoClienteId)
            ?? throw new ReglaDeVentaException("Selecciona un tipo de cliente válido.");
        var venta = new Venta { ClienteId = clienteId, UsuarioId = usuarioId, Fecha = DateTime.UtcNow };
        var salidas = new List<(Producto Producto, int Cantidad)>();
        long subtotal = 0;
        foreach (var grupo in lineas.GroupBy(l => l.ProductoId))
        {
            var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == grupo.Key && p.Activo)
                ?? throw new ReglaDeVentaException("Uno de los productos ya no está disponible.");
            var cantidad = grupo.Sum(l => l.Cantidad!.Value);
            if (cantidad > 1000)
                throw new ReglaDeVentaException($"La cantidad máxima de {producto.Nombre} por venta es 1000.");
            if (producto.Stock < cantidad)
                throw new ReglaDeVentaException($"Stock insuficiente para {producto.Nombre}. Disponible: {producto.Stock}.");

            venta.Detalles.Add(new DetalleVenta
            {
                ProductoId = producto.Id, NombreProducto = producto.Nombre,
                PrecioCentavos = producto.PrecioCentavos, Cantidad = cantidad
            });
            subtotal += (long)cantidad * producto.PrecioCentavos;
            salidas.Add((producto, cantidad));
        }

        var resumen = new ResumenDescuento(subtotal, tipo.Porcentaje);
        venta.TotalCentavos = resumen.TotalCentavos;
        venta.Descuento = new DescuentoVenta
        {
            TipoClienteNombre = tipo.Nombre, Porcentaje = tipo.Porcentaje,
            ImporteCentavos = resumen.DescuentoCentavos
        };
        venta.Pago = PrepararPago(formulario, venta.TotalCentavos);
        foreach (var (producto, cantidad) in salidas)
            producto.Stock -= cantidad;

        ventas.Agregar(venta);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return venta.Id;
    }
}
