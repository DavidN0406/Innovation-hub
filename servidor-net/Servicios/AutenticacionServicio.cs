using System.Net.Mail;
using InnovationHub.Datos;
using InnovationHub.Dtos;
using InnovationHub.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Servicios;

public sealed class AutenticacionServicio(HubContext db, UsuariosServicio usuarios, SesionesServicio sesiones,
    IPasswordHasher<Usuario> hash)
{
    private static readonly Usuario CuentaAuxiliar = new()
    {
        Nombre = "", PrimerApellido = "", Correo = "", TipoMiembro = "estudiante", Carrera = ""
    };

    private static readonly Lazy<string> HashAuxiliar = new(() =>
        new PasswordHasher<Usuario>().HashPassword(CuentaAuxiliar, Guid.NewGuid().ToString()));

    public async Task<(PerfilDto Perfil, string Token)> Registrar(RegistroDto datos, string? cookie, CancellationToken ct)
    {
        var usuario = await CrearCuenta(datos, ct);
        return await Iniciar(usuario.Id, cookie, ct);
    }

    public async Task<Usuario> CrearCuenta(RegistroDto datos, CancellationToken ct)
    {
        var correo = Correo(datos.Correo);
        var clave = Contrasena(datos.Contrasena);
        if (clave != datos.ConfirmacionContrasena) throw ErrorApi.Campo("confirmacionContrasena", "Las contrasenas deben coincidir.");
        if (datos.AceptaTerminos is not true)
            throw ErrorApi.Validacion("Debe aceptar los terminos.", "aceptaTerminos", "Aceptacion obligatoria.");
        var usuario = new Usuario
        {
            Nombre = Validacion.Texto(datos.Nombre, "nombre", 1, 100),
            PrimerApellido = Validacion.Texto(datos.PrimerApellido, "primerApellido", 1, 100),
            SegundoApellido = Validacion.Texto(datos.SegundoApellido ?? "", "segundoApellido", 0, 100),
            Correo = correo,
            TipoMiembro = Validacion.Opcion(datos.TipoMiembro, "tipoMiembro", "estudiante", "docente", "administrativo"),
            Carrera = Validacion.Texto(datos.Carrera, "carrera", 1, 150),
            AceptaTerminos = true
        };
        if (await db.Usuarios.AnyAsync(u => u.Correo == correo, ct))
            throw ErrorApi.Conflicto("Ya existe una cuenta con ese correo.");

        usuario.Hash = hash.HashPassword(usuario, clave);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);
        return usuario;
    }

    public async Task<(PerfilDto Perfil, string Token)> Login(AccesoDto datos, string? cookie, CancellationToken ct)
    {
        var correo = Correo(datos.Correo);
        var clave = Contrasena(datos.Contrasena);
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Correo == correo && u.Activo, ct);
        var resultado = hash.VerifyHashedPassword(usuario ?? CuentaAuxiliar, usuario?.Hash ?? HashAuxiliar.Value, clave);
        if (usuario is null || resultado == PasswordVerificationResult.Failed)
            throw new ErrorApi(401, "INVALID_CREDENTIALS", "El correo o la contrasena son incorrectos.");
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.Hash = hash.HashPassword(usuario, clave);
            await db.SaveChangesAsync(ct);
        }
        return await Iniciar(usuario.Id, cookie, ct);
    }

    private async Task<(PerfilDto, string)> Iniciar(string id, string? cookie, CancellationToken ct)
    {
        var perfil = await usuarios.Consultar(id, id, ct);
        return (perfil, await sesiones.Crear(id, cookie, ct));
    }

    private static string Correo(string? valor)
    {
        var correo = Validacion.Texto(valor, "correo", 3, 254).ToLowerInvariant();
        if (!MailAddress.TryCreate(correo, out var direccion) || direccion.Address != correo ||
            !direccion.Host.Contains('.') || correo.Any(char.IsWhiteSpace))
            throw ErrorApi.Campo("correo", "Ingrese un correo valido.");
        return correo;
    }

    private static string Contrasena(string? valor) => valor is { Length: >= 8 and <= 128 }
        ? valor : throw ErrorApi.Campo("contrasena", "Use entre 8 y 128 caracteres.");
}
