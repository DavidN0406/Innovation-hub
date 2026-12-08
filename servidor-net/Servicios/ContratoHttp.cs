using InnovationHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Servicios;

public sealed class ErrorApi(int estado, string codigo, string mensaje,
    IReadOnlyDictionary<string, string>? campos = null) : Exception(mensaje)
{
    public int Estado { get; } = estado;
    public RespuestaErrorDto Respuesta { get; } = new(new(codigo, mensaje, campos ?? new Dictionary<string, string>()));

    public static ErrorApi Validacion(string mensaje, string? campo = null, string? detalle = null) =>
        new(400, "VALIDATION_ERROR", mensaje, campo is null ? null : new Dictionary<string, string> { [campo] = detalle ?? mensaje });
    public static ErrorApi Campo(string campo, string detalle) => Validacion("Revise los campos indicados.", campo, detalle);
    public static ErrorApi SinSesion() => new(401, "UNAUTHENTICATED", "Inicie sesion para continuar.");
    public static ErrorApi Prohibido(string mensaje) => new(403, "FORBIDDEN", mensaje);
    public static ErrorApi NoEncontrado(string mensaje) => new(404, "NOT_FOUND", mensaje);
    public static ErrorApi Conflicto(string mensaje) => new(409, "CONFLICT", mensaje);
    public static ErrorApi JsonInvalido() => new(400, "INVALID_JSON", "El cuerpo debe ser JSON valido.");
}

public static class Validacion
{
    public static string Texto(string? valor, string campo, int minimo = 1, int maximo = 200)
    {
        var texto = valor?.Trim();
        if (texto is null || texto.Length < minimo || texto.Length > maximo)
            throw ErrorApi.Campo(campo, $"Escriba entre {minimo} y {maximo} caracteres.");
        return texto;
    }

    public static string Opcion(string? valor, string campo, params string[] opciones)
    {
        if (valor is null || !opciones.Contains(valor, StringComparer.Ordinal))
            throw ErrorApi.Campo(campo, "Seleccione un valor permitido.");
        return valor;
    }

    public static string[] Lista(string[]? valores, string campo, int minimo, int maximo = 30, int longitud = 100)
    {
        if (valores is null || valores.Length < minimo || valores.Length > maximo)
            throw ErrorApi.Campo(campo, $"Use entre {minimo} y {maximo} elementos.");
        var limpios = valores.Select(v => Texto(v, campo, 1, longitud)).ToArray();
        if (limpios.Distinct(StringComparer.Ordinal).Count() != limpios.Length)
            throw ErrorApi.Campo(campo, "No repita elementos.");
        return limpios;
    }

    public static string? Busqueda(string? valor, string campo, int maximo = 200) =>
        string.IsNullOrEmpty(valor) ? null : Texto(valor, campo, 1, maximo).ToUpperInvariant();
}

public sealed class Filtros
{
    private readonly IQueryCollection _consulta;
    public int Page { get; }
    public int Size { get; }

    public Filtros(IQueryCollection consulta, params string[] permitidos)
    {
        _consulta = consulta;
        var desconocidos = consulta.Keys.Except(permitidos.Append("page").Append("size"), StringComparer.Ordinal);
        var errores = desconocidos.ToDictionary(k => k, _ => "Campo no editable o desconocido.");
        if (errores.Count > 0)
            throw new ErrorApi(400, "VALIDATION_ERROR", "Hay campos no permitidos.", errores);
        Page = Entero("page", 1, 1_000_000);
        Size = Entero("size", 10, 100);
    }

    public string? this[string campo]
    {
        get
        {
            if (!_consulta.TryGetValue(campo, out var valor)) return null;
            if (valor.Count != 1) throw ErrorApi.Campo(campo, "Use un solo valor.");
            return valor[0];
        }
    }

    private int Entero(string campo, int defecto, int maximo)
    {
        var valor = this[campo];
        if (valor is null) return defecto;
        if (valor.Length == 0 || valor[0] == '0' || !valor.All(char.IsAsciiDigit) ||
            !int.TryParse(valor, out var numero) || numero > maximo)
            throw ErrorApi.Validacion("Paginacion invalida.", campo, $"Indique un entero entre 1 y {maximo}.");
        return numero;
    }

    public async Task<PaginaDto<T>> Paginar<T>(IQueryable<T> consulta, CancellationToken ct)
    {
        var total = await consulta.CountAsync(ct);
        var items = await consulta.Skip((Page - 1) * Size).Take(Size).ToListAsync(ct);
        return new(items, total, Page, Size, Math.Max(1, (int)Math.Ceiling(total / (double)Size)));
    }
}
