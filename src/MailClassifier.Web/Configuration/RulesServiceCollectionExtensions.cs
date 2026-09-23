using MailClassifier.Web.Services;
using Microsoft.Extensions.Options;

namespace MailClassifier.Web.Configuration;

/// <summary>Registration of the rules and sample email services.</summary>
public static class RulesServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="RulesOptions"/> from the "Rules" configuration section and registers the
    /// rules store, the cached rules service and the sample email provider as singletons.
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

        services.AddSingleton<IRulesStore>(serviceProvider => new JsonFileRulesStore(
            serviceProvider.GetRequiredService<IOptions<RulesOptions>>(),
            contentRootPath,
            serviceProvider.GetRequiredService<ILogger<JsonFileRulesStore>>()));
        services.AddSingleton<RulesService>();
        services.AddSingleton<ISampleEmailProvider, SampleEmailProvider>();

        return services;
    }
}
