using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using InvestAdvisor.Server.Configuration;

namespace InvestAdvisor.Server.Tests;

public sealed class ConfigurationOptionsTests
{
    private const string SectionName = "Provider";

    [Fact]
    public void Options_bind_and_validate_from_configuration()
    {
        var apiKey = Guid.NewGuid().ToString("N");
        var config = new ConfigurationBuilder().AddInMemoryCollection(ValidSettings(apiKey)).Build();
        using var host = CreateHost(config);

        var options = host.Services.GetRequiredService<IOptions<TestProviderOptions>>().Value;

        Assert.Equal("https://provider.example", options.Endpoint);
        Assert.Equal(apiKey, options.ApiKey);
    }

    [Fact]
    public async Task Missing_required_value_fails_host_startup_with_property_name()
    {
        var settings = ValidSettings(Guid.NewGuid().ToString("N"));
        settings.Remove($"{SectionName}:ApiKey");
        using var host = CreateHost(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains(nameof(TestProviderOptions.ApiKey), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Invalid_endpoint_fails_startup_without_logging_sensitive_values()
    {
        var secret = Guid.NewGuid().ToString("N");
        var settings = ValidSettings(secret);
        settings[$"{SectionName}:ApiKey"] = secret;
        settings[$"{SectionName}:Endpoint"] = "not-a-url";
        var loggerProvider = new RecordingLoggerProvider();
        using var host = CreateHost(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            loggerProvider);

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains(nameof(TestProviderOptions.Endpoint), exception.Message, StringComparison.Ordinal);
        Assert.False(exception.ToString().Contains(secret, StringComparison.Ordinal));
        Assert.NotEmpty(loggerProvider.Messages);
        Assert.DoesNotContain(loggerProvider.Messages, message => message.Contains(secret, StringComparison.Ordinal));
    }

    [Fact]
    public void Environment_variables_override_application_configuration()
    {
        var prefix = $"IAA_TEST_{Guid.NewGuid():N}_";
        var variableName = $"{prefix}{SectionName}__Endpoint";
        var previousValue = Environment.GetEnvironmentVariable(variableName);
        Environment.SetEnvironmentVariable(variableName, "https://environment.example");

        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(ValidSettings(Guid.NewGuid().ToString("N")))
                .AddEnvironmentVariables(prefix)
                .Build();
            using var host = CreateHost(config);

            var options = host.Services.GetRequiredService<IOptions<TestProviderOptions>>().Value;

            Assert.Equal("https://environment.example", options.Endpoint);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variableName, previousValue);
        }
    }

    private static IHost CreateHost(
        IConfiguration configuration,
        ILoggerProvider? loggerProvider = null)
    {
        var builder = Host.CreateApplicationBuilder();
        if (loggerProvider is not null)
        {
            builder.Logging.AddProvider(loggerProvider);
        }

        builder.Services.AddValidatedOptions<TestProviderOptions>(configuration, SectionName);
        return builder.Build();
    }

    private static Dictionary<string, string?> ValidSettings(string apiKey)
    {
        return new Dictionary<string, string?>
        {
            [$"{SectionName}:ApiKey"] = apiKey,
            [$"{SectionName}:Endpoint"] = "https://provider.example"
        };
    }

    private sealed class TestProviderOptions
    {
        [Required]
        [Sensitive]
        public string? ApiKey { get; set; }

        [Required]
        [Url]
        [SensitiveValueLeak]
        public string? Endpoint { get; set; }

    }

    private sealed class SensitiveValueLeakAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var options = (TestProviderOptions)validationContext.ObjectInstance;
            if (value is string endpoint && endpoint == "not-a-url" && options.ApiKey is not null)
            {
                return new ValidationResult(
                    $"Invalid endpoint for credential '{options.ApiKey}'.",
                    [validationContext.MemberName!]);
            }

            return ValidationResult.Success;
        }
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        public List<string> Messages { get; } = [];

        public ILogger CreateLogger(string categoryName) => new RecordingLogger(Messages);

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger(List<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            messages.Add(formatter(state, exception));
            if (exception is not null)
            {
                messages.Add(exception.ToString());
            }
        }
    }
}
