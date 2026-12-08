using InnovationHub.Dtos;
using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InnovationHub.Controllers;

[Route("api/auth")]
public sealed class AutenticacionController(AutenticacionServicio autenticacion, UsuariosServicio usuarios,
    SesionesServicio sesiones, IWebHostEnvironment entorno) : ControladorApi
{
    [EnableRateLimiting("autenticacion")]
    [HttpPost("register")]
    public async Task<IActionResult> Registrar(CancellationToken ct)
    {
        var (perfil, token) = await autenticacion.Registrar(await Cuerpo<RegistroDto>(ct), Cookie, ct);
        Response.Cookies.Append(FirmaSesion.Cookie, token, Opciones(conExpiracion: true));
        return StatusCode(201, perfil);
    }

    [EnableRateLimiting("autenticacion")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(CancellationToken ct)
    {
        var (perfil, token) = await autenticacion.Login(await Cuerpo<AccesoDto>(ct), Cookie, ct);
        Response.Cookies.Append(FirmaSesion.Cookie, token, Opciones(conExpiracion: true));
        return Ok(perfil);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Sesion(CancellationToken ct) => Ok(await usuarios.Consultar(Actor, Actor, ct));

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await sesiones.Cerrar(Cookie, ct);
        Response.Cookies.Delete(FirmaSesion.Cookie, Opciones(conExpiracion: false));
        return NoContent();
    }

    private string? Cookie => Request.Cookies[FirmaSesion.Cookie];

    private CookieOptions Opciones(bool conExpiracion) => new()
    {
        HttpOnly = true,
        Secure = !entorno.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        MaxAge = conExpiracion ? FirmaSesion.Duracion : null
    };
}
