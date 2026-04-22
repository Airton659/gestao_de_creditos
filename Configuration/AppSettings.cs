namespace Secretaria.Api.Configuration;

public class AppSettings
{
    public string JwtSecret { get; set; } = string.Empty;
    public string DataDirectory { get; set; } = "data";
    public TotvsSettings Totvs { get; set; } = new();
    public DatabaseSettings Database { get; set; } = new();
}

public class TotvsSettings
{
    public string Endpoint { get; set; } = string.Empty;
}

public class DatabaseSettings
{
    public string Host { get; set; } = string.Empty;
    public string Instance { get; set; } = string.Empty;
    public int Port { get; set; } = 1433;
    public string Name { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    // FreeTDS via ODBC — compatível com SQL Server 2008/2012 (sem exigir TLS moderno)
    public string ConnectionString =>
        $"Driver={{FreeTDS}};Server={Host};Port={Port};Database={Name};UID={User};PWD={Password};TDS_Version=7.4;";
}
