using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHub.Controllers;

[Authorize]
[Route("api/users")]
public sealed class UsuariosController(UsuariosServicio usuarios) : ControladorApi
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await usuarios.Listar(Request.Query, ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> Consultar(string id, CancellationToken ct) =>
        Ok(await usuarios.Consultar(id, Actor, ct));
}
