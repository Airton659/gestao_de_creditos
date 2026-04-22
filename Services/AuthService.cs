using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.IdentityModel.Tokens;
using Secretaria.Api.Configuration;
using Secretaria.Api.Models.Requests;
using Secretaria.Api.Models.Responses;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Services;

public partial class AuthService : IAuthService
{
    private readonly TotvsService _totvs;
    private readonly AppSettings _settings;
    private readonly ILogger<AuthService> _logger;

    public AuthService(TotvsService totvs, AppSettings settings, ILogger<AuthService> logger)
    {
        _totvs = totvs;
        _settings = settings;
        _logger = logger;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var basicToken = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{request.Username}:{request.Password}"));
        var authHeader = $"Basic {basicToken}";

        var xml = $"""
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tot="http://www.totvs.com/">
               <soapenv:Header/>
               <soapenv:Body>
                  <tot:ReadRecord>
                     <tot:DataServerName>GlbUsuarioData</tot:DataServerName>
                     <tot:PrimaryKey>{request.Username}</tot:PrimaryKey>
                     <tot:Contexto>CODSISTEMA=G;CODCOLIGADA=0</tot:Contexto>
                  </tot:ReadRecord>
               </soapenv:Body>
            </soapenv:Envelope>
            """.Trim();

        var (status, body) = await _totvs.PostSoapAsync(
            "http://www.totvs.com/IwsDataServer/ReadRecord", xml, authHeader);

        _logger.LogDebug("[AUTH] TOTVS status={Status} body={Body}", status, body);

        if (body.Contains("<ReadRecordResult>"))
        {
            // autenticação OK
        }
        else if (body.Contains("<faultstring"))
        {
            // SOAP Fault: extrai a mensagem e repassa ao cliente
            var match = FaultStringRegex().Match(body);
            var msg = match.Success ? match.Groups[1].Value : "Erro no serviço TOTVS RM.";
            throw new InvalidOperationException(msg);
        }
        else
        {
            throw new UnauthorizedAccessException("Usuário ou senha incorretos no TOTVS RM.");
        }

        var token = GenerateJwt(request.Username, authHeader);
        return new LoginResponse(true, token, request.Username);
    }

    private string GenerateJwt(string username, string auth)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.JwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("username", username),
            new Claim("auth", auth)   // repassado nas chamadas SOAP protegidas
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [GeneratedRegex(@"<faultstring[^>]*>(.*?)<\/faultstring>", RegexOptions.IgnoreCase)]
    private static partial Regex FaultStringRegex();
}
