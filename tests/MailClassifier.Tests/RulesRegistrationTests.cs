using MailClassifier.Web.Configuration;
using MailClassifier.Web.Localization;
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

        var englishStore = Assert.IsType<JsonFileRulesStore>(provider.GetRequiredKeyedService<IRulesStore>(AppLanguage.English));
        var polishStore = Assert.IsType<JsonFileRulesStore>(provider.GetRequiredKeyedService<IRulesStore>(AppLanguage.Polish));
        Assert.Equal(Path.Combine(directory.Path, "custom", "rules.en.json"), englishStore.FilePath);
        Assert.Equal(Path.Combine(directory.Path, "custom", "rules.pl.json"), polishStore.FilePath);

        Assert.Same(englishStore, provider.GetRequiredKeyedService<IRulesStore>(AppLanguage.English));
        Assert.Same(polishStore, provider.GetRequiredKeyedService<IRulesStore>(AppLanguage.Polish));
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

        var rulesService = provider.GetRequiredKeyedService<RulesService>(AppLanguage.English);
        var rules = await rulesService.GetSnapshotAsync(CancellationToken.None);
        rules.Categories.Single(category => category.Id == "meeting").DisplayName = "Meetings and appointments";
        await rulesService.UpdateAsync(rules, CancellationToken.None);

        var path = Path.Combine(directory.Path, "data", "rules.en.json");
        Assert.True(File.Exists(path));

        var reloaded = await provider.GetRequiredKeyedService<IRulesStore>(AppLanguage.English).LoadAsync(CancellationToken.None);
        Assert.Equal("Meetings and appointments", reloaded.Categories.Single(category => category.Id == "meeting").DisplayName);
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

        var store = Assert.IsType<JsonFileRulesStore>(provider.GetRequiredKeyedService<IRulesStore>(AppLanguage.English));
        Assert.Equal(Path.GetFullPath(Path.Combine(directory.Path, "data/rules.en.json")), store.FilePath);
    }

    [Fact]
    public async Task LegacyPolishRulesLoadOnlyInPolishAndArePreservedWhenSaving()
    {
        using var directory = new TempDirectory();
        var legacyPath = directory.FileIn("rules.json");
        const string legacy = """{"categories":[{"id":"invoice","displayName":"Faktury sprzedażowe"}]}""";
        await File.WriteAllTextAsync(legacyPath, legacy);

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Rules:FilePath"] = legacyPath,
        }).Build();
        var services = new ServiceCollection().AddLogging().AddRulesServices(config, directory.Path);
        await using var provider = services.BuildServiceProvider(validateScopes: true);

        var english = provider.GetRequiredKeyedService<RulesService>(AppLanguage.English);
        var polish = provider.GetRequiredKeyedService<RulesService>(AppLanguage.Polish);
        var englishRules = await english.GetSnapshotAsync();
        var polishRules = await polish.GetSnapshotAsync();

        Assert.Equal("Invoices", englishRules.Categories[0].DisplayName);
        Assert.Equal("Faktury sprzedażowe", polishRules.Categories[0].DisplayName);
        Assert.Equal("Normal", englishRules.UrgencyLevels[1].DisplayName);
        Assert.Equal("Normalna", polishRules.UrgencyLevels[1].DisplayName);

        polishRules.Categories[0].DisplayName = "Faktury zakupu";
        await polish.UpdateAsync(polishRules);

        Assert.Equal(legacy, await File.ReadAllTextAsync(legacyPath));
        Assert.True(File.Exists(directory.FileIn("rules.pl.json")));
        Assert.Equal("Invoices", (await english.GetSnapshotAsync()).Categories[0].DisplayName);
    }
}
