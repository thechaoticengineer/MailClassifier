using MailClassifier.Web.Configuration;
using MailClassifier.Web.Models;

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

    public RulesEditorModel(RulesService rulesService)
    {
        ArgumentNullException.ThrowIfNull(rulesService);
        _rulesService = rulesService;
    }

    /// <summary>
    /// The edit buffer bound to the form. It is never the instance held by the rules service.
    /// </summary>
    public ClassificationRules Draft { get; private set; } = DefaultRules.Create();

    /// <summary>True once <see cref="LoadAsync"/> has filled the buffer from the rules service.</summary>
    public bool IsLoaded { get; private set; }

    /// <summary>True while a save is in flight; the editor blocks a second save meanwhile.</summary>
    public bool IsSaving { get; private set; }

    /// <summary>Polish validation messages of the last save attempt; empty when the buffer is valid.</summary>
    public IReadOnlyList<string> ValidationErrors { get; private set; } = [];

    /// <summary>Polish confirmation of the last successful action, or null.</summary>
    public string? StatusMessage { get; private set; }

    /// <summary>Polish failure message of the last save attempt, or null.</summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>English technical detail of the last failure, shown under the Polish message.</summary>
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
        Draft = DefaultRules.Create();
        IsLoaded = true;
        ClearMessages();
        StatusMessage = "Przywrócono domyślne teksty w edytorze. Zostaną zapisane dopiero po kliknięciu „Zapisz”.";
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
            ErrorMessage = "Nie zapisano zmian. Popraw pola wymienione poniżej i spróbuj ponownie.";
            return false;
        }

        IsSaving = true;
        try
        {
            await _rulesService.UpdateAsync(Draft, cancellationToken).ConfigureAwait(false);
            StatusMessage = "Zapisano reguły klasyfikacji. Poprzedni wynik został unieważniony.";
            return true;
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "Zapis został przerwany. Wprowadzone zmiany pozostały w edytorze.";
            return false;
        }
        catch (Exception exception)
        {
            // The edit buffer is kept untouched, so the user can retry without retyping anything.
            ErrorMessage = "Nie udało się zapisać reguł do pliku. Wprowadzone zmiany pozostały w edytorze; sprawdź uprawnienia do katalogu danych i spróbuj ponownie.";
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
