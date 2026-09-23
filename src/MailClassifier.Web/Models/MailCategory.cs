namespace MailClassifier.Web.Models;

/// <summary>
/// A single mail category. The identifier is a fixed technical value and is never editable;
/// the display name and the description are user editable and are shown in Polish.
/// The description is the text sent to the model as the criteria for this option.
/// </summary>
public sealed class MailCategory
{
    public MailCategory()
    {
    }

    public MailCategory(string id, string displayName, string description)
    {
        Id = id;
        DisplayName = displayName;
        Description = description;
    }

    /// <summary>Fixed technical identifier, lowercase English, part of the canonical set.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Editable Polish label shown in the user interface.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Editable Polish description used as the model criteria for this category.</summary>
    public string Description { get; set; } = string.Empty;

    public MailCategory Clone() => new(Id, DisplayName, Description);
}
