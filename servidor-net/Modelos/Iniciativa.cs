namespace InnovationHub.Modelos;

public class Iniciativa
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public required string Titulo { get; set; }
    public required string Tipo { get; set; }
    public required string Resumen { get; set; }
    public required string Descripcion { get; set; }
    public required string Problema { get; set; }
    public required string Beneficiarios { get; set; }
    public required string CategoriaId { get; set; }
    public int ParticipantesEstimados { get; set; }
    public required string Visibilidad { get; set; }
    public string Estado { get; set; } = "Publicada";
    public required string PropietarioId { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime FechaModificacion { get; set; } = DateTime.UtcNow;
    public Guid Version { get; set; } = Guid.NewGuid();
    public Usuario Propietario { get; set; } = null!;
    public Categoria Categoria { get; set; } = null!;
    public ICollection<IniciativaCompetencia> Competencias { get; } = [];
    public ICollection<EtiquetaIniciativa> Etiquetas { get; } = [];
    public ICollection<MiembroEquipo> Equipo { get; } = [];
    public ICollection<Solicitud> Solicitudes { get; } = [];
}

public class IniciativaCompetencia
{
    public required string IniciativaId { get; set; }
    public required string CompetenciaId { get; set; }
    public int Orden { get; set; }
    public Competencia Competencia { get; set; } = null!;
}

public class EtiquetaIniciativa
{
    public required string IniciativaId { get; set; }
    public required string Texto { get; set; }
    public int Orden { get; set; }
}

public class MiembroEquipo
{
    public required string IniciativaId { get; set; }
    public required string UsuarioId { get; set; }
    public required string Rol { get; set; }
    public DateTime FechaIncorporacion { get; set; } = DateTime.UtcNow;
    public Usuario Usuario { get; set; } = null!;
}

public class RetiroEquipo
{
    public long Id { get; set; }
    public required string IniciativaId { get; set; }
    public required string UsuarioId { get; set; }
    public DateTime FechaRetiro { get; set; } = DateTime.UtcNow;
    public Iniciativa Iniciativa { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
