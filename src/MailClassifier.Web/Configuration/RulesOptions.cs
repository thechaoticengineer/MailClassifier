namespace MailClassifier.Web.Configuration;

/// <summary>Configuration of the local rules file, bound from the "Rules" section.</summary>
public sealed class RulesOptions
{
    public const string SectionName = "Rules";

    /// <summary>
    /// Path of the JSON file holding the editable rules. A relative path is resolved against the
    /// application content root.
    /// </summary>
    public string FilePath { get; set; } = "data/rules.json";
}
