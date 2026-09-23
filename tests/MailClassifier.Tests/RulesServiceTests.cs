using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MailClassifier.Tests;

public class RulesServiceTests
{
    [Fact]
    public async Task SnapshotIsLoadedFromTheStoreAndIsACopy()
    {
        using var directory = new TempDirectory();
        var service = new RulesService(CreateStore(directory.FileIn("rules.json")));

        var snapshot = await service.GetSnapshotAsync(CancellationToken.None);
        snapshot.Categories[0].DisplayName = "Zmienione w edytorze";

        var second = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Faktury", second.Categories[0].DisplayName);
        Assert.NotSame(snapshot, second);
    }

    [Fact]
    public async Task UpdatePersistsAndPublishesTheNewSnapshot()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var service = new RulesService(CreateStore(path));
        var changeCount = 0;
        service.RulesChanged += () => changeCount++;

        var edited = await service.GetSnapshotAsync(CancellationToken.None);
        edited.MailTypeInstructions = "Instrukcja po edycji.";
        await service.UpdateAsync(edited, CancellationToken.None);

        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Instrukcja po edycji.", published.MailTypeInstructions);
        Assert.Equal(1, changeCount);

        // A new service instance sees the persisted rules, which is what a restart does.
        var reloaded = await new RulesService(CreateStore(path)).GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Instrukcja po edycji.", reloaded.MailTypeInstructions);
    }

    [Fact]
    public async Task UpdateStoresACopySoLaterEditorChangesDoNotLeakIn()
    {
        using var directory = new TempDirectory();
        var service = new RulesService(CreateStore(directory.FileIn("rules.json")));

        var edited = await service.GetSnapshotAsync(CancellationToken.None);
        edited.UrgencyInstructions = "Zapisana instrukcja.";
        await service.UpdateAsync(edited, CancellationToken.None);

        edited.UrgencyInstructions = "Porzucona zmiana w edytorze.";

        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Zapisana instrukcja.", published.UrgencyInstructions);
    }

    [Fact]
    public async Task FailedSaveKeepsThePreviousSnapshotAndRaisesNoChange()
    {
        var store = new FailingRulesStore();
        var service = new RulesService(store);
        var changeCount = 0;
        service.RulesChanged += () => changeCount++;

        var before = await service.GetSnapshotAsync(CancellationToken.None);

        var edited = before.Clone();
        edited.MailTypeInstructions = "Instrukcja, której nie da się zapisać.";
        store.FailOnSave = true;

        await Assert.ThrowsAsync<IOException>(() => service.UpdateAsync(edited, CancellationToken.None));

        var after = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal(before.MailTypeInstructions, after.MailTypeInstructions);
        Assert.Equal(0, changeCount);
    }

    [Fact]
    public async Task InvalidRulesAreRejectedWithoutTouchingTheStore()
    {
        var store = new FailingRulesStore();
        var service = new RulesService(store);

        var invalid = DefaultRules.Create();
        invalid.UrgencyInstructions = "   ";

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(invalid, CancellationToken.None));
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task ConcurrentReadersAlwaysSeeCompleteRules()
    {
        using var directory = new TempDirectory();
        var service = new RulesService(CreateStore(directory.FileIn("rules.json")));

        var readers = Enumerable.Range(0, 32)
            .Select(_ => service.GetSnapshotAsync(CancellationToken.None))
            .ToArray();

        var snapshots = await Task.WhenAll(readers);

        Assert.All(snapshots, snapshot =>
        {
            Assert.Equal(DefaultRules.CategoryIds, snapshot.Categories.Select(category => category.Id));
            Assert.Equal(DefaultRules.UrgencyIds, snapshot.UrgencyLevels.Select(level => level.Id));
            Assert.Empty(snapshot.Validate());
        });
    }

    private static JsonFileRulesStore CreateStore(string filePath) =>
        new(
            Options.Create(new RulesOptions { FilePath = filePath }),
            Path.GetTempPath(),
            NullLogger<JsonFileRulesStore>.Instance);

    private sealed class FailingRulesStore : IRulesStore
    {
        public bool FailOnSave { get; set; }

        public int SaveCount { get; private set; }

        public Task<ClassificationRules> LoadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(DefaultRules.Create());

        public Task SaveAsync(ClassificationRules rules, CancellationToken cancellationToken)
        {
            SaveCount++;
            return FailOnSave
                ? Task.FromException(new IOException("Simulated write failure."))
                : Task.CompletedTask;
        }
    }
}
