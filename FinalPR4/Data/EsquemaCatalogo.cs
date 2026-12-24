using Microsoft.EntityFrameworkCore;

namespace Ventas.Data;

public static class EsquemaCatalogo
{
    public static async Task Preparar(VentasDb db)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var clientes = await db.Database.SqlQueryRaw<int>(
            "SELECT count(*) AS Value FROM pragma_table_info('Clientes') WHERE name = 'Activo'").SingleAsync();
        var productos = await db.Database.SqlQueryRaw<int>(
            "SELECT count(*) AS Value FROM pragma_table_info('Productos') WHERE name = 'Activo'").SingleAsync();
        if (clientes == 0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Clientes ADD COLUMN Activo INTEGER NOT NULL DEFAULT 1");
        if (productos == 0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Productos ADD COLUMN Activo INTEGER NOT NULL DEFAULT 1");
        await transaccion.CommitAsync();
    }
}
