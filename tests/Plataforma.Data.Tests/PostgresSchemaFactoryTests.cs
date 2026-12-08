namespace Plataforma.Data.Tests;

public class PostgresSchemaFactoryTests
{
    [Fact]
    public void SchemaName_IsShortAndUsesExpectedPrefix()
    {
        var name = PostgresTestSchemaFactory.CreateSchemaName();

        Assert.StartsWith("t_", name, StringComparison.Ordinal);
        Assert.InRange(name.Length, 4, 34);
        Assert.Matches("^t_[a-z0-9]+$", name);
    }
}
