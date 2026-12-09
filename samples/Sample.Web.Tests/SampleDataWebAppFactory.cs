using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Sample.Web.Tests;

/// <summary>
/// Factory de integração da Task 3. Usa PLATAFORMA_TEST_POSTGRES no CI ou um Testcontainer local e
/// cria um schema exclusivo para cada factory.
/// </summary>
public sealed class SampleDataWebAppFactory : WebApplicationFactory<Program>
{
    // Mesma major do service container em .github/workflows/ci.yml (postgres:18). Trocar as duas juntas.
    private const string PostgresImage = "postgres:18-alpine";

    private PostgreSqlContainer? _container;
    private string? _adminConnectionString;
    private string? _schemaName;
    private string? _connectionString;

    /// <summary>Connection string apontando para o schema isolado desta factory.</summary>
    public string ConnectionString => _connectionString ?? throw new InvalidOperationException("A factory ainda não foi inicializada.");

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        EnsureDatabase();
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,
                ["Plataforma:Data:LogRetention:InitialDelay"] = "01:00:00",
            });
        });
    }

    private void EnsureDatabase()
    {
        if (_connectionString is not null)
        {
            return;
        }

        _adminConnectionString = Environment.GetEnvironmentVariable("PLATAFORMA_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(_adminConnectionString))
        {
            _container = new PostgreSqlBuilder(PostgresImage).Build();
            _container.StartAsync().GetAwaiter().GetResult();
            _adminConnectionString = _container.GetConnectionString();
        }

        _schemaName = $"t_{Guid.NewGuid():N}";
        using (var connection = new NpgsqlConnection(_adminConnectionString))
        {
            connection.Open();
            using var command = new NpgsqlCommand($"CREATE SCHEMA \"{_schemaName}\"", connection);
            command.ExecuteNonQuery();
        }

        _connectionString = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            SearchPath = _schemaName,
        }.ConnectionString;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _schemaName is not null && _adminConnectionString is not null)
        {
            try
            {
                using var connection = new NpgsqlConnection(_adminConnectionString);
                connection.Open();
                using var command = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{_schemaName}\" CASCADE", connection);
                command.ExecuteNonQuery();
            }
            finally
            {
                _container?.DisposeAsync().AsTask().GetAwaiter().GetResult();
                _schemaName = null;
                _connectionString = null;
                _adminConnectionString = null;
            }
        }
    }
}
