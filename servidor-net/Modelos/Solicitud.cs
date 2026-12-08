namespace InnovationHub.Modelos;

public class Solicitud
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public required string IniciativaId { get; set; }
    public required string SolicitanteId { get; set; }
    public required string Mensaje { get; set; }
    public required string Disponibilidad { get; set; }
    public required string RolSolicitado { get; set; }
    public string Estado { get; set; } = "pendiente";
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaDecision { get; set; }
    public string Respuesta { get; set; } = "";
    public Iniciativa Iniciativa { get; set; } = null!;
    public Usuario Solicitante { get; set; } = null!;
    public ICollection<SolicitudCompetencia> Competencias { get; } = [];
}

public class SolicitudCompetencia
{
    public required string SolicitudId { get; set; }
    public required string CompetenciaId { get; set; }
    public int Orden { get; set; }
    public Competencia Competencia { get; set; } = null!;
}
