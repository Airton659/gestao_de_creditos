namespace Secretaria.Api.Models.Entities;

/// <summary>
/// Linha retornada pela query de cursos — mapeada diretamente pelo Dapper.
/// Os nomes das propriedades correspondem aos aliases SQL (case-insensitive).
/// </summary>
public class DisciplinaRow
{
    public string Codigo { get; set; } = string.Empty;
    public string Curso { get; set; } = string.Empty;
    public string NomeMatriz { get; set; } = string.Empty;
    public int Codgrade { get; set; }
    public string NomePeriodo { get; set; } = string.Empty;
    public int Periodo { get; set; }
    public string Cod { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public int Ch { get; set; }
    public double? CredM { get; set; }
    public string Codcurso { get; set; } = string.Empty;
    public string Codhabilitacao { get; set; } = string.Empty;
    public string Coddisc { get; set; } = string.Empty;
}
