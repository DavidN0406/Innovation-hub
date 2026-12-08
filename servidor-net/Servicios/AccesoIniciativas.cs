using InnovationHub.Modelos;

namespace InnovationHub.Servicios;

public static class AccesoIniciativas
{
    public static readonly string[] Tipos = ["Idea", "Necesidad", "Reto"];
    public static readonly string[] Visibilidades = ["publica", "institucional", "restringida", "privada"];
    public static readonly string[] Estados = ["Borrador", "Publicada", "En formación de equipo", "Convertida", "Archivada"];

    public static IQueryable<Iniciativa> Visibles(IQueryable<Iniciativa> consulta, string? actor)
    {
        if (actor is null)
            return consulta.Where(i => i.Estado != "Borrador" && i.Estado != "Archivada" && i.Visibilidad == "publica");

        return consulta.Where(i => i.PropietarioId == actor ||
            i.Estado != "Borrador" && (i.Equipo.Any(m => m.UsuarioId == actor) ||
                i.Estado != "Archivada" && i.Visibilidad != "privada"));
    }

    public static bool RestringeDetalle(string visibilidad, bool propia, bool miembro) =>
        visibilidad == "restringida" && !propia && !miembro;

    public static bool VisibilidadPermiteSolicitud(Iniciativa iniciativa, string actor) =>
        iniciativa.PropietarioId == actor ||
        iniciativa.Estado != "Borrador" && (iniciativa.Equipo.Any(m => m.UsuarioId == actor) ||
            iniciativa.Estado != "Archivada" && iniciativa.Visibilidad != "privada");

    public static bool Cerrada(string estado) => estado is "Archivada" or "Convertida";

    public static void ExigirPropietario(Iniciativa iniciativa, string actor)
    {
        if (iniciativa.PropietarioId != actor)
            throw ErrorApi.Prohibido("Solo el propietario puede realizar esta operacion.");
    }
}
