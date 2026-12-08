using MailClassifier.Web.Configuration;
using MailClassifier.Web.Localization;
using MailClassifier.Web.Models;
using static MailClassifier.Web.Localization.AppText;

namespace MailClassifier.Web.Services;

/// <summary>
/// The non-UI logic of the rules editor: it owns the edit buffer, validates it, restores the
/// defaults into it and commits it through <see cref="RulesService"/>.
///
/// The buffer is always an independent deep copy, so an abandoned edit can never influence a
/// classification, and a failed save keeps both the user's edits and the previously published
/// rules untouched.
/// </summary>
public sealed class RulesEditorModel
{
    private readonly RulesService _rulesService;
    private readonly AppLanguage _language;

    public RulesEditorModel(RulesService rulesService, AppLanguage language = AppLanguage.English)
    {
        ArgumentNullException.ThrowIfNull(rulesService);
        _rulesService = rulesService;
        _language = language;
        Draft = DefaultRules.Create(language);
    }

    /// <summary>
    /// The edit buffer bound to the form. It is never the instance held by the rules service.
    /// </summary>
    public ClassificationRules Draft { get; private set; }

    /// <summary>True once <see cref="LoadAsync"/> has filled the buffer from the rules service.</summary>
    public bool IsLoaded { get; private set; }

    /// <summary>True while a save is in flight; the editor blocks a second save meanwhile.</summary>
    public bool IsSaving { get; private set; }

    /// <summary>Validation messages of the last save attempt; empty when the buffer is valid.</summary>
    public IReadOnlyList<string> ValidationErrors { get; private set; } = [];

    /// <summary>Confirmation of the last successful action, or null.</summary>
    public string? StatusMessage { get; private set; }

    /// <summary>Failure message of the last save attempt, or null.</summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>Technical detail shown below the last error message.</summary>
    public string? ErrorDetail { get; private set; }

    /// <summary>
    /// Fills the edit buffer with the current rules. The rules service hands out deep copies, so
    /// the buffer is already independent of the published snapshot.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Draft = await _rulesService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        IsLoaded = true;
        ClearMessages();
    }

    /// <summary>
    /// Replaces the edit buffer with the seed defaults. Nothing is persisted: the defaults become
    /// the active rules only when the user confirms by saving.
    /// </summary>
    public void RestoreDefaults()
    {
        Draft = DefaultRules.Create(_language);
        IsLoaded = true;
        ClearMessages();
        StatusMessage = Text("Default rules restored in the editor. Select Save to apply them.");
    }

    /// <summary>
    /// Validates the buffer and, when it is usable, persists it through the rules service, which
    /// publishes the new snapshot and raises the rules-changed notification.
    /// Returns true only when the rules were actually written.
    /// </summary>
    public async Task<bool> SaveAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearMessages();

        ValidationErrors = Draft.Validate();
        if (ValidationErrors.Count > 0)
        {
            ErrorMessage = Text("Could not save your changes. Correct the fields below and try again.");
            return false;
        }

        IsSaving = true;
        try
        {
            await _rulesService.UpdateAsync(Draft, cancellationToken).ConfigureAwait(false);
            StatusMessage = Text("Rules saved. Classify the email again to use the updated rules.");
            return true;
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = Text("Save canceled. Your changes are still in the editor.");
            return false;
        }
        catch (Exception exception)
        {
            // The edit buffer is kept untouched, so the user can retry without retyping anything.
            ErrorMessage = Text("Could not save the rules file. Your changes are still in the editor. Check the data directory permissions and try again.");
            ErrorDetail = exception.Message;
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void ClearMessages()
    {
        ValidationErrors = [];
        StatusMessage = null;
        ErrorMessage = null;
        ErrorDetail = null;
    }
}
