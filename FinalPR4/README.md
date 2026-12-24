# Punto de venta

Proyecto formativo para una tienda de papelería. El administrador consulta todas las ventas y mantiene el catálogo. El vendedor registra clientes y ventas, consulta el catálogo y abre sus propias ventas.

## Abrir el sistema

Desde la carpeta `Ventas`, ejecuta `dotnet run` y abre [localhost:5180](http://localhost:5180). Necesitas el SDK de .NET 8. La primera ejecución restaura los paquetes NuGet y crea la base SQLite.

En el primer acceso desde la misma computadora, crea tu cuenta de administrador. Luego puedes crear una cuenta de vendedor desde el menú **Vendedores** y cargar tus categorías, productos y clientes desde **Catálogo**.

## Ubicación del código

- `Program.cs` prepara los servicios y arranca Kestrel. La dirección y el puerto están en `appsettings.json`.
- `Controllers/` recibe las solicitudes de las páginas y aplica los permisos.
- `Views/` incluye las pantallas Razor `.cshtml`. El estilo está en `wwwroot/sitio.css`.
- `Services/` valida el stock, calcula la venta y aplica la regla correspondiente al método de pago.
- `Data/` configura SQLite y contiene el repositorio de ventas.
- `App_Data/ventas.db` es la base local. Se genera al iniciar y se excluye de Git.

## Modelo y reglas

Una categoría agrupa productos. Una venta vincula a un cliente y al usuario que la registró. Los detalles vinculan la venta con sus productos y conservan el nombre y precio facturados. Cada venta tiene un pago.

En Nueva venta, filtra el listado por categoría, indica la cantidad y pulsa Añadir junto al producto. Puedes cambiar de categoría con el carrito cargado. Al volver a añadir un producto se suma su cantidad. El sistema calcula los subtotales en centavos y registra el pago junto con la baja de stock en una transacción. Para efectivo se registra el monto recibido y se puede consultar el cambio antes de guardar. Para QR y tarjeta se registra el importe exacto. El sistema conserva los productos que forman parte de una venta.

Se usa MVC para organizar las páginas, Repository para centralizar las consultas de venta y Strategy para las reglas de efectivo y pago exacto.

En **Tipos de cliente**, el administrador puede crear o editar descuentos entre 0 % y 100 %. Una venta permite elegir un tipo y ver el descuento antes del cobro. Los valores iniciales son Cliente normal (0 %), Promo 10 % y Cortesía (100 %). Cada venta guarda el nombre, el porcentaje y el importe aplicado en ese momento. Una cortesía registra la salida de stock con pago sin cargo.

## Pruebas y evidencia

Las pruebas en `Pruebas/` utilizan Playwright para .NET y navegan por las páginas reales. Para repetirlas, usa una ruta de SQLite nueva cada vez, porque los casos crean registros y cambian existencias.

Abre dos terminales en `Ventas`. En la primera:

```powershell
dotnet run -- --urls http://localhost:5181 --ArchivoSqlite App_Data/prueba-nueva.db
```

En la segunda:

```powershell
dotnet build Pruebas
powershell -ExecutionPolicy Bypass -File Pruebas/bin/Debug/net8.0/playwright.ps1 install chromium
dotnet run --project Pruebas -- http://localhost:5181 Evidencias
```

La carpeta de evidencias contiene las capturas de pantallas, validaciones, vista móvil y resultados. Para una defensa rápida, ingresa como vendedor, registra una venta y abre su detalle. Luego presenta el stock actualizado y el resultado de las pruebas.
