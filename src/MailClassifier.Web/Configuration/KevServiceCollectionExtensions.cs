using System.Net.Http.Headers;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Options;

namespace MailClassifier.Web.Configuration;

/// <summary>Registration of the typed Kev HTTP client.</summary>
public static class KevServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="KevOptions"/> from the "Kev" configuration section and registers
    /// <see cref="IKevClient"/> as a typed HttpClient with the base address, the timeout and,
    /// when a key is configured, the bearer Authorization header Kev expects on /v1/*.
    /// </summary>
    public static IServiceCollection AddKevServices(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<KevOptions>()
            .Bind(configuration.GetSection(KevOptions.SectionName))
            .PostConfigure(options =>
            {
                // KEV_API_KEY is the variable Kev itself documents. The default host configuration
                // reads environment variables without a prefix, so it arrives under that plain key
                // and takes precedence; Kev:ApiKey from user-secrets stays available otherwise.
                var fromEnvironment = configuration[KevOptions.ApiKeyEnvironmentVariable];
                if (!string.IsNullOrWhiteSpace(fromEnvironment))
                {
                    options.ApiKey = fromEnvironment;
                }

                options.ApiKey = string.IsNullOrWhiteSpace(options.ApiKey) ? null : options.ApiKey.Trim();
            })
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<KevOptions>, KevOptionsValidator>();

        services.AddHttpClient<IKevClient, KevClient>(static (serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<KevOptions>>().Value;

            // The options are validated on start, so the base address is usable here.
            httpClient.BaseAddress = options.TryGetBaseUri();
            httpClient.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

            if (!string.IsNullOrWhiteSpace(options.ApiKey))
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
            }
        });

        return services;
    }
}

/// <summary>
/// Fails fast on a Kev configuration that cannot produce a working HTTP client. The messages are
/// developer facing and never mention the API key.
/// </summary>
internal sealed class KevOptionsValidator : IValidateOptions<KevOptions>
{
    public ValidateOptionsResult Validate(string? name, KevOptions options)
    {
        var errors = options.GetValidationErrors();
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
