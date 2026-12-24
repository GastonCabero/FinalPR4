using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ventas.Data;
using Ventas.Models;

namespace Ventas.Controllers;

public class CuentaController(VentasDb db, IPasswordHasher<Usuario> claves) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Entrar() =>
        await FaltaAdministrador() ? RedirectToAction(nameof(Configurar)) : View();

    [HttpPost]
    public async Task<IActionResult> Entrar(string? nombre, string? clave)
    {
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Nombre == nombre);
        if (usuario == null || string.IsNullOrEmpty(usuario.ClaveHash) || string.IsNullOrEmpty(clave) ||
            claves.VerifyHashedPassword(usuario, usuario.ClaveHash, clave) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
            return View();
        }

        var identidad = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Role, usuario.Rol)
        ], "Cookies");
        await HttpContext.SignInAsync(new ClaimsPrincipal(identidad));
        return RedirectToAction("Index", "Ventas");
    }

    [HttpGet]
    public async Task<IActionResult> Configurar()
    {
        if (!EsLocal()) return NotFound();
        return await FaltaAdministrador() ? View() : RedirectToAction(nameof(Entrar));
    }

    [HttpPost]
    public async Task<IActionResult> Configurar(string? nombre, string? clave)
    {
        if (!EsLocal()) return NotFound();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        if (!await FaltaAdministrador()) return RedirectToAction(nameof(Entrar));
        if (!await CrearUsuario(nombre, clave, "Administrador")) return View();
        await transaccion.CommitAsync();
        return RedirectToAction(nameof(Entrar));
    }

    [Authorize(Roles = "Administrador"), HttpGet]
    public IActionResult NuevoVendedor() => View();

    [Authorize(Roles = "Administrador"), HttpPost]
    public async Task<IActionResult> NuevoVendedor(string? nombre, string? clave)
    {
        if (!await CrearUsuario(nombre, clave, "Vendedor")) return View();
        TempData["Mensaje"] = "Vendedor creado.";
        return RedirectToAction(nameof(NuevoVendedor));
    }

    private bool EsLocal() => HttpContext.Connection.RemoteIpAddress is { } ip &&
        System.Net.IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);

    private async Task<bool> FaltaAdministrador() =>
        !await db.Usuarios.AnyAsync(u => u.Rol == "Administrador" && u.ClaveHash != "");

    private async Task<bool> CrearUsuario(string? nombre, string? clave, string rol)
    {
        nombre = nombre?.Trim();
        if (nombre is not { Length: >= 3 and <= 60 } || clave is not { Length: >= 10 and <= 128 })
        {
            ModelState.AddModelError("", "Escribe un usuario de 3 a 60 caracteres y una contraseña de 10 a 128 caracteres.");
            return false;
        }

        if (await db.Usuarios.AnyAsync(u => u.Nombre == nombre))
        {
            ModelState.AddModelError("", "Ese nombre de usuario ya está registrado.");
            return false;
        }

        var usuario = new Usuario { Nombre = nombre, Rol = rol };
        usuario.ClaveHash = claves.HashPassword(usuario, clave);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return true;
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Entrar));
    }

    public IActionResult SinPermiso()
    {
        Response.StatusCode = 403;
        return View();
    }
}
