using System.Globalization;

namespace Clickwright.Core.Settings;

public static class LanguageDetector
{
    public static AppLanguage FromCulture(CultureInfo culture)
    {
        var code = culture.TwoLetterISOLanguageName;

        if (code == "de")
        {
            return AppLanguage.German;
        }

        if (code == "ru")
        {
            return AppLanguage.Russian;
        }

        if (code == "uk")
        {
            return AppLanguage.Ukrainian;
        }

        return AppLanguage.English;
    }
}