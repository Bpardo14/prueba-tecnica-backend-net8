using Oracle.ManagedDataAccess.Client;

namespace PruebaTecnica.Api.Configuration;

public sealed class OracleConnectionFactory
{
    private readonly string _connectionString;

    public OracleConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Oracle")
            ?? throw new InvalidOperationException(
                "No se ha configurado la conexión a Oracle.");
    }

    public OracleConnection CreateConnection()
    {
        return new OracleConnection(_connectionString);
    }
}