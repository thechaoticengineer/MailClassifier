using MailClassifier.Web.Localization;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Options;

namespace MailClassifier.Web.Configuration;

/// <summary>Registration of the rules and sample email services.</summary>
public static class RulesServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="RulesOptions"/> from the "Rules" configuration section and registers the
    /// rules store and cached rules service for each language.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="contentRootPath">
    /// Content root used once to resolve a relative rules file path.
    /// </param>
    public static IServiceCollection AddRulesServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);

        services.Configure<RulesOptions>(configuration.GetSection(RulesOptions.SectionName));

        foreach (var language in Enum.GetValues<AppLanguage>())
        {
            services.AddKeyedSingleton<IRulesStore>(language, (serviceProvider, _) =>
            {
                var options = serviceProvider.GetRequiredService<IOptions<RulesOptions>>().Value;
                var originalPath = string.IsNullOrWhiteSpace(options.FilePath) ? RulesOptions.DefaultFilePath : options.FilePath;
                var filePath = Path.ChangeExtension(originalPath, $"{language.Code()}.json");
                return new JsonFileRulesStore(
                    Options.Create(new RulesOptions { FilePath = filePath }),
                    contentRootPath,
                    serviceProvider.GetRequiredService<ILogger<JsonFileRulesStore>>(),
                    language,
                    language == options.LegacyLanguage ? originalPath : null);
            });
            services.AddKeyedSingleton<RulesService>(language, (serviceProvider, _) =>
                new RulesService(serviceProvider.GetRequiredKeyedService<IRulesStore>(language)));
        }

        services.AddScoped<RulesService>(serviceProvider =>
            serviceProvider.GetRequiredKeyedService<RulesService>(AppLanguages.Current));
        services.AddSingleton<ISampleEmailProvider, SampleEmailProvider>();

        return services;
    }
}
