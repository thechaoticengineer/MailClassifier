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
        edited.MailTypeInstructions = "Custom category instructions.";
        edited.UrgencyInstructions = "Custom urgency instructions for café orders.";
        edited.Categories.Single(category => category.Id == "invoice").DisplayName = "Sales invoices";
        edited.Categories.Single(category => category.Id == "invoice").Description = "Invoices we issued.";
        edited.UrgencyLevels.Single(level => level.Id == "critical").Description = "An outage that stops production.";

        await store.SaveAsync(edited, CancellationToken.None);
        var loaded = await store.LoadAsync(CancellationToken.None);

        Assert.Equal(edited.MailTypeInstructions, loaded.MailTypeInstructions);
        Assert.Equal(edited.UrgencyInstructions, loaded.UrgencyInstructions);
        Assert.Equal("Sales invoices", loaded.Categories.Single(category => category.Id == "invoice").DisplayName);
        Assert.Equal(
            "Invoices we issued.",
            loaded.Categories.Single(category => category.Id == "invoice").Description);
        Assert.Equal(
            "An outage that stops production.",
            loaded.UrgencyLevels.Single(level => level.Id == "critical").Description);
        Assert.Equal(DefaultRules.CategoryIds, loaded.Categories.Select(category => category.Id));
    }

    [Fact]
    public async Task SavedFileKeepsUnicodeCharactersReadable()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var store = CreateStore(path);

        var edited = DefaultRules.Create();
        edited.Categories.Single(category => category.Id == "payment").Description = "Overdue balances and receipts for café orders.";

        await store.SaveAsync(edited, CancellationToken.None);

        var json = await File.ReadAllTextAsync(path, CancellationToken.None);
        Assert.Contains("Overdue balances and receipts for café orders.", json, StringComparison.Ordinal);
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
    [InlineData("this is not JSON")]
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
            mailTypeInstructions = "Instructions from the file.",
            urgencyInstructions = "Urgency instructions from the file.",
            categories = new[]
            {
                new { id = "spam", displayName = "Spam", description = "Unwanted mail." },
                new { id = "other", displayName = "Miscellaneous", description = "Other requests." },
                new { id = "invoice", displayName = "Purchase invoices", description = "Description from the file." },
            },
            urgencyLevels = new[]
            {
                new { id = "blocker", displayName = "Blocker", description = "Unknown level." },
                new { id = "low", displayName = "Niski", description = "Description from the file." },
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
        Assert.Equal("Purchase invoices", loaded.Categories.Single(category => category.Id == "invoice").DisplayName);
        Assert.Equal("Miscellaneous", loaded.Categories.Single(category => category.Id == "other").DisplayName);
        Assert.Equal("Meetings", loaded.Categories.Single(category => category.Id == "meeting").DisplayName);
        Assert.Equal("Niski", loaded.UrgencyLevels.Single(level => level.Id == "low").DisplayName);
        Assert.Equal("Critical", loaded.UrgencyLevels.Single(level => level.Id == "critical").DisplayName);
        Assert.Equal("Instructions from the file.", loaded.MailTypeInstructions);
    }

    [Fact]
    public async Task SaveWritesOnlyCanonicalIdsToTheFile()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var store = CreateStore(path);

        var rules = DefaultRules.Create();
        rules.Categories.Add(new MailCategory("spam", "Spam", "Unwanted mail."));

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
