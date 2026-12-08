using System.Text.Json.Serialization;

namespace InnovationHub.Dtos;

public record ErrorDto(string Code, string Message, IReadOnlyDictionary<string, string> Fields);
public record RespuestaErrorDto(ErrorDto Error);
public record PaginaDto<T>(IReadOnlyList<T> Items, int Total, int Page, int Size, int TotalPages);
public record EstadoApiDto(string Estado);
public record RegistroDto(string? Nombre, string? PrimerApellido, string? SegundoApellido, string? Correo,
    string? Contrasena, string? ConfirmacionContrasena, string? TipoMiembro, string? Carrera, bool? AceptaTerminos);
public record AccesoDto(string? Correo, string? Contrasena);
public record PerfilDto(string Id, string Nombre, string PrimerApellido, string SegundoApellido, string TipoMiembro,
    string Rol, string Carrera, string Descripcion, bool Disponible, string[] Competencias, string[] Intereses,
    string Portafolio, DateTime FechaModificacion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Correo);
public record CatalogoDto(string Id, string Nombre, string? Categoria);

public record FormularioIniciativaDto(string? Titulo, string? Tipo, string? Resumen, string? Descripcion,
    string? Problema, string? Beneficiarios, string? Categoria, string[]? Competencias, int? ParticipantesEstimados,
    string? Visibilidad, string[]? Etiquetas);
public record PermisosDto(bool PuedeEditar, bool PuedeArchivar, bool PuedeSolicitar, bool PuedeVerEquipo,
    bool PuedeConvertir, bool FaltaMiembroParaConvertir);
public record MiembroDto(string UsuarioId, string Nombre, string Rol, DateTime FechaIncorporacion);
public record MiembroEquipoDto(string UsuarioId, string Nombre, string Carrera, string[] Competencias, string Rol,
    DateTime FechaIncorporacion);
public record EquipoDto(ReferenciaIniciativaDto Iniciativa, MiembroEquipoDto[] Miembros, bool PuedeRetirar);
public record ArchivoDto(string Accion, string Id);
public record ReferenciaIniciativaDto(string Id, string Titulo, string Estado, string PropietarioId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Tipo = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Resumen = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Categoria = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Competencias = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Visibilidad = null);

[JsonDerivedType(typeof(DetalleIniciativaDto))]
public record ResumenIniciativaDto(string Id, string Titulo, string Tipo, string Resumen, string Categoria,
    string[] Competencias, string Estado, string PropietarioId, string Visibilidad, bool AccesoCompleto,
    PermisosDto Permisos);

public record DetalleIniciativaDto(string Id, string Titulo, string Tipo, string Resumen, string Categoria,
    string[] Competencias, string Estado, string PropietarioId, string Visibilidad, bool AccesoCompleto,
    PermisosDto Permisos, string Descripcion, string Problema, string Beneficiarios, int ParticipantesEstimados,
    string[] Etiquetas, string Autor, MiembroDto[] Equipo, int IntegrantesActuales, int EspaciosDisponibles,
    DateOnly FechaPublicacion, DateTime FechaCreacion, DateTime FechaModificacion)
    : ResumenIniciativaDto(Id, Titulo, Tipo, Resumen, Categoria, Competencias, Estado, PropietarioId,
        Visibilidad, AccesoCompleto, Permisos);

public record FormularioSolicitudDto(string? Mensaje, string[]? Competencias, string? Disponibilidad, string? RolSolicitado);
public record DecisionSolicitudDto(string? Estado, string? Respuesta);
public record SolicitudDto(string Id, string IniciativaId, ReferenciaIniciativaDto Iniciativa, string SolicitanteId,
    string SolicitanteNombre, string Mensaje, string[] Competencias, string Disponibilidad, string RolSolicitado,
    string Estado, DateTime FechaCreacion, DateTime? FechaDecision, string Respuesta);
