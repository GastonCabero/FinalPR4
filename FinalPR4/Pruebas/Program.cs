using System.Net;
using Microsoft.Playwright;

if (args.Length != 2)
{
    Console.Error.WriteLine("Uso: dotnet run --project Pruebas -- URL CARPETA_CAPTURAS");
    return 1;
}

var carpeta = Path.GetFullPath(args[1]);
Directory.CreateDirectory(carpeta);
using var playwright = await Playwright.CreateAsync();
await using var navegador = await playwright.Chromium.LaunchAsync(new() { Channel = "chromium" });
var opciones = new BrowserNewPageOptions { BaseURL = args[0], ViewportSize = new() { Width = 1280, Height = 900 } };
var admin = await navegador.NewPageAsync(opciones);
var vendedor = await navegador.NewPageAsync(opciones);
var resultados = new List<string>();
const string claveAdmin = "Pruebas-Admin-123!";
const string claveVendedor = "Pruebas-Vendedor-123!";

async Task Captura(IPage pagina, string nombre) => await pagina.ScreenshotAsync(new()
{
    Path = Path.Combine(carpeta, nombre + ".png"),
    FullPage = true
});

async Task Entrar(IPage pagina, string usuario, string clave)
{
    await pagina.GetByLabel("Usuario", new() { Exact = true }).FillAsync(usuario);
    await pagina.GetByLabel("Contraseña").FillAsync(clave);
    await pagina.GetByRole(AriaRole.Button, new() { Name = "Entrar" }).ClickAsync();
}

async Task Ver(IPage pagina, string texto) =>
    await Assertions.Expect(pagina.GetByText(texto, new() { Exact = true })).ToBeVisibleAsync();

void Aprobado(string nombre)
{
    resultados.Add(nombre);
    Console.WriteLine($"APROBADO  {nombre}");
}

await admin.GotoAsync("/");
await Assertions.Expect(admin.GetByRole(AriaRole.Heading, new() { Name = "Crear administrador" })).ToBeVisibleAsync();
await admin.GetByLabel("Usuario", new() { Exact = true }).FillAsync("admin");
await admin.GetByLabel("Contraseña").FillAsync(claveAdmin);
await admin.GetByRole(AriaRole.Button, new() { Name = "Crear administrador" }).ClickAsync();
await Ver(admin, "Iniciar sesión");
await Captura(admin, "01-inicio-de-sesion");
Aprobado("CP-01 · La página exige iniciar sesión");

await Entrar(admin, "admin", "incorrecta");
await Ver(admin, "Usuario o contraseña incorrectos.");
await Captura(admin, "02-validacion-de-acceso");
Aprobado("CP-02 · Una contraseña incorrecta muestra el error");

await Entrar(admin, "admin", claveAdmin);
await Ver(admin, "Aún no hay ventas registradas.");
await Captura(admin, "03-ventas-sin-registros");
Aprobado("CP-03 · El administrador entra y ve el registro de ventas");

await admin.GotoAsync("/Cuenta/NuevoVendedor");
await admin.GetByLabel("Usuario", new() { Exact = true }).FillAsync("vendedor");
await admin.GetByLabel("Contraseña").FillAsync(claveVendedor);
await admin.GetByRole(AriaRole.Button, new() { Name = "Crear vendedor" }).ClickAsync();
await Ver(admin, "Vendedor creado.");

await admin.GotoAsync("/Catalogo");
await Assertions.Expect(admin.GetByRole(AriaRole.Row)).ToHaveCountAsync(1);
await admin.GetByLabel("Nombre de categoría").FillAsync("Papelería");
await admin.GetByRole(AriaRole.Button, new() { Name = "Agregar categoría" }).ClickAsync();
await Ver(admin, "Categoría registrada.");
await admin.GetByRole(AriaRole.Link, new() { Name = "Nuevo producto" }).ClickAsync();
await admin.GetByLabel("Nombre", new() { Exact = true }).FillAsync("Cuaderno");
await admin.GetByLabel("Categoría").SelectOptionAsync(new SelectOptionValue { Label = "Papelería" });
await admin.GetByLabel("Precio en Bs").FillAsync("12");
await admin.GetByLabel("Stock").FillAsync("25");
await admin.GetByRole(AriaRole.Button, new() { Name = "Guardar producto" }).ClickAsync();
await Ver(admin, "Producto guardado.");
await admin.GetByLabel("Nombre de categoría").FillAsync("Escritura");
await admin.GetByRole(AriaRole.Button, new() { Name = "Agregar categoría" }).ClickAsync();
await Ver(admin, "Categoría registrada.");
await admin.GetByLabel("Nombre de cliente").FillAsync("Ana Rojas");
await admin.GetByRole(AriaRole.Button, new() { Name = "Agregar cliente" }).ClickAsync();
await Ver(admin, "Cliente registrado.");
await Captura(admin, "04-catalogo-administrador");
Aprobado("CP-04 · Se guardan la categoría y el cliente");

await admin.GetByRole(AriaRole.Link, new() { Name = "Nuevo producto" }).ClickAsync();
await admin.GetByLabel("Nombre", new() { Exact = true }).FillAsync("Marcador");
await admin.GetByLabel("Categoría").SelectOptionAsync(new SelectOptionValue { Label = "Escritura" });
await admin.GetByLabel("Precio en Bs").FillAsync("4.50");
await admin.GetByLabel("Stock").FillAsync("10");
await Captura(admin, "05-nuevo-producto");
await admin.GetByRole(AriaRole.Button, new() { Name = "Guardar producto" }).ClickAsync();
await Ver(admin, "Producto guardado.");
var marcador = admin.GetByRole(AriaRole.Row).Filter(new() { HasText = "Marcador" });
await Assertions.Expect(marcador.GetByRole(AriaRole.Cell, new() { Name = "Bs 4.50", Exact = true })).ToBeVisibleAsync();
await marcador.GetByRole(AriaRole.Link, new() { Name = "Editar" }).ClickAsync();
await admin.GetByLabel("Stock").FillAsync("12");
await Captura(admin, "06-editar-producto");
await admin.GetByRole(AriaRole.Button, new() { Name = "Guardar producto" }).ClickAsync();
await Assertions.Expect(marcador.GetByText("12", new() { Exact = true })).ToBeVisibleAsync();
Aprobado("CP-05 · El administrador crea y edita un producto con precio decimal");

await vendedor.GotoAsync("/");
await Entrar(vendedor, "vendedor", claveVendedor);
var respuesta = await vendedor.GotoAsync("/Catalogo/Producto");
if (respuesta?.Status != 403) throw new Exception("Se esperaba acceso denegado para el vendedor.");
await Captura(vendedor, "07-acceso-restringido");
Aprobado("CP-06 · El vendedor recibe 403 al intentar gestionar productos");

await vendedor.GotoAsync("/Ventas/Nueva");
await Captura(vendedor, "08-nueva-venta");
async Task Añadir(IPage pagina, string producto, string cantidad)
{
    await pagina.Locator("#CantidadNueva").FillAsync(cantidad);
    await pagina.GetByRole(AriaRole.Button, new() { Name = $"Añadir {producto}", Exact = true }).ClickAsync();
}

var registrar = vendedor.GetByRole(AriaRole.Button, new() { Name = "Registrar venta" });
await Añadir(vendedor, "Marcador", "13");
await Assertions.Expect(vendedor.Locator(".validation-summary-errors")).ToHaveCountAsync(0);
await vendedor.Locator("#ClienteId").SelectOptionAsync(new SelectOptionValue { Label = "Ana Rojas" });
await vendedor.GetByLabel("Monto recibido en Bs").FillAsync("100");
await registrar.ClickAsync();
await Ver(vendedor, "Stock insuficiente para Marcador. Disponible: 12.");
await Captura(vendedor, "09-validacion-stock");
Aprobado("CP-07 · Se rechaza la venta si falta stock");

await vendedor.GetByRole(AriaRole.Button, new() { Name = "Quitar Marcador" }).ClickAsync();
await Añadir(vendedor, "Marcador", "1");
await Añadir(vendedor, "Marcador", "1");
var papeleria = vendedor.GetByRole(AriaRole.Button, new() { Name = "Papelería", Exact = true });
await papeleria.ClickAsync();
await Assertions.Expect(papeleria).ToHaveAttributeAsync("aria-pressed", "true");
await Assertions.Expect(vendedor.GetByRole(AriaRole.Button, new() { Name = "Añadir Marcador" })).ToHaveCountAsync(0);
await Assertions.Expect(vendedor.Locator("#ClienteId")).Not.ToHaveValueAsync("");
await Añadir(vendedor, "Cuaderno", "1");
await Assertions.Expect(vendedor.GetByRole(AriaRole.Row).Filter(new() { HasText = "Marcador" })
    .GetByRole(AriaRole.Cell, new() { Name = "2", Exact = true })).ToBeVisibleAsync();
await Ver(vendedor, "Total Bs 21.00");
await Captura(vendedor, "17-carrito-con-varios-productos");
Aprobado("CP-13 · El filtro muestra la categoría elegida y conserva cliente y carrito");
await vendedor.GetByRole(AriaRole.Button, new() { Name = "Quitar Cuaderno" }).ClickAsync();
await Ver(vendedor, "Total Bs 9.00");
Aprobado("CP-11 · El carrito añade productos, acumula cantidades y recalcula al quitar");

await vendedor.GetByLabel("Monto recibido en Bs").FillAsync("8");
await registrar.ClickAsync();
await Ver(vendedor, "El efectivo recibido debe cubrir el total de la venta.");
await Captura(vendedor, "10-validacion-pago");
Aprobado("CP-08 · Se rechaza el efectivo insuficiente");

await vendedor.GetByLabel("Monto recibido en Bs").FillAsync("20");
await vendedor.GetByRole(AriaRole.Button, new() { Name = "Calcular cambio en efectivo" }).ClickAsync();
await Ver(vendedor, "Cambio a entregar Bs 11.00");
await Captura(vendedor, "18-calculo-de-cambio");
await registrar.ClickAsync();
await Ver(vendedor, "Total Bs 9.00");
await Assertions.Expect(vendedor.GetByText("Cambio Bs 11.00", new() { Exact = true })).ToBeVisibleAsync();
await Captura(vendedor, "11-detalle-venta-efectivo");
await admin.GotoAsync("/Catalogo");
await Assertions.Expect(marcador.GetByText("10", new() { Exact = true })).ToBeVisibleAsync();
await marcador.GetByRole(AriaRole.Button, new() { Name = "Eliminar Marcador" }).ClickAsync();
await Ver(admin, "El producto tiene ventas registradas y se conserva en el catálogo.");
await Captura(admin, "12-stock-y-producto-vendido");
Aprobado("CP-09 · La venta calcula el cambio, descuenta stock y conserva el producto vendido");

await admin.GotoAsync("/Ventas/Nueva");
await admin.Locator("#ClienteId").SelectOptionAsync(new SelectOptionValue { Label = "Ana Rojas" });
await Añadir(admin, "Marcador", "1");
await Añadir(admin, "Cuaderno", "1");
await admin.GetByLabel("Método").SelectOptionAsync("QR");
await admin.GetByLabel("Monto recibido en Bs").FillAsync("16");
await admin.GetByRole(AriaRole.Button, new() { Name = "Registrar venta" }).ClickAsync();
await Ver(admin, "Para QR o tarjeta, el monto recibido debe ser igual al total.");
await admin.GetByLabel("Monto recibido en Bs").FillAsync("16.50");
await admin.GetByRole(AriaRole.Button, new() { Name = "Registrar venta" }).ClickAsync();
await Ver(admin, "Pago QR");
await Ver(admin, "Total Bs 16.50");
await Assertions.Expect(admin.GetByText("Cambio", new() { Exact = true })).ToHaveCountAsync(0);
await Captura(admin, "13-detalle-venta-qr");
var ventaAdmin = admin.Url;
var accesoAjeno = await vendedor.APIRequest.GetAsync(ventaAdmin);
if (accesoAjeno.Status != 404) throw new Exception("El vendedor no debe poder consultar ventas ajenas.");
Aprobado("CP-10 · QR valida el monto exacto y el vendedor solo consulta sus ventas");

await admin.GotoAsync("/Ventas/Nueva");
await admin.Locator("#ClienteId").SelectOptionAsync(new SelectOptionValue { Label = "Ana Rojas" });
await Añadir(admin, "Cuaderno", "1");
await admin.GetByLabel("Método").SelectOptionAsync("Tarjeta");
await admin.GetByLabel("Monto recibido en Bs").FillAsync("12");
await admin.GetByRole(AriaRole.Button, new() { Name = "Registrar venta" }).ClickAsync();
await Ver(admin, "Pago Tarjeta");
await Assertions.Expect(admin.GetByText("Cambio", new() { Exact = true })).ToHaveCountAsync(0);
await Captura(admin, "19-detalle-venta-tarjeta");
Aprobado("CP-12 · Tarjeta registra el monto exacto sin cambio");

await admin.GotoAsync("/");
await Assertions.Expect(admin.GetByRole(AriaRole.Link, new() { Name = "Ver detalle" })).ToHaveCountAsync(3);
await Captura(admin, "14-listado-de-ventas");
await vendedor.SetViewportSizeAsync(390, 844);
await vendedor.GotoAsync("/Ventas/Nueva");
await vendedor.GetByRole(AriaRole.Button, new() { Name = "Escritura", Exact = true }).ClickAsync();
await Añadir(vendedor, "Marcador", "1");
await Captura(vendedor, "15-formulario-en-celular");

await admin.GotoAsync("/Ventas/Nueva");
await admin.Locator("#ClienteId").SelectOptionAsync(new SelectOptionValue { Label = "Ana Rojas" });
await Añadir(admin, "Cuaderno", "1");
await admin.Locator("#TipoClienteId").SelectOptionAsync("2");
await admin.GetByRole(AriaRole.Button, new() { Name = "Aplicar descuento" }).ClickAsync();
await Ver(admin, "Descuento (10 %) Bs 1.20");
await Ver(admin, "Total Bs 10.80");
await admin.GetByLabel("Monto recibido en Bs").FillAsync("20");
await admin.GetByRole(AriaRole.Button, new() { Name = "Calcular cambio en efectivo" }).ClickAsync();
await Ver(admin, "Cambio a entregar Bs 9.20");
await Captura(admin, "21-venta-con-descuento");
await admin.GetByRole(AriaRole.Button, new() { Name = "Registrar venta" }).ClickAsync();
await Ver(admin, "Total Bs 10.80");
var ventaPromo = admin.Url;
Aprobado("CP-14 · La promo aplica 10 % y calcula el cambio sobre el total con descuento");

await admin.GotoAsync("/Ventas/Nueva");
await admin.Locator("#ClienteId").SelectOptionAsync(new SelectOptionValue { Label = "Ana Rojas" });
await Añadir(admin, "Cuaderno", "1");
await admin.Locator("#TipoClienteId").SelectOptionAsync("3");
await admin.GetByRole(AriaRole.Button, new() { Name = "Aplicar descuento" }).ClickAsync();
await Ver(admin, "Total Bs 0.00");
await admin.GetByRole(AriaRole.Button, new() { Name = "Registrar venta" }).ClickAsync();
await Ver(admin, "Pago Sin cargo");
await Captura(admin, "22-venta-de-cortesia");
await admin.GotoAsync("/Catalogo");
await Assertions.Expect(admin.GetByRole(AriaRole.Row).Filter(new() { HasText = "Cuaderno" })
    .GetByRole(AriaRole.Cell, new() { Name = "21", Exact = true })).ToBeVisibleAsync();
Aprobado("CP-15 · La cortesía registra una salida sin cobro y descuenta el stock");

await admin.GotoAsync("/TiposCliente");
var nuevoTipo = admin.GetByRole(AriaRole.Form, new() { Name = "Nuevo tipo" });
await nuevoTipo.GetByLabel("Nombre").FillAsync("Mayorista");
await nuevoTipo.GetByLabel("Descuento (%)").FillAsync("15");
await nuevoTipo.GetByRole(AriaRole.Button, new() { Name = "Crear tipo" }).ClickAsync();
await Ver(admin, "Tipo de cliente guardado.");
var editarPromo = admin.GetByRole(AriaRole.Form, new() { Name = "Editar Promo 10 %" });
await editarPromo.GetByLabel("Nombre").FillAsync("Promo 12 %");
await editarPromo.GetByLabel("Descuento (%)").FillAsync("12");
await editarPromo.GetByRole(AriaRole.Button, new() { Name = "Guardar" }).ClickAsync();
await Ver(admin, "Tipo de cliente guardado.");
await Captura(admin, "23-configuracion-tipos-de-cliente");
await admin.GotoAsync(ventaPromo);
await Ver(admin, "Descuento (10 %) Bs 1.20");
respuesta = await vendedor.GotoAsync("/TiposCliente");
if (respuesta?.Status != 403) throw new Exception("Solo el administrador debe configurar descuentos.");
Aprobado("CP-16 · El administrador configura tipos y los descuentos de ventas anteriores se conservan");

var reporte = await navegador.NewPageAsync();
resultados.Sort(StringComparer.Ordinal);
var filas = string.Join("", resultados.Select(r => $"<li>{WebUtility.HtmlEncode(r)}</li>"));
await reporte.SetContentAsync($"""
    <!doctype html><html lang="es"><meta charset="utf-8"><title>Resultados de pruebas</title>
    <body style="font:18px/1.75 system-ui;color:#192938;background:#f4f7fa;padding:32px">
    <h1>Pruebas automatizadas del sistema de ventas</h1>
    <p>{resultados.Count} casos aprobados en Chromium · {DateTimeOffset.Now:dd/MM/yyyy HH:mm zzz}</p>
    <ol>{filas}</ol></body></html>
    """);
await Captura(reporte, "16-resultados-de-pruebas");
await File.WriteAllLinesAsync(Path.Combine(carpeta, "resultados.txt"), resultados);
Console.WriteLine($"{resultados.Count} de {resultados.Count} casos aprobados.");
return 0;
