using System.Globalization;
using System.Resources;

namespace MailClassifier.Web.Localization;

public static class AppText
{
    private static readonly ResourceManager Translations = new(typeof(AppText));

    public static string Text(string english, params object?[] arguments)
    {
        var template = AppLanguages.Current == AppLanguage.Polish
            ? Translations.GetString(english, CultureInfo.CurrentUICulture) ?? english
            : english;

        return arguments.Length == 0 ? template : string.Format(CultureInfo.CurrentCulture, template, arguments);
    }
}
