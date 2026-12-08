using Microsoft.Extensions.Options;

namespace Plataforma.Data.Tests;

public class DataOptionsTests
{
    [Fact]
    public void DefaultRetentionOptions_MatchCurrentPolicy()
    {
        var options = new LogRetentionOptions();

        Assert.Equal(30, options.AnonymizeIpAfterDays);
        Assert.Equal(90, options.PurgeAfterDays);
        Assert.Equal(["payment.", "order."], options.ProtectedEventPrefixes);
        Assert.Equal(TimeSpan.FromHours(24), options.Interval);
    }

    [Theory]
    [InlineData(0, 90)]
    [InlineData(30, 0)]
    [InlineData(91, 90)]
    public void RetentionOptions_InvalidDays_FailValidation(int anonymize, int purge)
    {
        var validator = new LogRetentionOptionsValidator();
        var result = validator.Validate(null, new LogRetentionOptions { AnonymizeIpAfterDays = anonymize, PurgeAfterDays = purge });

        Assert.Equal(ValidateOptionsResult.Failed().Failed, result.FailureMessage is null ? [] : result.Failed);
    }

    [Fact]
    public void RetentionOptions_EmptyProtectedPrefix_FailsValidation()
    {
        var result = new LogRetentionOptionsValidator().Validate(null, new LogRetentionOptions { ProtectedEventPrefixes = [" "] });

        Assert.True(result.Failed);
    }
}
