using Secretaria.Api.Configuration;

namespace Secretaria.Api.Services;

/// <summary>
/// Cliente HTTP reutilizável para o WebService SOAP do TOTVS RM.
/// O endpoint é configurável via AppSettings — nunca hardcoded.
/// </summary>
public class TotvsService
{
    private readonly HttpClient _http;
    private readonly string _endpoint;

    public TotvsService(HttpClient http, AppSettings settings)
    {
        _http = http;
        _endpoint = settings.Totvs.Endpoint;
    }

    public async Task<(int StatusCode, string Body)> PostSoapAsync(
        string soapAction, string xmlPayload, string? authorization = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint);
        request.Content = new StringContent(xmlPayload, System.Text.Encoding.UTF8, "text/xml");
        request.Headers.Add("SOAPAction", soapAction);

        if (!string.IsNullOrEmpty(authorization))
            request.Headers.TryAddWithoutValidation("Authorization", authorization);

        var response = await _http.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        return ((int)response.StatusCode, body);
    }
}
