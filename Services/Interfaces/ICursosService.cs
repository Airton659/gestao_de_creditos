using Secretaria.Api.Models.Responses;

namespace Secretaria.Api.Services.Interfaces;

public interface ICursosService
{
    Task<List<string>> GetPeriodosLetivosAsync();
    Task<List<CursoResponse>> GetCursosAsync(string codperlet);
    Task LogGradeAsync(string codperlet, string codigo);
}
