using System.Text.Json.Serialization;

namespace Secretaria.Api.Models.Responses;

public record DisciplinaResponse(
    [property: JsonPropertyName("cod")]            string Cod,
    [property: JsonPropertyName("nome")]           string Nome,
    [property: JsonPropertyName("ch")]             int Ch,
    [property: JsonPropertyName("cred_m")]         double? CredM,
    [property: JsonPropertyName("nome_periodo")]   string NomePeriodo,
    [property: JsonPropertyName("codcurso")]       string Codcurso,
    [property: JsonPropertyName("codhabilitacao")] string Codhabilitacao,
    [property: JsonPropertyName("codgrade")]       int Codgrade,
    [property: JsonPropertyName("codperiodo")]     int Codperiodo,
    [property: JsonPropertyName("coddisc")]        string Coddisc);

public record CursoResponse(
    [property: JsonPropertyName("curso")]        string Curso,
    [property: JsonPropertyName("matriz")]       string Matriz,
    [property: JsonPropertyName("codigo")]       string Codigo,
    [property: JsonPropertyName("mensalidade")]  double Mensalidade,
    [property: JsonPropertyName("periodos")]     Dictionary<int, List<DisciplinaResponse>> Periodos);
