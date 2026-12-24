namespace Ventas.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";
    public string ClaveHash { get; set; } = "";
}

public class Cliente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; } = true;
}

public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class Producto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; } = true;
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;
    public int PrecioCentavos { get; set; }
    public int Stock { get; set; }
}

public class Venta
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTime Fecha { get; set; }
    public long TotalCentavos { get; set; }
    public List<DetalleVenta> Detalles { get; set; } = [];
    public Pago Pago { get; set; } = null!;
    public DescuentoVenta? Descuento { get; set; }
}

public class TipoCliente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public int Porcentaje { get; set; }
}

public class DescuentoVenta
{
    public int VentaId { get; set; }
    public string TipoClienteNombre { get; set; } = "";
    public int Porcentaje { get; set; }
    public long ImporteCentavos { get; set; }
}

public record ResumenDescuento(long SubtotalCentavos, int Porcentaje)
{
    public long DescuentoCentavos =>
        (long)decimal.Round(SubtotalCentavos * (decimal)Porcentaje / 100, 0, MidpointRounding.AwayFromZero);
    public long TotalCentavos => SubtotalCentavos - DescuentoCentavos;
}

public class DetalleVenta
{
    public int Id { get; set; }
    public int VentaId { get; set; }
    public int ProductoId { get; set; }
    public string NombreProducto { get; set; } = "";
    public int Cantidad { get; set; }
    public int PrecioCentavos { get; set; }
}

public class Pago
{
    public int VentaId { get; set; }
    public string Metodo { get; set; } = "";
    public long RecibidoCentavos { get; set; }
    public long CambioCentavos(long totalCentavos) => RecibidoCentavos - totalCentavos;
}
