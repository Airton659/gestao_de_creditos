using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Secretaria.Api.Data;
using Secretaria.Api.Models.Entities;
using Secretaria.Api.Models.Responses;
using Secretaria.Api.Services.Interfaces;

namespace Secretaria.Api.Services;

public class CursosService : ICursosService
{
    private readonly SqlConnectionFactory _db;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CursosService> _logger;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public CursosService(SqlConnectionFactory db, IMemoryCache cache, ILogger<CursosService> logger)
    {
        _db = db;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<string>> GetPeriodosLetivosAsync()
    {
        return await _cache.GetOrCreateAsync("periodos_letivos", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            try
            {
                using var conn = _db.Create();
                var result = await conn.QueryAsync<string>(@"
                    SELECT DISTINCT CODPERLET
                    FROM SPLETIVO (NOLOCK)
                    WHERE CODCOLIGADA = 1 AND ENCERRADO = 'N'
                    ORDER BY CODPERLET DESC");
                var list = result.ToList();
                _logger.LogInformation("[DB] Períodos letivos encontrados ({Count}): {Periodos}",
                    list.Count, string.Join(", ", list));
                return list;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[CursosService] Erro ao buscar períodos letivos: {Message}", ex.Message);
                throw;
            }
        }) ?? [];
    }

    public async Task<List<CursoResponse>> GetCursosAsync(string codperlet)
    {
        return await _cache.GetOrCreateAsync($"cursos_{codperlet}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            try
            {
                using var conn = _db.Create();
                // ODBC usa ? como placeholder posicional — não @nome
                var rows = await conn.QueryAsync<DisciplinaRow>(@"
                    SELECT DISTINCT
                        C.CODCURSO + '_' + CAST(G.CODGRADE AS VARCHAR) AS Codigo,
                        C.NOME                                          AS Curso,
                        G.DESCRICAO                                     AS NomeMatriz,
                        D.CODGRADE                                      AS Codgrade,
                        P.DESCRICAO                                     AS NomePeriodo,
                        D.CODPERIODO                                    AS Periodo,
                        D.CODDISC                                       AS Cod,
                        SD.NOME                                         AS Nome,
                        ISNULL(D.CH, SD.CH)                             AS Ch,
                        D.NUMCREDITOSCOB                                AS CredM,
                        D.CODCURSO                                      AS Codcurso,
                        D.CODHABILITACAO                                AS Codhabilitacao,
                        D.CODDISC                                       AS Coddisc
                    FROM
                        SDISCGRADE D (NOLOCK)
                    INNER JOIN SCURSO C (NOLOCK)
                        ON D.CODCOLIGADA = C.CODCOLIGADA AND D.CODCURSO = C.CODCURSO
                    INNER JOIN SGRADE G (NOLOCK)
                        ON D.CODCOLIGADA = G.CODCOLIGADA AND D.CODCURSO = G.CODCURSO
                        AND D.CODHABILITACAO = G.CODHABILITACAO AND D.CODGRADE = G.CODGRADE
                    INNER JOIN SPERIODO P (NOLOCK)
                        ON D.CODCOLIGADA = P.CODCOLIGADA AND D.CODCURSO = P.CODCURSO
                        AND D.CODHABILITACAO = P.CODHABILITACAO AND D.CODGRADE = P.CODGRADE
                        AND D.CODPERIODO = P.CODPERIODO
                    INNER JOIN SDISCIPLINA SD (NOLOCK)
                        ON D.CODCOLIGADA = SD.CODCOLIGADA AND D.CODDISC = SD.CODDISC
                    INNER JOIN SHABILITACAOFILIAL HF (NOLOCK)
                        ON C.CODCOLIGADA = HF.CODCOLIGADA AND C.CODCURSO = HF.CODCURSO
                        AND G.CODHABILITACAO = HF.CODHABILITACAO AND G.CODGRADE = HF.CODGRADE
                    INNER JOIN STURMA T (NOLOCK)
                        ON HF.CODCOLIGADA = T.CODCOLIGADA
                        AND HF.IDHABILITACAOFILIAL = T.IDHABILITACAOFILIAL
                    INNER JOIN SPLETIVO PL (NOLOCK)
                        ON T.CODCOLIGADA = PL.CODCOLIGADA AND T.IDPERLET = PL.IDPERLET
                    WHERE
                        D.CODCOLIGADA = 1
                        AND PL.CODPERLET = ?",
                    new { codperlet });

                var cursos = BuildCursos(rows.ToList());

                _logger.LogInformation("[DB] Período {Codperlet} — {QtdCursos} curso(s) carregado(s): {Codigos}",
                    codperlet, cursos.Count, string.Join(", ", cursos.Select(c => $"[{c.Codigo}] {c.Curso}")));

                return cursos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[CursosService] Erro ao buscar cursos ({Codperlet}): {Message}", codperlet, ex.Message);
                throw;
            }
        }) ?? [];
    }

    public async Task LogGradeAsync(string codperlet, string codigo)
    {
        var cursos = await GetCursosAsync(codperlet);
        var curso = cursos.FirstOrDefault(c => c.Codigo == codigo);
        if (curso is null)
        {
            _logger.LogWarning("[GRADE] Código {Codigo} não encontrado no período {Codperlet}", codigo, codperlet);
            return;
        }

        _logger.LogInformation("════════════════════════════════════════════════");
        _logger.LogInformation("[GRADE] [{Codigo}] {Curso} · {Matriz} | Período letivo: {Codperlet}", codigo, curso.Curso, curso.Matriz, codperlet);
        _logger.LogInformation("════════════════════════════════════════════════");
        foreach (var (periodoIdx, discs) in curso.Periodos.OrderBy(p => p.Key))
        {
            var label = periodoIdx == 0 ? "Optativas/Outros" : $"Período {periodoIdx}";
            _logger.LogInformation("  ── {Label} ({Count} disc) ──", label, discs.Count);
            foreach (var d in discs.OrderBy(x => x.Cod))
                _logger.LogInformation(
                    "    {Cod} | {Nome} | CH:{Ch} | Créd:{CredM} | WHERE CODCOLIGADA=1 AND CODCURSO='{Codcurso}' AND CODHABILITACAO='{Codhabilitacao}' AND CODGRADE={Codgrade} AND CODPERIODO={Codperiodo} AND CODDISC='{Coddisc}'",
                    d.Cod, d.Nome, d.Ch, d.CredM, d.Codcurso, d.Codhabilitacao, d.Codgrade, d.Codperiodo, d.Coddisc);
        }
        _logger.LogInformation("════════════════════════════════════════════════");
    }

    /// <summary>
    /// Monta o shape idêntico ao CURSOS[] do index.html:
    /// { curso, matriz, codigo, mensalidade, periodos: { 0: [], 1: [...], ... } }
    /// </summary>
    private static List<CursoResponse> BuildCursos(List<DisciplinaRow> rows)
    {
        var map = new Dictionary<string, (string Curso, string Matriz, Dictionary<int, List<DisciplinaResponse>> Periodos)>();

        foreach (var row in rows)
        {
            if (!map.ContainsKey(row.Codigo))
                map[row.Codigo] = (row.Curso, row.NomeMatriz, new Dictionary<int, List<DisciplinaResponse>> { { 0, [] } });

            var periodos = map[row.Codigo].Periodos;
            if (!periodos.ContainsKey(row.Periodo))
                periodos[row.Periodo] = [];

            periodos[row.Periodo].Add(new DisciplinaResponse(
                row.Cod, row.Nome, row.Ch, row.CredM, row.NomePeriodo,
                row.Codcurso, row.Codhabilitacao, row.Codgrade,
                row.Periodo, row.Coddisc));
        }

        return map.Select(kv => new CursoResponse(
            kv.Value.Curso,
            kv.Value.Matriz,
            kv.Key,
            Mensalidade: 0.00,
            kv.Value.Periodos
        )).ToList();
    }
}
