using Microsoft.AspNetCore.Mvc;
using Secretaria.Api.Models.Requests;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Controllers;

[ApiController]
[Route("api/login")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Usuário e senha são obrigatórios." });

        try
        {
            var result = await _auth.LoginAsync(request);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            // credenciais inválidas
            return Unauthorized(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // SOAP Fault do TOTVS (ex: licenças esgotadas) — 503 para não confundir com 401
            return StatusCode(503, new { error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Erro ao validar credenciais no TOTVS RM: " + ex.Message });
        }
    }
}
