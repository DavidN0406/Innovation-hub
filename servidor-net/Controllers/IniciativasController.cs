using InnovationHub.Dtos;
using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHub.Controllers;

[Route("api/initiatives")]
public sealed class IniciativasController(IniciativasServicio iniciativas) : ControladorApi
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await iniciativas.Listar(Request.Query, ActorOpcional, ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> Consultar(string id, CancellationToken ct) =>
        Ok(await iniciativas.Consultar(id, ActorOpcional, ct));

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Crear(CancellationToken ct) =>
        StatusCode(201, await iniciativas.Crear(await Cuerpo<FormularioIniciativaDto>(ct), Actor, ct));

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(string id, CancellationToken ct) =>
        Ok(await iniciativas.Editar(id, await Cuerpo<FormularioIniciativaDto>(ct), Actor, ct));

    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(string id, CancellationToken ct)
    {
        var archivo = await iniciativas.EliminarOArchivar(id, Actor, false, ct);
        return archivo is null ? NoContent() : Ok(archivo);
    }

    [Authorize]
    [HttpPatch("{id}/archive")]
    public async Task<IActionResult> Archivar(string id, CancellationToken ct) =>
        Ok(await iniciativas.EliminarOArchivar(id, Actor, true, ct));
}
