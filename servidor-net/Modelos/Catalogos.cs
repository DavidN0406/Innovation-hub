namespace InnovationHub.Modelos;

public class Competencia
{
    public required string Id { get; set; }
    public required string Nombre { get; set; }
    public string? Categoria { get; set; }
}

public class Categoria
{
    public required string Id { get; set; }
    public required string Nombre { get; set; }
}
