using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>
/// Holds the current rules in memory for every Blazor circuit. Callers only ever see deep copies,
/// and an update is published after it has been persisted, so a failed write cannot change the
/// rules used for classification.
/// </summary>
public sealed class RulesService
{
    private readonly IRulesStore _store;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ClassificationRules? _current;

    public RulesService(IRulesStore store)
    {
        _store = store;
    }

    /// <summary>Raised after an update has been persisted and published.</summary>
    public event Action? RulesChanged;

    /// <summary>
    /// Returns an independent copy of the current rules, loading them from the store on first use.
    /// </summary>
    public async Task<ClassificationRules> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _current ??= await _store.LoadAsync(cancellationToken).ConfigureAwait(false);
            return _current.Clone();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Persists the given rules and only then replaces the cached snapshot. The caller keeps
    /// ownership of its instance; the service stores a deep copy.
    /// </summary>
    public async Task UpdateAsync(ClassificationRules rules, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var errors = rules.Validate();
        if (errors.Count > 0)
        {
            throw new ArgumentException(
                "The classification rules are not valid and were not saved.",
                nameof(rules));
        }

        var candidate = rules.Clone();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _store.SaveAsync(candidate, cancellationToken).ConfigureAwait(false);
            _current = candidate;
        }
        finally
        {
            _gate.Release();
        }

        RulesChanged?.Invoke();
    }
}
