using InnovationHub.Datos;
using InnovationHub.Dtos;
using InnovationHub.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Servicios;

public sealed class UsuariosServicio(HubContext db)
{
    private static IQueryable<PerfilDto> Perfiles(IQueryable<Usuario> consulta, string? actor) => consulta
        .Select(u => new PerfilDto(u.Id, u.Nombre, u.PrimerApellido, u.SegundoApellido, u.TipoMiembro,
            u.TipoMiembro, u.Carrera, u.Descripcion, u.Disponible,
            u.Competencias.OrderBy(c => c.Orden).Select(c => c.CompetenciaId).ToArray(),
            u.Intereses, u.Portafolio, u.FechaModificacion, u.Id == actor ? u.Correo : null));

    public async Task<PerfilDto> Consultar(string id, string actor, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        return await Perfiles(db.Usuarios.Where(u => u.Id == id && u.Activo), actor).SingleOrDefaultAsync(ct)
            ?? throw ErrorApi.NoEncontrado("Usuario no encontrado.");
    }

    public Task<PaginaDto<PerfilDto>> Listar(IQueryCollection query, CancellationToken ct)
    {
        var filtros = new Filtros(query, "q", "skill", "career", "available", "sort");
        var perfiles = db.Usuarios.Where(u => u.Activo);
        var nombre = Validacion.Busqueda(filtros["q"], "q");
        var carrera = Validacion.Busqueda(filtros["career"], "career", 150);
        if (nombre is not null) perfiles = perfiles.Where(u => u.Nombre.ToUpper().Contains(nombre));
        if (carrera is not null) perfiles = perfiles.Where(u => u.Carrera.ToUpper().Contains(carrera));
        if (filtros["skill"] is { } valor)
        {
            var competencia = Validacion.Texto(valor, "skill", 1, 100);
            perfiles = perfiles.Where(u => db.UsuarioCompetencias.Any(c => c.UsuarioId == u.Id && c.CompetenciaId == competencia));
        }
        if (filtros["available"] is { } disponibilidad)
        {
            var disponible = Validacion.Opcion(disponibilidad, "available", "true", "false") == "true";
            perfiles = perfiles.Where(u => u.Disponible == disponible);
        }
        var orden = Validacion.Opcion(filtros["sort"] ?? "nombre-asc", "sort", "nombre-asc", "nombre-desc");
        var ordenados = orden == "nombre-desc" ? perfiles.OrderByDescending(u => u.Nombre) : perfiles.OrderBy(u => u.Nombre);
        return filtros.Paginar(Perfiles(ordenados.ThenBy(u => u.Id), null), ct);
    }
}
