using InnovationHub.Datos;
using InnovationHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Servicios;

public sealed class CatalogosServicio(HubContext db)
{
    public async Task<string[]> ValidarCompetencias(string[]? valores, int minimo, CancellationToken ct)
    {
        var competencias = Validacion.Lista(valores, "competencias", minimo);
        var existentes = await db.Competencias.Where(c => competencias.Contains(c.Id)).Select(c => c.Id).ToListAsync(ct);
        if (existentes.Count != competencias.Length || competencias.Except(existentes, StringComparer.Ordinal).Any())
            throw ErrorApi.Campo("competencias", "Seleccione competencias del catalogo.");
        return competencias;
    }

    public Task<PaginaDto<CatalogoDto>> ListarCompetencias(IQueryCollection query, CancellationToken ct)
    {
        var filtros = new Filtros(query, "q");
        var texto = Validacion.Busqueda(filtros["q"], "q");
        var elementos = db.Competencias.Where(c => texto == null || c.Nombre.ToUpper().Contains(texto))
            .OrderBy(c => c.Nombre).ThenBy(c => c.Id).Select(c => new CatalogoDto(c.Id, c.Nombre, c.Categoria));
        return filtros.Paginar(elementos, ct);
    }

    public Task<PaginaDto<CatalogoDto>> ListarCategorias(IQueryCollection query, CancellationToken ct)
    {
        var filtros = new Filtros(query, "q");
        var texto = Validacion.Busqueda(filtros["q"], "q");
        var elementos = db.Categorias.Where(c => texto == null || c.Nombre.ToUpper().Contains(texto))
            .OrderBy(c => c.Nombre).ThenBy(c => c.Id).Select(c => new CatalogoDto(c.Id, c.Nombre, null));
        return filtros.Paginar(elementos, ct);
    }

    public async Task<CatalogoDto> Competencia(string id, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        return await db.Competencias.Where(c => c.Id == id).Select(c => new CatalogoDto(c.Id, c.Nombre, c.Categoria))
            .SingleOrDefaultAsync(ct) ?? throw ErrorApi.NoEncontrado("Elemento no encontrado.");
    }

    public async Task<CatalogoDto> Categoria(string id, CancellationToken ct)
    {
        id = Validacion.Texto(id, "id");
        return await db.Categorias.Where(c => c.Id == id).Select(c => new CatalogoDto(c.Id, c.Nombre, null))
            .SingleOrDefaultAsync(ct) ?? throw ErrorApi.NoEncontrado("Elemento no encontrado.");
    }
}
