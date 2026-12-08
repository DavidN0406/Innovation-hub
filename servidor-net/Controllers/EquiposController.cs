using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHub.Controllers;

[Authorize]
[Route("api/initiatives/{id}/team")]
public sealed class EquiposController(IniciativasServicio iniciativas) : ControladorApi
{
    [HttpGet]
    public async Task<IActionResult> Consultar(string id, CancellationToken ct) =>
        Ok(await iniciativas.ConsultarEquipo(id, Actor, ct));

    [HttpDelete("{usuarioId}")]
    public async Task<IActionResult> Retirar(string id, string usuarioId, CancellationToken ct)
    {
        await iniciativas.RetirarMiembro(id, usuarioId, Actor, ct);
        return NoContent();
    }
}
