using System.Data;
using System.Data.Odbc;
using Secretaria.Api.Configuration;

namespace Secretaria.Api.Data;

public class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(AppSettings settings)
    {
        _connectionString = settings.Database.ConnectionString;
    }

    public IDbConnection Create() => new OdbcConnection(_connectionString);
}
