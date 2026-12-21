using InvestAdvisor.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InvestAdvisor.Server.Tests;

public sealed class ServerTestFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("InvestAdvisor:Database:Provider", "InMemory");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InvestAdvisor:Auth:BootstrapCode"] = "test-bootstrap-code",
                ["InvestAdvisor:Auth:AllowedOrigin"] = null,
                ["InvestAdvisor:Database:Provider"] = "InMemory"
            });
        });
    }
}
