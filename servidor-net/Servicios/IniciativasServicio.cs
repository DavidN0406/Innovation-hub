using InnovationHub.Datos;
using InnovationHub.Dtos;
using InnovationHub.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Servicios;

public sealed class IniciativasServicio(HubContext db, CatalogosServicio catalogos)
{
    private record VistaIniciativa(ReferenciaIniciativaDto Referencia, string Descripcion, string Problema,
        string Beneficiarios, int Capacidad, string[] Etiquetas, string Autor, MiembroDto[] Equipo,
        DateTime FechaCreacion, DateTime FechaModificacion);

    private static IQueryable<VistaIniciativa> Proyectar(IQueryable<Iniciativa> consulta) => consulta.Select(i => new VistaIniciativa(
        new ReferenciaIniciativaDto(i.Id, i.Titulo, i.Estado, i.PropietarioId, i.Tipo, i.Resumen, i.CategoriaId,
            i.Competencias.OrderBy(c => c.Orden).Select(c => c.CompetenciaId).ToArray(), i.Visibilidad),
        i.Descripcion, i.Problema, i.Beneficiarios, i.ParticipantesEstimados,
        i.Etiquetas.OrderBy(e => e.Orden).Select(e => e.Texto).ToArray(), i.Propietario.Nombre,
        i.Equipo.OrderBy(m => m.FechaIncorporacion).ThenBy(m => m.UsuarioId)
            .Select(m => new MiembroDto(m.UsuarioId, m.Usuario.Nombre, m.Rol, m.FechaIncorporacion)).ToArray(),
        i.FechaCreacion, i.FechaModificacion));

    public async Task<PaginaDto<ResumenIniciativaDto>> Listar(IQueryCollection query, string? actor, CancellationToken ct)
    {
        var filtros = new Filtros(query, "q", "type", "category", "skill", "status", "owner", "visibility", "spaces", "scope", "sort");
        var scope = filtros["scope"];
        if (scope is not null)
        {
            Validacion.Opcion(scope, "scope", "accessible", "owned");
            if (actor is null) throw ErrorApi.SinSesion();
        }
        var consulta = scope == "owned" ? db.Iniciativas.Where(i => i.PropietarioId == actor)
            : AccesoIniciativas.Visibles(db.Iniciativas, actor);

        if (filtros["type"] is { } tipo)
        {
            Validacion.Opcion(tipo, "type", AccesoIniciativas.Tipos);
            consulta = consulta.Where(i => i.Tipo == tipo);
        }
        if (filtros["status"] is { } estado)
        {
            Validacion.Opcion(estado, "status", AccesoIniciativas.Estados);
            consulta = consulta.Where(i => i.Estado == estado);
        }
        if (filtros["visibility"] is { } visibilidad)
        {
            Validacion.Opcion(visibilidad, "visibility", AccesoIniciativas.Visibilidades);
            consulta = consulta.Where(i => i.Visibilidad == visibilidad);
        }
        if (filtros["category"] is { } categoria)
        {
            var valor = Validacion.Texto(categoria, "category", 1, 100);
            consulta = consulta.Where(i => i.CategoriaId == valor);
        }
        if (filtros["skill"] is { } competencia)
        {
            var valor = Validacion.Texto(competencia, "skill", 1, 100);
            consulta = consulta.Where(i => i.Competencias.Any(c => c.CompetenciaId == valor));
        }
        if (filtros["owner"] is { } propietario)
        {
            var valor = Validacion.Texto(propietario, "owner", 1, 100);
            consulta = consulta.Where(i => i.PropietarioId == valor);
        }
        var busqueda = Validacion.Busqueda(filtros["q"], "q");
        if (busqueda is not null)
            consulta = consulta.Where(i => i.Titulo.ToUpper().Contains(busqueda) || i.Resumen.ToUpper().Contains(busqueda) ||
                i.Etiquetas.Any(e => e.Texto.ToUpper().Contains(busqueda)));
        if (filtros["spaces"] is { } cupos)
        {
            var hay = Validacion.Opcion(cupos, "spaces", "true", "false") == "true";
            consulta = consulta.Where(i => (i.ParticipantesEstimados > i.Equipo.Count) == hay);
        }

        var orden = Validacion.Opcion(filtros["sort"] ?? "id-asc", "sort", "id-asc", "titulo-asc", "titulo-desc", "fecha-asc", "fecha-desc");
        var ordenadas = orden switch
        {
            "titulo-asc" => consulta.OrderBy(i => i.Titulo).ThenBy(i => i.Id),
            "titulo-desc" => consulta.OrderByDescending(i => i.Titulo).ThenBy(i => i.Id),
            "fecha-asc" => consulta.OrderBy(i => i.FechaCreacion).ThenBy(i => i.Id),
            "fecha-desc" => consulta.OrderByDescending(i => i.FechaCreacion).ThenBy(i => i.Id),
            _ => consulta.OrderBy(i => i.Id)
        };

        var pagina = await filtros.Paginar(Proyectar(ordenadas.AsNoTracking().AsSplitQuery()), ct);
        return new(pagina.Items.Select(i => Presentar(i, actor)).ToArray(), pagina.Total, pagina.Page, pagina.Size, pagina.TotalPages);
    }

    public async Task<ResumenIniciativaDto> Consultar(string id, string? actor, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        var consulta = AccesoIniciativas.Visibles(db.Iniciativas.Where(i => i.Id == id), actor);
        var iniciativa = await Proyectar(consulta.AsNoTracking().AsSingleQuery()).SingleOrDefaultAsync(ct)
            ?? throw ErrorApi.NoEncontrado("La iniciativa no existe o no esta disponible.");
        return Presentar(iniciativa, actor);
    }

    private static ResumenIniciativaDto Presentar(VistaIniciativa vista, string? actor)
    {
        var i = vista.Referencia;
        var propia = i.PropietarioId == actor;
        var miembro = vista.Equipo.Any(m => m.UsuarioId == actor);
        var otroMiembro = vista.Equipo.Any(m => m.UsuarioId != i.PropietarioId);
        var accesoCompleto = !AccesoIniciativas.RestringeDetalle(i.Visibilidad!, propia, miembro);
        var abierta = !AccesoIniciativas.Cerrada(i.Estado);
        var editable = propia && i.Estado != "Archivada";
        var permisos = new PermisosDto(editable, editable,
            actor is not null && !propia && !miembro && abierta && i.Estado != "Borrador",
            accesoCompleto, propia && otroMiembro && abierta, propia && !otroMiembro && abierta);

        if (!accesoCompleto)
            return new(i.Id, i.Titulo, i.Tipo!, i.Resumen!, i.Categoria!, i.Competencias!, i.Estado, i.PropietarioId,
                i.Visibilidad!, false, permisos);

        return new DetalleIniciativaDto(i.Id, i.Titulo, i.Tipo!, i.Resumen!, i.Categoria!, i.Competencias!, i.Estado,
            i.PropietarioId, i.Visibilidad!, true, permisos, vista.Descripcion, vista.Problema, vista.Beneficiarios,
            vista.Capacidad, vista.Etiquetas, vista.Autor,
            vista.Equipo.OrderByDescending(m => m.UsuarioId == i.PropietarioId).ToArray(), vista.Equipo.Length,
            Math.Max(0, vista.Capacidad - vista.Equipo.Length), DateOnly.FromDateTime(vista.FechaCreacion),
            vista.FechaCreacion, vista.FechaModificacion);
    }

    public async Task<ResumenIniciativaDto> Crear(FormularioIniciativaDto entrada, string actor, CancellationToken ct)
    {
        var iniciativa = await ValidarFormulario(entrada, actor, ct);
        iniciativa.Equipo.Add(new MiembroEquipo { IniciativaId = iniciativa.Id, UsuarioId = actor, Rol = "Propietario" });
        db.Iniciativas.Add(iniciativa);
        await db.SaveChangesAsync(ct);
        return await Consultar(iniciativa.Id, actor, ct);
    }

    public async Task<ResumenIniciativaDto> Editar(string id, FormularioIniciativaDto entrada, string actor, CancellationToken ct)
    {
        var cambios = await ValidarFormulario(entrada, actor, ct);
        var iniciativa = await BuscarExistente(id, ct);
        AccesoIniciativas.ExigirPropietario(iniciativa, actor);
        if (iniciativa.Estado == "Archivada") throw ErrorApi.Conflicto("La iniciativa ya esta archivada.");
        if (cambios.ParticipantesEstimados < await db.MiembrosEquipo.CountAsync(m => m.IniciativaId == iniciativa.Id, ct))
            throw ErrorApi.Conflicto("No puede reducir los cupos por debajo del equipo actual.");

        iniciativa.Titulo = cambios.Titulo;
        iniciativa.Tipo = cambios.Tipo;
        iniciativa.Resumen = cambios.Resumen;
        iniciativa.Descripcion = cambios.Descripcion;
        iniciativa.Problema = cambios.Problema;
        iniciativa.Beneficiarios = cambios.Beneficiarios;
        iniciativa.CategoriaId = cambios.CategoriaId;
        iniciativa.Visibilidad = cambios.Visibilidad;
        iniciativa.ParticipantesEstimados = cambios.ParticipantesEstimados;
        iniciativa.FechaModificacion = DateTime.UtcNow;
        iniciativa.Version = Guid.NewGuid();

        await db.Entry(iniciativa).Collection(i => i.Competencias).LoadAsync(ct);
        var nuevasCompetencias = cambios.Competencias.Select(c => c.CompetenciaId).ToArray();
        db.IniciativaCompetencias.RemoveRange(iniciativa.Competencias.Where(c => !nuevasCompetencias.Contains(c.CompetenciaId)).ToArray());
        for (var orden = 0; orden < nuevasCompetencias.Length; orden++)
        {
            var nombre = nuevasCompetencias[orden];
            var existente = iniciativa.Competencias.SingleOrDefault(c => c.CompetenciaId == nombre);
            if (existente is null) iniciativa.Competencias.Add(new() { IniciativaId = iniciativa.Id, CompetenciaId = nombre, Orden = orden });
            else existente.Orden = orden;
        }

        await db.Entry(iniciativa).Collection(i => i.Etiquetas).LoadAsync(ct);
        var nuevasEtiquetas = cambios.Etiquetas.Select(e => e.Texto).ToArray();
        db.EtiquetasIniciativa.RemoveRange(iniciativa.Etiquetas.Where(e => !nuevasEtiquetas.Contains(e.Texto)).ToArray());
        for (var orden = 0; orden < nuevasEtiquetas.Length; orden++)
        {
            var texto = nuevasEtiquetas[orden];
            var existente = iniciativa.Etiquetas.SingleOrDefault(e => e.Texto == texto);
            if (existente is null) iniciativa.Etiquetas.Add(new() { IniciativaId = iniciativa.Id, Texto = texto, Orden = orden });
            else existente.Orden = orden;
        }

        await db.SaveChangesAsync(ct);
        return await Consultar(iniciativa.Id, actor, ct);
    }

    public async Task<ArchivoDto?> EliminarOArchivar(string id, string actor, bool forzar, CancellationToken ct)
    {
        var iniciativa = await BuscarExistente(id, ct);
        AccesoIniciativas.ExigirPropietario(iniciativa, actor);
        if (iniciativa.Estado == "Archivada") throw ErrorApi.Conflicto("La iniciativa ya esta archivada.");
        var conservar = forzar || iniciativa.Estado == "Convertida" ||
            await db.Solicitudes.AnyAsync(s => s.IniciativaId == iniciativa.Id, ct) ||
            await db.MiembrosEquipo.AnyAsync(m => m.IniciativaId == iniciativa.Id && m.UsuarioId != actor, ct) ||
            await db.RetirosEquipo.AnyAsync(r => r.IniciativaId == iniciativa.Id, ct);

        if (conservar)
        {
            iniciativa.Estado = "Archivada";
            iniciativa.FechaModificacion = DateTime.UtcNow;
            iniciativa.Version = Guid.NewGuid();
        }
        else db.Iniciativas.Remove(iniciativa);
        await db.SaveChangesAsync(ct);
        return conservar ? new("archivada", iniciativa.Id) : null;
    }

    public async Task<EquipoDto> ConsultarEquipo(string id, string actor, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        var iniciativa = await db.Iniciativas.Where(i => i.Id == id).Select(i => new
        {
            Referencia = new ReferenciaIniciativaDto(i.Id, i.Titulo, i.Estado, i.PropietarioId, i.Tipo, i.Resumen, i.CategoriaId,
                i.Competencias.OrderBy(c => c.Orden).Select(c => c.CompetenciaId).ToArray(), i.Visibilidad),
            Miembro = i.Equipo.Any(m => m.UsuarioId == actor)
        }).SingleOrDefaultAsync(ct) ?? throw ErrorApi.NoEncontrado("Iniciativa no encontrada.");
        var referencia = iniciativa.Referencia;
        var propietario = referencia.PropietarioId == actor;
        var visible = propietario || referencia.Estado != "Borrador" &&
            (iniciativa.Miembro || referencia.Estado != "Archivada" && referencia.Visibilidad != "privada");
        if (!visible || AccesoIniciativas.RestringeDetalle(referencia.Visibilidad!, propietario, iniciativa.Miembro))
            throw ErrorApi.Prohibido("No tiene acceso al equipo de esta iniciativa.");

        var miembros = await db.MiembrosEquipo.Where(m => m.IniciativaId == id)
            .OrderByDescending(m => m.UsuarioId == referencia.PropietarioId).ThenBy(m => m.FechaIncorporacion).ThenBy(m => m.UsuarioId)
            .Select(m => new MiembroEquipoDto(m.UsuarioId, m.Usuario.Nombre, m.Usuario.Carrera,
                m.Usuario.Competencias.OrderBy(c => c.Orden).Select(c => c.CompetenciaId).ToArray(),
                m.Rol, m.FechaIncorporacion)).ToArrayAsync(ct);
        return new(referencia, miembros, propietario);
    }

    public async Task RetirarMiembro(string id, string usuarioId, string actor, CancellationToken ct)
    {
        usuarioId = Validacion.Texto(usuarioId, "usuarioId");
        var iniciativa = await BuscarExistente(id, ct);
        AccesoIniciativas.ExigirPropietario(iniciativa, actor);
        if (usuarioId == actor) throw ErrorApi.Conflicto("El propietario no puede retirarse del equipo.");
        var miembro = await db.MiembrosEquipo.FindAsync([iniciativa.Id, usuarioId], ct)
            ?? throw ErrorApi.NoEncontrado("Miembro no encontrado.");
        db.MiembrosEquipo.Remove(miembro);
        db.RetirosEquipo.Add(new() { IniciativaId = iniciativa.Id, UsuarioId = usuarioId });
        iniciativa.Version = Guid.NewGuid();
        iniciativa.FechaModificacion = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private async Task<Iniciativa> BuscarExistente(string id, CancellationToken ct) =>
        await db.Iniciativas.FindAsync([Validacion.Texto(id, "id")], ct)
        ?? throw ErrorApi.NoEncontrado("Iniciativa no encontrada.");

    private async Task<Iniciativa> ValidarFormulario(FormularioIniciativaDto datos, string actor, CancellationToken ct)
    {
        var iniciativa = new Iniciativa
        {
            PropietarioId = actor,
            Titulo = Validacion.Texto(datos.Titulo, "titulo", 5, 80),
            Tipo = Validacion.Opcion(datos.Tipo, "tipo", AccesoIniciativas.Tipos),
            Resumen = Validacion.Texto(datos.Resumen, "resumen", 20, 200),
            Descripcion = Validacion.Texto(datos.Descripcion, "descripcion", 30, 1000),
            Problema = Validacion.Texto(datos.Problema, "problema", 15, 500),
            Beneficiarios = Validacion.Texto(datos.Beneficiarios, "beneficiarios", 3, 150),
            CategoriaId = Validacion.Texto(datos.Categoria, "categoria", 1, 100),
            Visibilidad = Validacion.Opcion(datos.Visibilidad, "visibilidad", AccesoIniciativas.Visibilidades)
        };
        var categoria = await db.Categorias.FindAsync([iniciativa.CategoriaId], ct);
        if (categoria?.Id != iniciativa.CategoriaId)
            throw ErrorApi.Validacion("Categoria invalida.", "categoria", "Seleccione una categoria del catalogo.");
        var competencias = await catalogos.ValidarCompetencias(datos.Competencias, 1, ct);
        var etiquetas = Validacion.Lista(datos.Etiquetas, "etiquetas", 0, 5, 20);
        if (datos.ParticipantesEstimados is not (>= 1 and <= 50))
            throw ErrorApi.Validacion("Cantidad de integrantes invalida.", "participantesEstimados", "Indique un entero entre 1 y 50.");

        iniciativa.ParticipantesEstimados = datos.ParticipantesEstimados.Value;
        for (var orden = 0; orden < competencias.Length; orden++)
            iniciativa.Competencias.Add(new() { IniciativaId = iniciativa.Id, CompetenciaId = competencias[orden], Orden = orden });
        for (var orden = 0; orden < etiquetas.Length; orden++)
            iniciativa.Etiquetas.Add(new() { IniciativaId = iniciativa.Id, Texto = etiquetas[orden], Orden = orden });
        return iniciativa;
    }
}
