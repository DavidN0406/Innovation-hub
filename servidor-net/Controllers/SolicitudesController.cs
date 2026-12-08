using InnovationHub.Dtos;
using InnovationHub.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHub.Controllers;

[Authorize]
[Route("api/requests")]
public sealed class SolicitudesController(SolicitudesServicio solicitudes) : ControladorApi
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await solicitudes.Listar(Request.Query, Actor, ct));

    [HttpGet("{id}")]
    public async Task<IActionResult> Consultar(string id, CancellationToken ct) =>
        Ok(await solicitudes.Consultar(id, Actor, ct));

    [HttpPost("/api/initiatives/{id}/requests")]
    public async Task<IActionResult> Crear(string id, CancellationToken ct) =>
        StatusCode(201, await solicitudes.Crear(id, await Cuerpo<FormularioSolicitudDto>(ct), Actor, ct));

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(string id, CancellationToken ct) =>
        Ok(await solicitudes.Editar(id, await Cuerpo<FormularioSolicitudDto>(ct), Actor, ct));

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> Decidir(string id, CancellationToken ct) =>
        Ok(await solicitudes.Decidir(id, await Cuerpo<DecisionSolicitudDto>(ct), Actor, ct));
}
