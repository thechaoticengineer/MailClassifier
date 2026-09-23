using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>Durable storage of the editable classification rules.</summary>
public interface IRulesStore
{
    /// <summary>
    /// Loads the rules. A missing, unreadable or malformed store yields the seed defaults instead
    /// of an exception. The returned rules always use the canonical identifiers and order.
    /// </summary>
    Task<ClassificationRules> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Persists the rules so that they survive a restart.</summary>
    Task SaveAsync(ClassificationRules rules, CancellationToken cancellationToken);
}
