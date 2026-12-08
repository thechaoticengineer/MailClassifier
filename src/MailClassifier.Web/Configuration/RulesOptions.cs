using MailClassifier.Web.Localization;

namespace MailClassifier.Web.Configuration;

/// <summary>Configuration of the local rules file, bound from the "Rules" section.</summary>
public sealed class RulesOptions
{
    public const string SectionName = "Rules";
    public const string DefaultFilePath = "data/rules.json";

    /// <summary>
    /// Path of the original shared rules file. Language-specific files use the same path with an
    /// .en.json or .pl.json suffix. Relative paths are resolved against the application content root.
    /// </summary>
    public string FilePath { get; set; } = DefaultFilePath;

    /// <summary>The language that can load the original shared rules as a fallback.</summary>
    public AppLanguage LegacyLanguage { get; set; } = AppLanguage.Polish;
}
