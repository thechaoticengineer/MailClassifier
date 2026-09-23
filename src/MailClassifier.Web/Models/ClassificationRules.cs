using MailClassifier.Web.Configuration;

namespace MailClassifier.Web.Models;

/// <summary>
/// The editable classification rules: the standalone instructions for both questions and the
/// editable presentation and criteria texts of the canonical categories and urgency levels.
/// </summary>
public sealed class ClassificationRules
{
    /// <summary>Complete standalone Polish instructions for the mail type question.</summary>
    public string MailTypeInstructions { get; set; } = string.Empty;

    /// <summary>Complete standalone Polish instructions for the urgency question.</summary>
    public string UrgencyInstructions { get; set; } = string.Empty;

    public List<MailCategory> Categories { get; set; } = [];

    public List<UrgencyLevel> UrgencyLevels { get; set; } = [];

    /// <summary>Creates a deep copy so the editor can never mutate a published snapshot.</summary>
    public ClassificationRules Clone() => new()
    {
        MailTypeInstructions = MailTypeInstructions,
        UrgencyInstructions = UrgencyInstructions,
        Categories = Categories.Select(category => category.Clone()).ToList(),
        UrgencyLevels = UrgencyLevels.Select(level => level.Clone()).ToList(),
    };

    /// <summary>
    /// Validates the rules and returns the Polish error messages to show to the user.
    /// An empty list means the rules can be saved and used for classification.
    /// </summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(MailTypeInstructions))
        {
            errors.Add("Instrukcja rozpoznawania typu wiadomości nie może być pusta.");
        }

        if (string.IsNullOrWhiteSpace(UrgencyInstructions))
        {
            errors.Add("Instrukcja oceny pilności nie może być pusta.");
        }

        ValidateIds(
            errors,
            Categories.Select(category => category.Id).ToList(),
            DefaultRules.CategoryIds,
            "Lista kategorii");

        ValidateIds(
            errors,
            UrgencyLevels.Select(level => level.Id).ToList(),
            DefaultRules.UrgencyIds,
            "Lista poziomów pilności");

        foreach (var category in Categories)
        {
            if (string.IsNullOrWhiteSpace(category.DisplayName))
            {
                errors.Add($"Kategoria „{category.Id}” musi mieć nazwę.");
            }

            if (string.IsNullOrWhiteSpace(category.Description))
            {
                errors.Add($"Kategoria „{category.Id}” musi mieć opis.");
            }
        }

        foreach (var level in UrgencyLevels)
        {
            if (string.IsNullOrWhiteSpace(level.DisplayName))
            {
                errors.Add($"Poziom pilności „{level.Id}” musi mieć nazwę.");
            }

            if (string.IsNullOrWhiteSpace(level.Description))
            {
                errors.Add($"Poziom pilności „{level.Id}” musi mieć opis.");
            }
        }

        return errors;
    }

    private static void ValidateIds(
        List<string> errors,
        IReadOnlyList<string> actualIds,
        IReadOnlyList<string> expectedIds,
        string listName)
    {
        if (!actualIds.SequenceEqual(expectedIds, StringComparer.Ordinal))
        {
            errors.Add($"{listName} musi zawierać dokładnie te identyfikatory, w tej kolejności: {string.Join(", ", expectedIds)}.");
        }
    }
}
