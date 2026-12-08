using System.Threading.RateLimiting;
using InnovationHub.Datos;
using InnovationHub.Dtos;
using InnovationHub.Modelos;
using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

if (args is ["--sql-script"])
{
    var opciones = new DbContextOptionsBuilder<HubContext>()
        .UseSqlServer("Server=localhost;Database=InnovationHub;Integrated Security=true").Options;
    await using var db = new HubContext(opciones);
    // SQL Server exige estas opciones de sesión para el índice filtrado de solicitudes pendientes.
    Console.WriteLine("""
        SET ANSI_NULLS ON;
        SET ANSI_PADDING ON;
        SET ANSI_WARNINGS ON;
        SET ARITHABORT ON;
        SET CONCAT_NULL_YIELDS_NULL ON;
        SET QUOTED_IDENTIFIER ON;
        SET NUMERIC_ROUNDABORT OFF;
        SET XACT_ABORT ON;

        BEGIN TRANSACTION;
        GO

        """);
    Console.WriteLine(db.Database.GenerateCreateScript().TrimEnd());
    Console.WriteLine("""

        COMMIT TRANSACTION;
        GO
        """);
    return;
}

var sembrar = args is ["--seed-demo"];
var builder = WebApplication.CreateBuilder(sembrar ? [] : args);
var conexion = builder.Configuration.GetConnectionString("InnovationHub")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:InnovationHub con User Secrets.");
var clave = builder.Configuration["Sesion:Clave"];
if (clave is null || System.Text.Encoding.UTF8.GetByteCount(clave) < 32)
    throw new InvalidOperationException("Configure Sesion:Clave con al menos 32 bytes aleatorios en User Secrets.");
var origen = builder.Configuration["CLIENT_ORIGIN"] ?? "http://localhost:5173";

builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 32 * 1024);
builder.Services.AddDbContext<HubContext>(o => o.UseSqlServer(conexion));
builder.Services.AddSingleton(new FirmaSesion(clave));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<AutenticacionServicio>();
builder.Services.AddScoped<SesionesServicio>();
builder.Services.AddScoped<UsuariosServicio>();
builder.Services.AddScoped<CatalogosServicio>();
builder.Services.AddScoped<IniciativasServicio>();
builder.Services.AddScoped<SolicitudesServicio>();
builder.Services.AddScoped<Demostracion>();
builder.Services.AddAuthentication("Sesion").AddScheme<AuthenticationSchemeOptions, AutenticacionCookie>("Sesion", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origen).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy("autenticacion", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 50, Window = TimeSpan.FromMinutes(15), QueueLimit = 0 }));
    o.OnRejected = async (rechazo, ct) =>
    {
        rechazo.HttpContext.Response.StatusCode = 429;
        var error = new ErrorApi(429, "RATE_LIMIT", "Demasiados intentos. Intente mas tarde.");
        await rechazo.HttpContext.Response.WriteAsJsonAsync(error.Respuesta, ct);
    };
});

var app = builder.Build();
if (sembrar)
{
    if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Use una base de demostración y Development.");
    var claveDemo = app.Configuration["Demo:Contrasena"];
    if (claveDemo is not { Length: >= 8 and <= 128 })
        throw new InvalidOperationException("Configure Demo:Contrasena para las dos cuentas locales.");
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<Demostracion>().Cargar(claveDemo, CancellationToken.None);
    Console.WriteLine("Datos de demostración cargados.");
    return;
}

app.Use(async (contexto, siguiente) =>
{
    try
    {
        contexto.Response.Headers.CacheControl = "no-store";
        if (contexto.Request.Headers.Origin.Count > 0 && contexto.Request.Headers.Origin.ToString() != origen)
            throw new ErrorApi(403, "ORIGIN_FORBIDDEN", "Origen no autorizado.");
        await siguiente(contexto);
    }
    catch (Exception ex) when (!contexto.Response.HasStarted && !contexto.RequestAborted.IsCancellationRequested)
    {
        var error = ex switch
        {
            ErrorApi esperado => esperado,
            BadHttpRequestException { StatusCode: 413 } => new(413, "BODY_TOO_LARGE", "El cuerpo supera el limite permitido."),
            DbUpdateConcurrencyException => ErrorApi.Conflicto("Los datos cambiaron durante la operacion. Consulte e intente de nuevo."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                ErrorApi.Conflicto("Ya existe un registro con esos datos."),
            DbUpdateException { InnerException: SqlException { Number: 547 or 1205 } } or SqlException { Number: 1205 } =>
                ErrorApi.Conflicto("Los datos cambiaron durante la operacion. Consulte e intente de nuevo."),
            _ => new(500, "INTERNAL_ERROR", "No se pudo completar la operacion.")
        };
        if (error.Estado == 500) app.Logger.LogError("Error interno al procesar la solicitud ({Tipo}).", ex.GetType().Name);
        contexto.Response.StatusCode = error.Estado;
        await contexto.Response.WriteAsJsonAsync(error.Respuesta, contexto.RequestAborted);
    }
});
app.UseStatusCodePages(async estado =>
{
    var respuesta = estado.HttpContext.Response;
    if (respuesta.StatusCode is 404 or 405)
    {
        respuesta.StatusCode = 404;
        await respuesta.WriteAsJsonAsync(ErrorApi.NoEncontrado("Ruta no encontrada.").Respuesta);
    }
});
app.UseRouting();
app.UseCors();
app.Use(async (contexto, siguiente) =>
{
    if (contexto.Request.ContentLength > 32 * 1024)
    {
        if (contexto.Request.Protocol == "HTTP/1.1") contexto.Response.Headers.Connection = "close";
        throw new ErrorApi(413, "BODY_TOO_LARGE", "El cuerpo supera el limite permitido.");
    }
    await siguiente(contexto);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/api/health", () => new EstadoApiDto("ok"));
app.MapControllers();
await app.RunAsync();
