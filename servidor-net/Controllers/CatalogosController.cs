using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHub.Controllers;

[Authorize]
[Route("api/skills")]
public sealed class CompetenciasController(CatalogosServicio catalogos) : ControladorApi
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await catalogos.ListarCompetencias(Request.Query, ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> Consultar(string id, CancellationToken ct) =>
        Ok(await catalogos.Competencia(id, ct));
}

[Authorize]
[Route("api/categories")]
public sealed class CategoriasController(CatalogosServicio catalogos) : ControladorApi
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await catalogos.ListarCategorias(Request.Query, ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> Consultar(string id, CancellationToken ct) =>
        Ok(await catalogos.Categoria(id, ct));
}
