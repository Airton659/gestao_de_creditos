using Secretaria.Api.Models.Requests;

namespace Secretaria.Api.Services.Interfaces;

public interface ICreditosService
{
    Task<(bool Success, string Message, string? RawResponse)> SaveCreditosAsync(
        List<CreditoRequest> disciplinas, string authHeader);
}
