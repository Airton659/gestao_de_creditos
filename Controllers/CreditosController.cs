using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Secretaria.Api.Models.Requests;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Controllers;

[ApiController]
[Route("api/creditos")]
[Authorize]
public class CreditosController : ControllerBase
{
    private readonly ICreditosService _creditos;

    public CreditosController(ICreditosService creditos) => _creditos = creditos;

    [HttpPost]
    public async Task<IActionResult> SaveCreditos([FromBody] List<CreditoRequest> disciplinas)
    {
        if (disciplinas == null || disciplinas.Count == 0)
            return BadRequest(new { error = "O payload deve ser um array com pelo menos uma disciplina." });

        // Recupera o header Basic Auth que foi armazenado no token JWT
        var authHeader = User.FindFirst("auth")?.Value ?? string.Empty;

        try
        {
            var (success, message, raw) = await _creditos.SaveCreditosAsync(disciplinas, authHeader);

            if (success)
                return Ok(new { success = true, message });

            return raw is not null
                ? BadRequest(new { error = message, raw_soap_response = raw })
                : StatusCode(500, new { error = message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Erro interno ao comunicar com TOTVS RM: " + ex.Message });
        }
    }
}
