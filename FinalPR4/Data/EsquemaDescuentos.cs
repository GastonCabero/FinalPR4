using Microsoft.EntityFrameworkCore;

namespace Ventas.Data;

public static class EsquemaDescuentos
{
    public static async Task Preparar(VentasDb db)
    {
        // Las dos tablas también se agregan a bases locales creadas antes de los descuentos.
        await using var transaccion = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS TiposCliente (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Nombre TEXT NOT NULL,
                Porcentaje INTEGER NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_TiposCliente_Nombre ON TiposCliente (Nombre);
            CREATE TABLE IF NOT EXISTS DescuentosVenta (
                VentaId INTEGER NOT NULL PRIMARY KEY REFERENCES Ventas(Id) ON DELETE RESTRICT,
                TipoClienteNombre TEXT NOT NULL,
                Porcentaje INTEGER NOT NULL,
                ImporteCentavos INTEGER NOT NULL
            );
            INSERT OR IGNORE INTO TiposCliente (Id, Nombre, Porcentaje)
                VALUES (1, 'Cliente normal', 0), (2, 'Promo 10 %', 10), (3, 'Cortesía', 100);
            """);
        await transaccion.CommitAsync();
    }
}
