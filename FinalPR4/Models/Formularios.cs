using System.ComponentModel.DataAnnotations;

namespace Ventas.Models;

public class FormularioProducto
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(100)]
    public string Nombre { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una categoría.")]
    public int CategoriaId { get; set; }
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Indica un precio válido en bolivianos.")]
    public decimal Precio { get; set; }
    [Range(0, 1000000, ErrorMessage = "Indica un stock entre 0 y 1 000 000.")]
    public int Stock { get; set; }
}

public class FormularioVenta
{
    public int? ClienteId { get; set; }
    public int TipoClienteId { get; set; } = 1;
    public List<LineaVenta> Lineas { get; set; } = [];
    public int CategoriaSeleccionadaId { get; set; }
    public int CantidadNueva { get; set; } = 1;
    public string Metodo { get; set; } = "Efectivo";
    public decimal? Recibido { get; set; }
}

public class LineaVenta
{
    public int ProductoId { get; set; }
    public int? Cantidad { get; set; }
}
