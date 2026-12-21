using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace InvestAdvisor.Server.Configuration;

internal sealed class RedactingDataAnnotationsValidator<TOptions> : IValidateOptions<TOptions>
    where TOptions : class
{
    public ValidateOptionsResult Validate(string? name, TOptions options)
    {
        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(options);
        Validator.TryValidateObject(options, validationContext, validationResults, validateAllProperties: true);

        if (validationResults.Count == 0)
        {
            return ValidateOptionsResult.Success;
        }

        var sensitiveValues = typeof(TOptions)
            .GetProperties()
            .Where(property => Attribute.IsDefined(property, typeof(SensitiveAttribute)))
            .Select(property => property.GetValue(options) as string)
            .Where(value => !string.IsNullOrEmpty(value))
            .Distinct(StringComparer.Ordinal);

        var failures = validationResults.Select(result =>
        {
            var message = result.ErrorMessage ?? "The value is invalid.";
            // Startup logs include validation failure messages, so redact sensitive values first.
            foreach (var sensitiveValue in sensitiveValues)
            {
                message = message.Replace(sensitiveValue!, "[REDACTED]", StringComparison.Ordinal);
            }

            var members = string.Join(", ", result.MemberNames);
            return string.IsNullOrEmpty(members) ? message : $"{members}: {message}";
        });

        return ValidateOptionsResult.Fail(failures);
    }
}
