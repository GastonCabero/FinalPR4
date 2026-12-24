using Ventas.Models;

namespace Ventas.Services;

// Strategy: cada método valida y construye el pago con sus propias reglas.
public abstract class FormaDePago
{
    public abstract string Nombre { get; }
    public abstract Pago Crear(FormularioVenta formulario, long totalCentavos);

    protected static long LeerMonto(FormularioVenta formulario)
    {
        if (formulario.Recibido is not decimal recibido || recibido <= 0 ||
            recibido > 10000000000m || decimal.Round(recibido, 2) != recibido)
            throw new ReglaDeVentaException("Escribe un monto recibido válido con hasta dos decimales.");

        return (long)(recibido * 100);
    }
}

public class Efectivo : FormaDePago
{
    public override string Nombre => "Efectivo";

    public override Pago Crear(FormularioVenta formulario, long totalCentavos)
    {
        var recibido = LeerMonto(formulario);
        if (recibido < totalCentavos)
            throw new ReglaDeVentaException("El efectivo recibido debe cubrir el total de la venta.");

        return new Pago { Metodo = Nombre, RecibidoCentavos = recibido };
    }
}

public class PagoExacto(string nombre) : FormaDePago
{
    public override string Nombre => nombre;

    public override Pago Crear(FormularioVenta formulario, long totalCentavos)
    {
        var recibido = LeerMonto(formulario);
        if (recibido != totalCentavos)
            throw new ReglaDeVentaException("Para QR o tarjeta, el monto recibido debe ser igual al total.");

        return new Pago { Metodo = Nombre, RecibidoCentavos = recibido };
    }
}

public class ReglaDeVentaException(string mensaje) : Exception(mensaje);
