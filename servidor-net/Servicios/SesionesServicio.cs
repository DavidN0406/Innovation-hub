using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using InnovationHub.Datos;
using InnovationHub.Modelos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InnovationHub.Servicios;

public sealed class FirmaSesion(string secreto)
{
    public const string Cookie = "innovation.sid";
    public static readonly TimeSpan Duracion = TimeSpan.FromHours(8);
    private readonly byte[] _clave = Encoding.UTF8.GetBytes(secreto);

    public string Firmar(string id) =>
        id + "." + Convert.ToHexString(HMACSHA256.HashData(_clave, Encoding.ASCII.GetBytes(id)));

    public string? Verificar(string? token)
    {
        if (token is not { Length: 129 } || token[64] != '.' || !token[..64].All(Uri.IsHexDigit))
            return null;
        var id = token[..64];
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(token), Encoding.ASCII.GetBytes(Firmar(id)))
            ? id : null;
    }

    public static string Huella(string id) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(id)));
}

public sealed class SesionesServicio(HubContext db, FirmaSesion firma)
{
    public async Task<string> Crear(string usuario, string? anterior, CancellationToken ct)
    {
        var ahora = DateTime.UtcNow;
        await db.Sesiones.Where(s => s.Expira <= ahora).ExecuteDeleteAsync(ct);

        var previo = firma.Verificar(anterior);
        if (previo is not null && await db.Sesiones.FindAsync([FirmaSesion.Huella(previo)], ct) is { } sesionAnterior)
            db.Sesiones.Remove(sesionAnterior);

        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.Sesiones.Add(new Sesion { Id = FirmaSesion.Huella(id), UsuarioId = usuario, Expira = ahora + FirmaSesion.Duracion });
        await db.SaveChangesAsync(ct);

        return firma.Firmar(id);
    }

    public async Task<string?> Identidad(string? token, CancellationToken ct)
    {
        var id = firma.Verificar(token);
        if (id is null) return null;
        var huella = FirmaSesion.Huella(id);
        var ahora = DateTime.UtcNow;
        return await db.Sesiones.Where(s => s.Id == huella && s.Expira > ahora && s.Usuario.Activo)
            .Select(s => s.UsuarioId).SingleOrDefaultAsync(ct);
    }

    public async Task Cerrar(string? token, CancellationToken ct)
    {
        var id = firma.Verificar(token);
        if (id is null) return;
        var huella = FirmaSesion.Huella(id);
        await db.Sesiones.Where(s => s.Id == huella).ExecuteDeleteAsync(ct);
    }
}

public sealed class AutenticacionCookie(IOptionsMonitor<AuthenticationSchemeOptions> opciones, ILoggerFactory logger,
    UrlEncoder encoder, SesionesServicio sesiones) : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var actor = await sesiones.Identidad(Request.Cookies[FirmaSesion.Cookie], Context.RequestAborted);
        if (actor is null) return AuthenticateResult.NoResult();
        var identidad = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, actor)], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidad), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var error = ErrorApi.SinSesion();
        Response.StatusCode = error.Estado;
        return Response.WriteAsJsonAsync(error.Respuesta, Context.RequestAborted);
    }
}
