using System.Globalization;
using System.Text.RegularExpressions;
using Secretaria.Api.Models.Requests;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Services;

public partial class CreditosService : ICreditosService
{
    private readonly TotvsService _totvs;
    private readonly ILogger<CreditosService> _logger;

    public CreditosService(TotvsService totvs, ILogger<CreditosService> logger)
    {
        _totvs = totvs;
        _logger = logger;
    }

    public async Task<(bool Success, string Message, string? RawResponse)> SaveCreditosAsync(
        List<CreditoRequest> disciplinas, string authHeader)
    {
        // Bug regional obrigatório: TOTVS RM exige vírgula como separador decimal
        var ptBr = CultureInfo.GetCultureInfo("pt-BR");

        var tags = string.Concat(disciplinas.Select(d => $"""

                    <SDISCGRADE>
                      <CODCOLIGADA>{d.Codcoligada}</CODCOLIGADA>
                      <CODCURSO>{d.Codcurso}</CODCURSO>
                      <CODHABILITACAO>{d.Codhabilitacao}</CODHABILITACAO>
                      <CODGRADE>{d.Codgrade}</CODGRADE>
                      <CODPERIODO>{d.Codperiodo}</CODPERIODO>
                      <CODDISC>{d.Coddisc}</CODDISC>
                      <VALORCREDITO>{d.Valorcredito.ToString("G", ptBr)}</VALORCREDITO>
                    </SDISCGRADE>
            """));

        var xml = $"""
            <soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:tot="http://www.totvs.com/">
               <soapenv:Header/>
               <soapenv:Body>
                  <tot:SaveRecord>
                     <tot:DataServerName>EduDiscGradeData</tot:DataServerName>
                     <tot:XML>
                        <![CDATA[
                        <EduDiscGrade>{tags}
                        </EduDiscGrade>
                        ]]>
                     </tot:XML>
                     <tot:Contexto>CODCOLIGADA=1;CODSISTEMA=S</tot:Contexto>
                  </tot:SaveRecord>
               </soapenv:Body>
            </soapenv:Envelope>
            """.Trim();

        _logger.LogDebug("--- ENVIANDO AO RM ---\n{Xml}", xml);

        var (status, body) = await _totvs.PostSoapAsync(
            "http://www.totvs.com/IwsDataServer/SaveRecord", xml, authHeader);

        _logger.LogDebug("--- RESPOSTA DO RM (Status: {Status}) ---\n{Body}", status, body);

        if (body.Contains("<SaveRecordResult>"))
            return (true, "Créditos atualizados com sucesso no TOTVS RM.", null);

        var fault = FaultStringRegex().Match(body);
        if (fault.Success)
            return (false, fault.Groups[1].Value, body);

        return (false, "Resposta inesperada do TOTVS RM.", body);
    }

    [GeneratedRegex(@"<faultstring[^>]*>(.*?)<\/faultstring>", RegexOptions.IgnoreCase)]
    private static partial Regex FaultStringRegex();
}
