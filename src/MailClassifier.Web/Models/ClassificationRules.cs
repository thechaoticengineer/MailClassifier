using MailClassifier.Web.Configuration;
using static MailClassifier.Web.Localization.AppText;

namespace MailClassifier.Web.Models;

/// <summary>
/// The editable classification rules: the standalone instructions for both questions and the
/// editable presentation and criteria texts of the canonical categories and urgency levels.
/// </summary>
public sealed class ClassificationRules
{
    /// <summary>Complete standalone instructions for the mail type question.</summary>
    public string MailTypeInstructions { get; set; } = string.Empty;

    /// <summary>Complete standalone instructions for the urgency question.</summary>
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
    /// Validates the rules and returns the error messages to show to the user.
    /// An empty list means the rules can be saved and used for classification.
    /// </summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(MailTypeInstructions))
        {
            errors.Add(Text("Category instructions are required."));
        }

        if (string.IsNullOrWhiteSpace(UrgencyInstructions))
        {
            errors.Add(Text("Urgency instructions are required."));
        }

        ValidateIds(
            errors,
            Categories.Select(category => category.Id).ToList(),
            DefaultRules.CategoryIds,
            Text("The category list"));

        ValidateIds(
            errors,
            UrgencyLevels.Select(level => level.Id).ToList(),
            DefaultRules.UrgencyIds,
            Text("The urgency list"));

        foreach (var category in Categories)
        {
            if (string.IsNullOrWhiteSpace(category.DisplayName))
            {
                errors.Add(Text("The '{0}' category needs a display name.", category.Id));
            }

            if (string.IsNullOrWhiteSpace(category.Description))
            {
                errors.Add(Text("The '{0}' category needs a description.", category.Id));
            }
        }

        foreach (var level in UrgencyLevels)
        {
            if (string.IsNullOrWhiteSpace(level.DisplayName))
            {
                errors.Add(Text("The '{0}' urgency level needs a display name.", level.Id));
            }

            if (string.IsNullOrWhiteSpace(level.Description))
            {
                errors.Add(Text("The '{0}' urgency level needs a description.", level.Id));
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
            errors.Add(Text("{0} must contain these IDs in order: {1}.", listName, string.Join(", ", expectedIds)));
        }
    }
}
