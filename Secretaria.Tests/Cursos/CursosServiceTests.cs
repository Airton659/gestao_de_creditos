using System.Reflection;
using FluentAssertions;
using Xunit;
using Secretaria.Api.Models.Entities;
using Secretaria.Api.Models.Responses;
using Secretaria.Api.Services;

namespace Secretaria.Tests.Cursos;

public class CursosServiceTests
{
    private static List<CursoResponse> BuildCursos(List<DisciplinaRow> rows)
    {
        var method = typeof(CursosService).GetMethod("BuildCursos",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        return (List<CursoResponse>)method.Invoke(null, [rows])!;
    }

    private static DisciplinaRow Row(string codigo, string curso, int periodo, string cod, double credM = 4) => new()
    {
        Codigo = codigo, Curso = curso, NomeMatriz = "Grade 2024",
        Periodo = periodo, Cod = cod, Nome = cod, Ch = 80, CredM = credM,
        NomePeriodo = $"{periodo}º Período", Codcurso = codigo.Split('_')[0],
        Codhabilitacao = "H1", Codgrade = 1, Coddisc = cod
    };

    [Fact]
    public void BuildCursos_MultipleRowsMesmoCodigo_ProducesOneCurso()
    {
        var rows = new List<DisciplinaRow>
        {
            Row("ENG_1", "Engenharia", 1, "D1"),
            Row("ENG_1", "Engenharia", 1, "D2"),
        };

        var result = BuildCursos(rows);

        result.Should().HaveCount(1);
        result[0].Curso.Should().Be("Engenharia");
        result[0].Codigo.Should().Be("ENG_1");
    }

    [Fact]
    public void BuildCursos_RowsEmPeriodosDiferentes_SaoAgrupadas()
    {
        var rows = new List<DisciplinaRow>
        {
            Row("ENG_1", "Engenharia", 1, "D1"),
            Row("ENG_1", "Engenharia", 2, "D2"),
        };

        var result = BuildCursos(rows);

        result[0].Periodos.Should().ContainKey(1);
        result[0].Periodos.Should().ContainKey(2);
        result[0].Periodos[1].Should().ContainSingle(d => d.Cod == "D1");
        result[0].Periodos[2].Should().ContainSingle(d => d.Cod == "D2");
    }

    [Fact]
    public void BuildCursos_SempreTemPeriodo0_ParaOptativas()
    {
        var rows = new List<DisciplinaRow> { Row("ADM_1", "Administração", 1, "D1") };

        var result = BuildCursos(rows);

        result[0].Periodos.Should().ContainKey(0,
            "período 0 é reservado para optativas/convidadas e deve sempre existir");
        result[0].Periodos[0].Should().BeEmpty();
    }

    [Fact]
    public void BuildCursos_CodigosDiferentes_ProducemCursosSeparados()
    {
        var rows = new List<DisciplinaRow>
        {
            Row("ENG_1", "Engenharia", 1, "D1"),
            Row("ADM_2", "Administração", 1, "D2"),
        };

        var result = BuildCursos(rows);

        result.Should().HaveCount(2);
        result.Select(c => c.Codigo).Should().BeEquivalentTo(["ENG_1", "ADM_2"]);
    }

    [Fact]
    public void BuildCursos_EntradaVazia_RetornaListaVazia()
    {
        BuildCursos([]).Should().BeEmpty();
    }

    [Fact]
    public void BuildCursos_MapeiaFieldsCorretamente()
    {
        var row = new DisciplinaRow
        {
            Codigo = "ENG_1", Curso = "Engenharia", NomeMatriz = "Grade Especial",
            Periodo = 3, Cod = "MAT101", Nome = "Matemática", Ch = 120, CredM = 6,
            NomePeriodo = "3º Período", Codcurso = "ENG", Codhabilitacao = "HAB1",
            Codgrade = 7, Coddisc = "MAT101"
        };

        var result = BuildCursos([row]);
        var disc = result[0].Periodos[3].Single();

        disc.Cod.Should().Be("MAT101");
        disc.Nome.Should().Be("Matemática");
        disc.Ch.Should().Be(120);
        disc.CredM.Should().Be(6);
        disc.Codgrade.Should().Be(7);
        result[0].Matriz.Should().Be("Grade Especial");
        result[0].Mensalidade.Should().Be(0.00);
    }
}
