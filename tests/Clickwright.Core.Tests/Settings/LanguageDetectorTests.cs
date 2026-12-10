using System.Globalization;
using Clickwright.Core.Settings;
using Xunit;

namespace Clickwright.Core.Tests.Settings;

public sealed class LanguageDetectorTests
{
    [Theory]
    [InlineData("de-DE", AppLanguage.German)]
    [InlineData("ru-RU", AppLanguage.Russian)]
    [InlineData("uk-UA", AppLanguage.Ukrainian)]
    [InlineData("en-US", AppLanguage.English)]
    [InlineData("fr-FR", AppLanguage.English)]
    public void Picks_the_language_of_the_culture(string culture, AppLanguage expected) => Assert.Equal(expected, LanguageDetector.FromCulture(CultureInfo.GetCultureInfo(culture)));
}