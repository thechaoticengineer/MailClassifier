using System.Text.Json;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MailClassifier.Tests;

public class JsonFileRulesStoreTests
{
    private static JsonFileRulesStore CreateStore(string filePath, string? contentRootPath = null) =>
        new(
            Options.Create(new RulesOptions { FilePath = filePath }),
            contentRootPath ?? Path.GetTempPath(),
            NullLogger<JsonFileRulesStore>.Instance);

    [Fact]
    public async Task SaveThenLoadPreservesEditedTexts()
    {
        using var directory = new TempDirectory();
        var store = CreateStore(directory.FileIn("rules.json"));

        var edited = DefaultRules.Create();
        edited.MailTypeInstructions = "Własna instrukcja rozpoznawania typu wiadomości.";
        edited.UrgencyInstructions = "Własna instrukcja oceny pilności, po polsku, z ogonkami: ąćęłńóśźż.";
        edited.Categories.Single(category => category.Id == "invoice").DisplayName = "Faktury sprzedaży";
        edited.Categories.Single(category => category.Id == "invoice").Description = "Wyłącznie faktury wystawiane przez nas.";
        edited.UrgencyLevels.Single(level => level.Id == "critical").Description = "Awaria zatrzymująca produkcję.";

        await store.SaveAsync(edited, CancellationToken.None);
        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Equal(edited.MailTypeInstructions, loaded.MailTypeInstructions);
        Assert.Equal(edited.UrgencyInstructions, loaded.UrgencyInstructions);
        Assert.Equal("Faktury sprzedaży", loaded.Categories.Single(category => category.Id == "invoice").DisplayName);
        Assert.Equal(
            "Wyłącznie faktury wystawiane przez nas.",
            loaded.Categories.Single(category => category.Id == "invoice").Description);
        Assert.Equal(
            "Awaria zatrzymująca produkcję.",
            loaded.UrgencyLevels.Single(level => level.Id == "critical").Description);
        Assert.Equal(DefaultRules.CategoryIds, loaded.Categories.Select(category => category.Id));
    }

    [Fact]
    public async Task SavedFileKeepsPolishCharactersReadable()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var store = CreateStore(path);

        var edited = DefaultRules.Create();
        edited.Categories.Single(category => category.Id == "payment").Description = "Zaległości i potwierdzenia przelewów.";

        await store.SaveAsync(edited, CancellationToken.None);

        var json = await File.ReadAllTextAsync(path, CancellationToken.None);
        Assert.Contains("Zaległości i potwierdzenia przelewów.", json, StringComparison.Ordinal);
        Assert.Contains("\"mailTypeInstructions\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveCreatesMissingDirectoryAndLeavesNoTemporaryFile()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "nested", "deeper", "rules.json");
        var store = CreateStore(path);

        await store.SaveAsync(DefaultRules.Create(), CancellationToken.None);

        Assert.True(File.Exists(path));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp"));
    }

    [Fact]
    public async Task SaveOverwritesAnExistingFile()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var store = CreateStore(path);

        var first = DefaultRules.Create();
        first.MailTypeInstructions = "Pierwsza instrukcja.";
        await store.SaveAsync(first, CancellationToken.None);

        var second = DefaultRules.Create();
        second.MailTypeInstructions = "Druga instrukcja.";
        await store.SaveAsync(second, CancellationToken.None);

        var loaded = await store.LoadAsync(CancellationToken.None);
        Assert.Equal("Druga instrukcja.", loaded.MailTypeInstructions);
        Assert.Empty(Directory.GetFiles(directory.Path, "*.tmp"));
    }

    [Fact]
    public async Task LoadReturnsDefaultsWhenFileIsMissing()
    {
        using var directory = new TempDirectory();
        var store = CreateStore(directory.FileIn("does-not-exist.json"));

        var loaded = await store.LoadAsync(CancellationToken.None);

        var defaults = DefaultRules.Create();
        Assert.Equal(defaults.MailTypeInstructions, loaded.MailTypeInstructions);
        Assert.Equal(defaults.UrgencyInstructions, loaded.UrgencyInstructions);
        Assert.Equal(DefaultRules.CategoryIds, loaded.Categories.Select(category => category.Id));
        Assert.Equal(DefaultRules.UrgencyIds, loaded.UrgencyLevels.Select(level => level.Id));
    }

    [Theory]
    [InlineData("to nie jest json")]
    [InlineData("{ \"categories\": [ ")]
    [InlineData("[]")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"categories\": null, \"urgencyLevels\": null }")]
    [InlineData("{ \"categories\": [ null ], \"urgencyLevels\": [ null ] }")]
    [InlineData("{ \"categories\": [ { } ], \"urgencyLevels\": [ { \"id\": \"\" } ] }")]
    public async Task LoadReturnsDefaultsForMalformedFileWithoutThrowing(string content)
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        await File.WriteAllTextAsync(path, content, CancellationToken.None);
        var store = CreateStore(path);

        var loaded = await store.LoadAsync(CancellationToken.None);

        var defaults = DefaultRules.Create();
        Assert.Equal(defaults.MailTypeInstructions, loaded.MailTypeInstructions);
        Assert.Equal(DefaultRules.CategoryIds, loaded.Categories.Select(category => category.Id));
        Assert.Equal(DefaultRules.UrgencyIds, loaded.UrgencyLevels.Select(level => level.Id));
        Assert.Empty(loaded.Validate());
    }

    [Fact]
    public async Task LoadReconcilesUnknownAndMissingIdsToTheCanonicalSet()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");

        // "spam" is unknown, "meeting" is missing and the order is deliberately wrong.
        var persisted = new
        {
            mailTypeInstructions = "Instrukcja z pliku.",
            urgencyInstructions = "Instrukcja pilności z pliku.",
            categories = new[]
            {
                new { id = "spam", displayName = "Spam", description = "Niechciana poczta." },
                new { id = "other", displayName = "Pozostałe", description = "Reszta spraw." },
                new { id = "invoice", displayName = "Faktury zakupu", description = "Opis z pliku." },
            },
            urgencyLevels = new[]
            {
                new { id = "blocker", displayName = "Blokada", description = "Nieznany poziom." },
                new { id = "low", displayName = "Niski", description = "Opis z pliku." },
            },
        };

        await File.WriteAllTextAsync(
            path,
            JsonSerializer.Serialize(persisted),
            CancellationToken.None);
        var store = CreateStore(path);

        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Equal(DefaultRules.CategoryIds, loaded.Categories.Select(category => category.Id));
        Assert.Equal(DefaultRules.UrgencyIds, loaded.UrgencyLevels.Select(level => level.Id));
        Assert.DoesNotContain(loaded.Categories, category => category.Id == "spam");
        Assert.DoesNotContain(loaded.UrgencyLevels, level => level.Id == "blocker");

        // Editable texts of known ids survive, the re-added ones come from the defaults.
        Assert.Equal("Faktury zakupu", loaded.Categories.Single(category => category.Id == "invoice").DisplayName);
        Assert.Equal("Pozostałe", loaded.Categories.Single(category => category.Id == "other").DisplayName);
        Assert.Equal("Spotkania", loaded.Categories.Single(category => category.Id == "meeting").DisplayName);
        Assert.Equal("Niski", loaded.UrgencyLevels.Single(level => level.Id == "low").DisplayName);
        Assert.Equal("Krytyczna", loaded.UrgencyLevels.Single(level => level.Id == "critical").DisplayName);
        Assert.Equal("Instrukcja z pliku.", loaded.MailTypeInstructions);
    }

    [Fact]
    public async Task SaveWritesOnlyCanonicalIdsToTheFile()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var store = CreateStore(path);

        var rules = DefaultRules.Create();
        rules.Categories.Add(new MailCategory("spam", "Spam", "Niechciana poczta."));

        await store.SaveAsync(rules, CancellationToken.None);

        var json = await File.ReadAllTextAsync(path, CancellationToken.None);
        Assert.DoesNotContain("\"spam\"", json, StringComparison.Ordinal);

        var loaded = await store.LoadAsync(CancellationToken.None);
        Assert.Equal(DefaultRules.CategoryIds, loaded.Categories.Select(category => category.Id));
    }

    [Fact]
    public void RelativePathIsResolvedAgainstTheContentRoot()
    {
        using var directory = new TempDirectory();
        var store = CreateStore(Path.Combine("data", "rules.json"), directory.Path);

        Assert.Equal(Path.Combine(directory.Path, "data", "rules.json"), store.FilePath);
    }

    [Fact]
    public void RootedPathIsUsedAsIs()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");

        var store = CreateStore(path);

        Assert.Equal(path, store.FilePath);
    }

    [Fact]
    public void BlankConfiguredPathFallsBackToTheDefaultRelativePath()
    {
        using var directory = new TempDirectory();
        var store = CreateStore("   ", directory.Path);

        Assert.Equal(Path.GetFullPath(Path.Combine(directory.Path, "data/rules.json")), store.FilePath);
    }
}
