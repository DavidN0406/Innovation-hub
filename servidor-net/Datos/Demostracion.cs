using InnovationHub.Dtos;
using InnovationHub.Servicios;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Datos;

public sealed class Demostracion(HubContext db, AutenticacionServicio autenticacion, IniciativasServicio iniciativas,
    SolicitudesServicio solicitudes)
{
    public async Task Cargar(string clave, CancellationToken ct)
    {
        var propietario = await Cuenta("Alicia", "alicia.demo@example.test", clave, ct);
        var solicitante = await Cuenta("Marco", "marco.demo@example.test", clave, ct);
        const string titulo = "Huerta universitaria colaborativa";
        var id = await db.Iniciativas.Where(i => i.PropietarioId == propietario && i.Titulo == titulo)
            .Select(i => i.Id).FirstOrDefaultAsync(ct);
        if (id is null)
        {
            var nueva = await iniciativas.Crear(new(titulo, "Idea",
                "Organizar una huerta comunitaria con un sistema de turnos y seguimiento de cultivos.",
                "El equipo diseñará un registro de tareas y un tablero para coordinar el mantenimiento semanal de la huerta.",
                "La comunidad necesita coordinar los turnos y contar con un registro común de las tareas.",
                "Estudiantes y personal de la universidad", "Sostenibilidad", ["React", "Bases de datos"], 4,
                "publica", ["Huerta", "Comunidad"]), propietario, ct);
            id = nueva.Id;
        }
        if (!await db.Solicitudes.AnyAsync(s => s.IniciativaId == id && s.SolicitanteId == solicitante, ct))
            await solicitudes.Crear(id, new("Puedo apoyar con el tablero de seguimiento.", ["React"],
                "Martes y jueves por la tarde", "Desarrollo"), solicitante, ct);
    }

    private async Task<string> Cuenta(string nombre, string correo, string clave, CancellationToken ct)
    {
        var id = await db.Usuarios.Where(u => u.Correo == correo).Select(u => u.Id).SingleOrDefaultAsync(ct);
        if (id is not null) return id;
        var cuenta = await autenticacion.CrearCuenta(new(nombre, "Demostración", null, correo,
            clave, clave, "estudiante", "Ingeniería del Software", true), ct);
        return cuenta.Id;
    }
}
