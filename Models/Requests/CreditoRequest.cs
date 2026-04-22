namespace Secretaria.Api.Models.Requests;

public record CreditoRequest(
    int Codcoligada,
    string Codcurso,
    string Codhabilitacao,
    int Codgrade,
    int Codperiodo,
    string Coddisc,
    double Valorcredito);
