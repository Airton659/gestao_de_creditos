using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Controllers;

[ApiController]
[Route("api/cursos")]
[Authorize]
public class CursosController : ControllerBase
{
    private readonly ICursosService _cursos;

    public CursosController(ICursosService cursos) => _cursos = cursos;

    [HttpGet("periodos-letivos")]
    public async Task<IActionResult> GetPeriodosLetivos()
    {
        try
        {
            return Ok(await _cursos.GetPeriodosLetivosAsync());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[PERIODOS ERROR] {ex}");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpPost("debug")]
    public async Task<IActionResult> LogGrade([FromQuery] string? codperlet, [FromQuery] string? codigo)
    {
        if (string.IsNullOrWhiteSpace(codperlet) || string.IsNullOrWhiteSpace(codigo))
            return BadRequest();
        await _cursos.LogGradeAsync(codperlet, codigo);
        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> GetCursos([FromQuery] string? codperlet)
    {
        if (string.IsNullOrWhiteSpace(codperlet))
            return BadRequest(new { error = "É necessário informar o parâmetro codperlet." });

        try
        {
            return Ok(await _cursos.GetCursosAsync(codperlet));
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
