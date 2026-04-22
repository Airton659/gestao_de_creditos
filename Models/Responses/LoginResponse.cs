namespace Secretaria.Api.Models.Responses;

public record LoginResponse(bool Success, string Token, string Username);
