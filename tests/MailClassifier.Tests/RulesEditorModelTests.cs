using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;
using MailClassifier.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MailClassifier.Tests;

public class RulesEditorModelTests
{
    [Fact]
    public async Task LoadFillsTheDraftWithTheCurrentRules()
    {
        using var directory = new TempDirectory();
        var service = new RulesService(CreateStore(directory.FileIn("rules.json")));
        var editor = new RulesEditorModel(service);

        await editor.LoadAsync(CancellationToken.None);

        Assert.True(editor.IsLoaded);
        Assert.Equal(DefaultRules.CategoryIds, editor.Draft.Categories.Select(category => category.Id));
        Assert.Equal(DefaultRules.UrgencyIds, editor.Draft.UrgencyLevels.Select(level => level.Id));
        Assert.Empty(editor.ValidationErrors);
        Assert.Null(editor.ErrorMessage);
    }

    [Fact]
    public async Task AnAbandonedEditNeverReachesTheRulesUsedForClassification()
    {
        using var directory = new TempDirectory();
        var service = new RulesService(CreateStore(directory.FileIn("rules.json")));
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        var published = await service.GetSnapshotAsync(CancellationToken.None);

        editor.Draft.MailTypeInstructions = "Porzucona instrukcja.";
        editor.Draft.Categories[0].DisplayName = "Porzucona nazwa.";
        editor.Draft.UrgencyLevels[0].Description = "Porzucony opis.";

        var afterEditing = await service.GetSnapshotAsync(CancellationToken.None);

        Assert.NotSame(published, editor.Draft);
        Assert.Equal(published.MailTypeInstructions, afterEditing.MailTypeInstructions);
        Assert.Equal(published.Categories[0].DisplayName, afterEditing.Categories[0].DisplayName);
        Assert.Equal(published.UrgencyLevels[0].Description, afterEditing.UrgencyLevels[0].Description);
    }

    [Fact]
    public async Task SavePersistsTheDraftAndPublishesIt()
    {
        using var directory = new TempDirectory();
        var path = directory.FileIn("rules.json");
        var service = new RulesService(CreateStore(path));
        var changeCount = 0;
        service.RulesChanged += () => changeCount++;

        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);
        editor.Draft.Categories[0].DisplayName = "Faktury sprzedażowe";

        Assert.True(await editor.SaveAsync(CancellationToken.None));

        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Faktury sprzedażowe", published.Categories[0].DisplayName);
        Assert.Equal(1, changeCount);
        Assert.NotNull(editor.StatusMessage);
        Assert.Null(editor.ErrorMessage);

        // A fresh service over the same file is what a process restart sees.
        var reloaded = await new RulesService(CreateStore(path)).GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Faktury sprzedażowe", reloaded.Categories[0].DisplayName);
    }

    [Fact]
    public async Task EditingTheDraftAfterAnSuccessfulSaveDoesNotChangeThePublishedRules()
    {
        using var directory = new TempDirectory();
        var service = new RulesService(CreateStore(directory.FileIn("rules.json")));
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        editor.Draft.UrgencyInstructions = "Zapisana instrukcja.";
        Assert.True(await editor.SaveAsync(CancellationToken.None));

        editor.Draft.UrgencyInstructions = "Zmiana po zapisie, jeszcze niezapisana.";

        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Zapisana instrukcja.", published.UrgencyInstructions);
    }

    [Theory]
    [InlineData("mail-type-instructions")]
    [InlineData("urgency-instructions")]
    [InlineData("category-name")]
    [InlineData("category-description")]
    [InlineData("urgency-name")]
    [InlineData("urgency-description")]
    public async Task AnEmptyFieldBlocksTheSave(string emptiedField)
    {
        var store = new RecordingRulesStore();
        var service = new RulesService(store);
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        switch (emptiedField)
        {
            case "mail-type-instructions":
                editor.Draft.MailTypeInstructions = "   ";
                break;
            case "urgency-instructions":
                editor.Draft.UrgencyInstructions = string.Empty;
                break;
            case "category-name":
                editor.Draft.Categories[3].DisplayName = string.Empty;
                break;
            case "category-description":
                editor.Draft.Categories[9].Description = "  ";
                break;
            case "urgency-name":
                editor.Draft.UrgencyLevels[1].DisplayName = string.Empty;
                break;
            default:
                editor.Draft.UrgencyLevels[3].Description = "\t";
                break;
        }

        Assert.False(await editor.SaveAsync(CancellationToken.None));
        Assert.NotEmpty(editor.ValidationErrors);
        Assert.NotNull(editor.ErrorMessage);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact]
    public async Task ValidationMessagesNameTheOffendingOption()
    {
        var service = new RulesService(new RecordingRulesStore());
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        editor.Draft.Categories.Single(category => category.Id == "other").DisplayName = string.Empty;

        Assert.False(await editor.SaveAsync(CancellationToken.None));
        Assert.Contains(editor.ValidationErrors, message => message.Contains("other", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RestoreDefaultsOnlyChangesTheDraft()
    {
        var store = new RecordingRulesStore();
        var service = new RulesService(store);
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        editor.Draft.MailTypeInstructions = "Instrukcja własna.";
        Assert.True(await editor.SaveAsync(CancellationToken.None));
        Assert.Equal(1, store.SaveCount);

        editor.RestoreDefaults();

        Assert.Equal(DefaultRules.MailTypeInstructions, editor.Draft.MailTypeInstructions);
        Assert.Equal(DefaultRules.CategoryIds, editor.Draft.Categories.Select(category => category.Id));
        Assert.NotNull(editor.StatusMessage);

        // Nothing was written, so the saved rules still hold the user's own text.
        Assert.Equal(1, store.SaveCount);
        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Instrukcja własna.", published.MailTypeInstructions);
    }

    [Fact]
    public async Task RestoredDefaultsBecomeActiveOnlyAfterTheUserSaves()
    {
        var store = new RecordingRulesStore();
        var service = new RulesService(store);
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        editor.Draft.UrgencyInstructions = "Instrukcja własna.";
        Assert.True(await editor.SaveAsync(CancellationToken.None));

        editor.RestoreDefaults();
        Assert.True(await editor.SaveAsync(CancellationToken.None));

        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal(DefaultRules.UrgencyInstructions, published.UrgencyInstructions);
    }

    [Fact]
    public async Task AFailedSaveKeepsTheCachedSnapshotAndTheUsersEdits()
    {
        var store = new RecordingRulesStore();
        var service = new RulesService(store);
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        var before = await service.GetSnapshotAsync(CancellationToken.None);
        var changeCount = 0;
        service.RulesChanged += () => changeCount++;

        store.FailOnSave = true;
        editor.Draft.MailTypeInstructions = "Zmiana, której nie da się zapisać.";
        editor.Draft.Categories[2].DisplayName = "Zamówienia sprzedaży";

        Assert.False(await editor.SaveAsync(CancellationToken.None));

        Assert.NotNull(editor.ErrorMessage);
        Assert.NotNull(editor.ErrorDetail);
        Assert.Null(editor.StatusMessage);
        Assert.False(editor.IsSaving);

        // The edits stay in the editor so the user can retry without retyping anything.
        Assert.Equal("Zmiana, której nie da się zapisać.", editor.Draft.MailTypeInstructions);
        Assert.Equal("Zamówienia sprzedaży", editor.Draft.Categories[2].DisplayName);

        // The rules used for classification are untouched and nothing was published.
        var after = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal(before.MailTypeInstructions, after.MailTypeInstructions);
        Assert.Equal(before.Categories[2].DisplayName, after.Categories[2].DisplayName);
        Assert.Equal(0, changeCount);
    }

    [Fact]
    public async Task ARetryAfterAFailedSaveSucceedsAndClearsTheError()
    {
        var store = new RecordingRulesStore { FailOnSave = true };
        var service = new RulesService(store);
        var editor = new RulesEditorModel(service);
        await editor.LoadAsync(CancellationToken.None);

        editor.Draft.MailTypeInstructions = "Instrukcja po poprawce.";
        Assert.False(await editor.SaveAsync(CancellationToken.None));

        store.FailOnSave = false;
        Assert.True(await editor.SaveAsync(CancellationToken.None));

        Assert.Null(editor.ErrorMessage);
        Assert.Null(editor.ErrorDetail);
        Assert.NotNull(editor.StatusMessage);

        var published = await service.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal("Instrukcja po poprawce.", published.MailTypeInstructions);
    }

    [Fact]
    public async Task TheDraftAlwaysKeepsTheCanonicalIdentifiers()
    {
        var service = new RulesService(new RecordingRulesStore());
        var editor = new RulesEditorModel(service);

        await editor.LoadAsync(CancellationToken.None);
        Assert.Equal(DefaultRules.CategoryIds, editor.Draft.Categories.Select(category => category.Id));

        editor.RestoreDefaults();
        Assert.Equal(DefaultRules.CategoryIds, editor.Draft.Categories.Select(category => category.Id));
        Assert.Equal(DefaultRules.UrgencyIds, editor.Draft.UrgencyLevels.Select(level => level.Id));
    }

    private static JsonFileRulesStore CreateStore(string filePath) =>
        new(
            Options.Create(new RulesOptions { FilePath = filePath }),
            Path.GetTempPath(),
            NullLogger<JsonFileRulesStore>.Instance);

    /// <summary>In-memory store that can be made to fail, standing in for an unwritable file.</summary>
    private sealed class RecordingRulesStore : IRulesStore
    {
        private ClassificationRules _saved = DefaultRules.Create();

        public bool FailOnSave { get; set; }

        public int SaveCount { get; private set; }

        public Task<ClassificationRules> LoadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(_saved.Clone());

        public Task SaveAsync(ClassificationRules rules, CancellationToken cancellationToken)
        {
            if (FailOnSave)
            {
                return Task.FromException(new IOException("Simulated write failure."));
            }

            SaveCount++;
            _saved = rules.Clone();
            return Task.CompletedTask;
        }
    }
}
