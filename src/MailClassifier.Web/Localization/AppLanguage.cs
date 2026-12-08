using System.Globalization;

namespace MailClassifier.Web.Localization;

public enum AppLanguage
{
    English,
    Polish,
}

public static class AppLanguages
{
    public static AppLanguage Current => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl"
        ? AppLanguage.Polish
        : AppLanguage.English;

    public static string Code(this AppLanguage language) => language == AppLanguage.Polish ? "pl" : "en";
}
