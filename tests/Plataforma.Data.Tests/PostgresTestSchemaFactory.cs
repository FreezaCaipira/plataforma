namespace Plataforma.Data.Tests;

internal static class PostgresTestSchemaFactory
{
    public static string CreateSchemaName() => $"t_{Guid.NewGuid():N}"[..34];
}
