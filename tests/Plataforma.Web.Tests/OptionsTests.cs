using Microsoft.Extensions.Options;

namespace Plataforma.Web.Tests;

public class OptionsTests
{
    [Fact]
    public async Task Options_SemServiceName_DerrubaOBoot()
    {
        var config = new Dictionary<string, string?> { ["Plataforma:Web:ServiceName"] = string.Empty };

        await Assert.ThrowsAsync<OptionsValidationException>(() => TestWebHost.CreateAsync(config: config));
    }

    [Fact]
    public async Task Options_OrigemSemHttps_DerrubaOBoot()
    {
        var config = new Dictionary<string, string?> { ["Plataforma:Web:Csp:ScriptSources:0"] = "http://cdn.exemplo.com" };

        await Assert.ThrowsAsync<OptionsValidationException>(() => TestWebHost.CreateAsync(config: config));
    }

    [Fact]
    public async Task Options_OrigemComPontoEVirgula_DerrubaOBoot()
    {
        var config = new Dictionary<string, string?> { ["Plataforma:Web:Csp:ScriptSources:0"] = "https://cdn.exemplo.com; script-src *" };

        await Assert.ThrowsAsync<OptionsValidationException>(() => TestWebHost.CreateAsync(config: config));
    }
}
