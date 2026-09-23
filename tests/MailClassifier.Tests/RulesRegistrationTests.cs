using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MailClassifier.Tests;

/// <summary>
/// Covers the registration used by Program.cs: the "Rules" section binding and the singletons.
/// </summary>
public class RulesRegistrationTests
{
    [Fact]
    public void RegistrationBindsTheRulesSectionAndResolvesSingletons()
    {
        using var directory = new TempDirectory();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Rules:FilePath"] = Path.Combine("custom", "rules.json"),
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRulesServices(configuration, directory.Path);

        using var provider = services.BuildServiceProvider(validateScopes: true);

        var store = Assert.IsType<JsonFileRulesStore>(provider.GetRequiredService<IRulesStore>());
        Assert.Equal(Path.Combine(directory.Path, "custom", "rules.json"), store.FilePath);

        Assert.Same(store, provider.GetRequiredService<IRulesStore>());
        Assert.Same(provider.GetRequiredService<RulesService>(), provider.GetRequiredService<RulesService>());
        Assert.Equal(12, provider.GetRequiredService<ISampleEmailProvider>().GetSamples().Count);
    }

    [Fact]
    public async Task RegisteredServicesRoundTripRulesThroughTheConfiguredFile()
    {
        using var directory = new TempDirectory();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Rules:FilePath"] = Path.Combine("data", "rules.json"),
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRulesServices(configuration, directory.Path);

        await using var provider = services.BuildServiceProvider(validateScopes: true);

        var rulesService = provider.GetRequiredService<RulesService>();
        var rules = await rulesService.GetSnapshotAsync(CancellationToken.None);
        rules.Categories.Single(category => category.Id == "meeting").DisplayName = "Spotkania i terminy";
        await rulesService.UpdateAsync(rules, CancellationToken.None);

        var path = Path.Combine(directory.Path, "data", "rules.json");
        Assert.True(File.Exists(path));

        var reloaded = await provider.GetRequiredService<IRulesStore>().LoadAsync(CancellationToken.None);
        Assert.Equal("Spotkania i terminy", reloaded.Categories.Single(category => category.Id == "meeting").DisplayName);
    }

    [Fact]
    public void DefaultRulesFilePathIsUsedWhenTheSectionIsAbsent()
    {
        using var directory = new TempDirectory();
        var configuration = new ConfigurationBuilder().Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddRulesServices(configuration, directory.Path);

        using var provider = services.BuildServiceProvider(validateScopes: true);

        var store = Assert.IsType<JsonFileRulesStore>(provider.GetRequiredService<IRulesStore>());
        Assert.Equal(Path.GetFullPath(Path.Combine(directory.Path, "data/rules.json")), store.FilePath);
    }
}
