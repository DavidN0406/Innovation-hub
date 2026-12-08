namespace InnovationHub.Modelos;

public class Usuario
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public required string Nombre { get; set; }
    public required string PrimerApellido { get; set; }
    public string SegundoApellido { get; set; } = "";
    public required string Correo { get; set; }
    public string Hash { get; set; } = "";
    public required string TipoMiembro { get; set; }
    public required string Carrera { get; set; }
    public string Descripcion { get; set; } = "";
    public bool Disponible { get; set; } = true;
    public bool Activo { get; set; } = true;
    public bool AceptaTerminos { get; set; }
    public string[] Intereses { get; set; } = [];
    public string Portafolio { get; set; } = "";
    public DateTime FechaModificacion { get; set; } = DateTime.UtcNow;
    public ICollection<UsuarioCompetencia> Competencias { get; } = [];
}

public class UsuarioCompetencia
{
    public required string UsuarioId { get; set; }
    public required string CompetenciaId { get; set; }
    public int Orden { get; set; }
    public Competencia Competencia { get; set; } = null!;
}

public class Sesion
{
    public required string Id { get; set; }
    public required string UsuarioId { get; set; }
    public DateTime Expira { get; set; }
    public Usuario Usuario { get; set; } = null!;
}
