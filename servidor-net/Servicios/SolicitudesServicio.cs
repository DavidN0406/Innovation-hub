using System.Globalization;
using InnovationHub.Datos;
using InnovationHub.Dtos;
using InnovationHub.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Servicios;

public sealed class SolicitudesServicio(HubContext db, CatalogosServicio catalogos)
{
    private static readonly string[] Decisiones = ["aceptada", "rechazada", "cancelada"];
    private static readonly string[] Estados = ["pendiente", ..Decisiones];

    private record VistaSolicitud(SolicitudDto Datos, bool IniciativaVisible);

    private IQueryable<VistaSolicitud> Proyectar(IQueryable<Solicitud> consulta, string actor)
    {
        var visibles = AccesoIniciativas.Visibles(db.Iniciativas, actor);
        return consulta.Select(s => new VistaSolicitud(new SolicitudDto(s.Id, s.IniciativaId,
            new ReferenciaIniciativaDto(s.IniciativaId, s.Iniciativa.Titulo, s.Iniciativa.Estado, s.Iniciativa.PropietarioId,
                s.Iniciativa.Tipo, s.Iniciativa.Resumen, s.Iniciativa.CategoriaId,
                s.Iniciativa.Competencias.OrderBy(c => c.Orden).Select(c => c.CompetenciaId).ToArray(), s.Iniciativa.Visibilidad),
            s.SolicitanteId, s.Solicitante.Nombre, s.Mensaje,
            s.Competencias.OrderBy(c => c.Orden).Select(c => c.CompetenciaId).ToArray(),
            s.Disponibilidad, s.RolSolicitado, s.Estado, s.FechaCreacion, s.FechaDecision, s.Respuesta),
            visibles.Any(i => i.Id == s.IniciativaId)));
    }

    private static SolicitudDto Presentar(VistaSolicitud vista) => vista.IniciativaVisible ? vista.Datos
        : vista.Datos with
        {
            Iniciativa = new(vista.Datos.IniciativaId, "Iniciativa no disponible", "No disponible", "no-disponible")
        };

    public async Task<PaginaDto<SolicitudDto>> Listar(IQueryCollection query, string actor, CancellationToken ct)
    {
        var filtros = new Filtros(query, "scope", "status", "initiativeId", "skill", "role", "date");
        var scope = Validacion.Opcion(filtros["scope"] ?? "mine", "scope", "mine", "received");
        var consulta = scope == "mine" ? db.Solicitudes.Where(s => s.SolicitanteId == actor)
            : db.Solicitudes.Where(s => s.Iniciativa.PropietarioId == actor);
        if (filtros["status"] is { } estado)
        {
            Validacion.Opcion(estado, "status", Estados);
            consulta = consulta.Where(s => s.Estado == estado);
        }
        if (filtros["initiativeId"] is { } iniciativa)
        {
            var valor = Validacion.Texto(iniciativa, "initiativeId");
            consulta = consulta.Where(s => s.IniciativaId == valor);
        }
        if (filtros["skill"] is { } competencia)
        {
            var valor = Validacion.Texto(competencia, "skill", 1, 100);
            consulta = consulta.Where(s => s.Competencias.Any(c => c.CompetenciaId == valor));
        }
        if (filtros["role"] is { } rol)
        {
            var valor = Validacion.Texto(rol, "role", 1, 100);
            consulta = consulta.Where(s => s.RolSolicitado == valor);
        }
        if (filtros["date"] is { } fecha)
        {
            if (!DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia))
                throw ErrorApi.Validacion("Fecha invalida.");
            var inicio = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var cierre = dia.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            consulta = consulta.Where(s => s.FechaCreacion >= inicio && s.FechaCreacion <= cierre);
        }
        var ordenada = consulta.AsNoTracking().AsSplitQuery().OrderByDescending(s => s.FechaCreacion).ThenBy(s => s.Id);
        var pagina = await filtros.Paginar(Proyectar(ordenada, actor), ct);
        return new(pagina.Items.Select(Presentar).ToArray(), pagina.Total, pagina.Page, pagina.Size, pagina.TotalPages);
    }

    public async Task<SolicitudDto> Consultar(string id, string actor, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        var consulta = db.Solicitudes.AsNoTracking().Where(s => s.Id == id);
        var permiso = await consulta.Select(s => (bool?)(s.SolicitanteId == actor || s.Iniciativa.PropietarioId == actor))
            .SingleOrDefaultAsync(ct) ?? throw ErrorApi.NoEncontrado("Solicitud no encontrada.");
        if (!permiso) throw ErrorApi.Prohibido("No tiene acceso a esta solicitud.");
        return Presentar(await Proyectar(consulta.AsSingleQuery(), actor).SingleAsync(ct));
    }

    public async Task<SolicitudDto> Crear(string id, FormularioSolicitudDto datos, string actor, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        var solicitud = await ValidarFormulario(id, actor, datos, ct);
        var iniciativa = await db.Iniciativas.FindAsync([id], ct)
            ?? throw ErrorApi.NoEncontrado("Iniciativa no encontrada.");
        await db.Entry(iniciativa).Collection(i => i.Equipo).LoadAsync(ct);
        if (!AccesoIniciativas.VisibilidadPermiteSolicitud(iniciativa, actor))
            throw ErrorApi.Prohibido("No tiene acceso a esta iniciativa.");
        if (AccesoIniciativas.Cerrada(iniciativa.Estado) || iniciativa.Estado == "Borrador")
            throw ErrorApi.Conflicto("La iniciativa no recibe solicitudes.");
        if (iniciativa.PropietarioId == actor || iniciativa.Equipo.Any(m => m.UsuarioId == actor))
            throw ErrorApi.Conflicto("Ya pertenece al equipo de esta iniciativa.");
        if (await db.Solicitudes.AnyAsync(s => s.IniciativaId == id && s.SolicitanteId == actor && s.Estado == "pendiente", ct))
            throw ErrorApi.Conflicto("Ya tiene una solicitud pendiente.");

        iniciativa.Version = Guid.NewGuid();
        db.Solicitudes.Add(solicitud);
        await db.SaveChangesAsync(ct);
        return await Consultar(solicitud.Id, actor, ct);
    }

    public async Task<SolicitudDto> Editar(string id, FormularioSolicitudDto datos, string actor, CancellationToken ct)
    {
        var cambios = await ValidarFormulario("", actor, datos, ct);
        var solicitud = await BuscarExistente(id, ct);
        var iniciativa = await CargarIniciativa(solicitud, ct);
        if (solicitud.SolicitanteId != actor)
            throw ErrorApi.Prohibido("Solo puede modificar sus propias solicitudes.");
        if (solicitud.Estado != "pendiente") throw ErrorApi.Conflicto("Solo puede modificar solicitudes pendientes.");

        solicitud.Mensaje = cambios.Mensaje;
        solicitud.Disponibilidad = cambios.Disponibilidad;
        solicitud.RolSolicitado = cambios.RolSolicitado;
        solicitud.Version = Guid.NewGuid();
        iniciativa.Version = Guid.NewGuid();

        await db.Entry(solicitud).Collection(s => s.Competencias).LoadAsync(ct);
        var nuevas = cambios.Competencias.Select(c => c.CompetenciaId).ToArray();
        db.SolicitudCompetencias.RemoveRange(solicitud.Competencias.Where(c => !nuevas.Contains(c.CompetenciaId)).ToArray());
        for (var orden = 0; orden < nuevas.Length; orden++)
        {
            var nombre = nuevas[orden];
            var existente = solicitud.Competencias.SingleOrDefault(c => c.CompetenciaId == nombre);
            if (existente is null) solicitud.Competencias.Add(new() { SolicitudId = solicitud.Id, CompetenciaId = nombre, Orden = orden });
            else existente.Orden = orden;
        }

        await db.SaveChangesAsync(ct);
        return await Consultar(solicitud.Id, actor, ct);
    }

    public async Task<SolicitudDto> Decidir(string id, DecisionSolicitudDto datos, string actor, CancellationToken ct)
    {
        var estado = Validacion.Opcion(datos.Estado, "estado", Decisiones);
        var respuesta = Validacion.Texto(datos.Respuesta ?? "", "respuesta", 0, 2000);
        var solicitud = await BuscarExistente(id, ct);
        var iniciativa = await CargarIniciativa(solicitud, ct);
        var autorizado = estado == "cancelada" ? solicitud.SolicitanteId == actor : iniciativa.PropietarioId == actor;
        if (!autorizado) throw ErrorApi.Prohibido("No tiene permiso para esta decision.");
        if (solicitud.Estado != "pendiente") throw ErrorApi.Conflicto("La solicitud ya fue resuelta.");
        if (estado == "aceptada") await Incorporar(iniciativa, solicitud, ct);

        solicitud.Estado = estado;
        solicitud.Version = Guid.NewGuid();
        solicitud.FechaDecision = DateTime.UtcNow;
        if (estado != "cancelada") solicitud.Respuesta = respuesta;
        iniciativa.Version = Guid.NewGuid();

        await db.SaveChangesAsync(ct);
        return await Consultar(solicitud.Id, actor, ct);
    }

    private async Task Incorporar(Iniciativa iniciativa, Solicitud solicitud, CancellationToken ct)
    {
        if (AccesoIniciativas.Cerrada(iniciativa.Estado) || iniciativa.Estado == "Borrador")
            throw ErrorApi.Conflicto("La iniciativa ya no admite integrantes.");
        await db.Entry(iniciativa).Collection(i => i.Equipo).LoadAsync(ct);
        if (iniciativa.Equipo.Any(m => m.UsuarioId == solicitud.SolicitanteId))
            throw ErrorApi.Conflicto("El usuario ya pertenece al equipo.");
        if (iniciativa.Equipo.Count >= iniciativa.ParticipantesEstimados)
            throw ErrorApi.Conflicto("La iniciativa no tiene espacios disponibles.");
        if (!await db.Usuarios.AnyAsync(u => u.Id == solicitud.SolicitanteId && u.Activo, ct))
            throw ErrorApi.Conflicto("La cuenta solicitante no esta activa.");

        iniciativa.Equipo.Add(new() { IniciativaId = iniciativa.Id, UsuarioId = solicitud.SolicitanteId, Rol = solicitud.RolSolicitado });
        iniciativa.Estado = "En formación de equipo";
        iniciativa.FechaModificacion = DateTime.UtcNow;
    }

    private async Task<Solicitud> BuscarExistente(string id, CancellationToken ct) =>
        await db.Solicitudes.FindAsync([Validacion.Texto(id, "id")], ct)
        ?? throw ErrorApi.NoEncontrado("Solicitud no encontrada.");

    private async Task<Iniciativa> CargarIniciativa(Solicitud solicitud, CancellationToken ct) =>
        await db.Iniciativas.FindAsync([solicitud.IniciativaId], ct)
        ?? throw ErrorApi.NoEncontrado("Iniciativa no encontrada.");

    private async Task<Solicitud> ValidarFormulario(string iniciativa, string actor, FormularioSolicitudDto datos, CancellationToken ct)
    {
        var mensaje = Validacion.Texto(datos.Mensaje, "mensaje", 1, 2000);
        var competencias = await catalogos.ValidarCompetencias(datos.Competencias, 1, ct);
        var solicitud = new Solicitud
        {
            IniciativaId = iniciativa,
            SolicitanteId = actor,
            Mensaje = mensaje,
            Disponibilidad = Validacion.Texto(datos.Disponibilidad, "disponibilidad", 1, 300),
            RolSolicitado = Validacion.Texto(datos.RolSolicitado ?? "Colaborador", "rolSolicitado", 1, 100)
        };
        for (var orden = 0; orden < competencias.Length; orden++)
            solicitud.Competencias.Add(new() { SolicitudId = solicitud.Id, CompetenciaId = competencias[orden], Orden = orden });
        return solicitud;
    }
}
