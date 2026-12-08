using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using InnovationHub.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace InnovationHub.Controllers;

[ApiController]
public abstract class ControladorApi : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    protected string? ActorOpcional => User.FindFirstValue(ClaimTypes.NameIdentifier);
    protected string Actor => ActorOpcional ?? throw ErrorApi.SinSesion();

    protected async Task<T> Cuerpo<T>(CancellationToken ct)
    {
        if (!Request.HasJsonContentType()) throw ErrorApi.Validacion("Envie un objeto JSON.");
        JsonDocument documento;
        try { documento = await JsonDocument.ParseAsync(Request.Body, cancellationToken: ct); }
        catch (JsonException) { throw ErrorApi.JsonInvalido(); }
        using (documento)
        {
            if (documento.RootElement.ValueKind != JsonValueKind.Object)
                throw ErrorApi.Validacion("Envie un objeto JSON.");
            try { return documento.RootElement.Deserialize<T>(Json)!; }
            catch (JsonException error)
            {
                var campo = error.Path?.TrimStart('$', '.');
                throw ErrorApi.Validacion("Revise los campos indicados.", campo, "Campo no permitido o tipo de dato invalido.");
            }
        }
    }
}
