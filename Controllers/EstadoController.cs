using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Controllers;

[ApiController]
[Route("api/estado")]
[Authorize]
public partial class EstadoController : ControllerBase
{
    private readonly IEstadoService _estado;

    public EstadoController(IEstadoService estado) => _estado = estado;

    [HttpGet("check")]
    public IActionResult Check() => Ok(_estado.GetEstadoIds());

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        if (!IdValido(id)) return BadRequest(new { error = "ID inválido." });
        var estado = _estado.GetEstado(id);
        return Ok(estado ?? (object)new { });
    }

    [HttpPost("{id}")]
    public IActionResult Save(string id, [FromBody] object body)
    {
        if (!IdValido(id)) return BadRequest(new { error = "ID inválido." });
        try
        {
            _estado.SaveEstado(id, body);
            return Ok(new { success = true });
        }
        catch
        {
            return StatusCode(500, new { error = "Erro ao salvar estado." });
        }
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        if (!IdValido(id)) return BadRequest(new { error = "ID inválido." });
        try
        {
            _estado.DeleteEstado(id);
            return Ok(new { success = true });
        }
        catch
        {
            return StatusCode(500, new { error = "Erro ao deletar estado." });
        }
    }

    // IDs seguros: apenas dígitos, letras, underscores e hífens (ex: "2_15")
    private static bool IdValido(string id) => SafeIdRegex().IsMatch(id);

    [GeneratedRegex(@"^[a-zA-Z0-9_\-]+$")]
    private static partial Regex SafeIdRegex();
}
