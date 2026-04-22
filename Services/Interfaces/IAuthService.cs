using Secretaria.Api.Models.Requests;
using Secretaria.Api.Models.Responses;

namespace Secretaria.Api.Services.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
}
