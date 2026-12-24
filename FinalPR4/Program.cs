using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ventas.Data;
using Ventas.Models;
using Ventas.Services;

var builder = WebApplication.CreateBuilder(args);
var directorio = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(directorio);
var archivo = builder.Configuration["ArchivoSqlite"] ?? Path.Combine(directorio, "ventas.db");
var conexion = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
{
    DataSource = archivo,
    ForeignKeys = true
}.ToString();

builder.Services.AddDbContext<VentasDb>(options => options.UseSqlite(conexion));
builder.Services.AddScoped<VentaRepository>();
builder.Services.AddScoped<VentaService>();
builder.Services.AddSingleton<FormaDePago, Efectivo>();
builder.Services.AddSingleton<FormaDePago>(new PagoExacto("QR"));
builder.Services.AddSingleton<FormaDePago>(new PagoExacto("Tarjeta"));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Cuenta/Entrar";
        options.AccessDeniedPath = "/Cuenta/SinPermiso";
        options.Cookie.Name = "Ventas.Sesion";
    });
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VentasDb>();
    await db.Database.EnsureCreatedAsync();
    await EsquemaDescuentos.Preparar(db);
    await EsquemaCatalogo.Preparar(db);
}

// Los campos HTML de tipo number usan punto decimal en el valor enviado.
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("en-US").AddSupportedCultures("en-US").AddSupportedUICultures("en-US"));
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Ventas}/{action=Index}/{id?}");
app.Run();
