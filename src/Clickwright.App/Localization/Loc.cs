using System.Globalization;
using System.Windows;
using Clickwright.Core.Settings;

namespace Clickwright.App.Localization;

public static class Loc
{
    private static readonly List<ResourceDictionary> Added = [];

    public static AppLanguage Current { get; private set; } = AppLanguage.English;

    public static event Action? Changed;

    public static void Use(AppLanguage language)
    {
        var merged = Application.Current.Resources.MergedDictionaries;

        foreach (var dictionary in Added)
        {
            merged.Remove(dictionary);
        }

        Added.Clear();

        Add(AppLanguage.English);

        if (language != AppLanguage.English)
        {
            Add(language);
        }

        Current = language;
        Changed?.Invoke();
    }

    public static string Get(string key) =>
        Application.Current.TryFindResource(key) as string ?? key;

    public static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    private static void Add(AppLanguage language)
    {
        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"/Clickwright.App;component/Languages/{language}.xaml", UriKind.Relative)
        };

        Application.Current.Resources.MergedDictionaries.Add(dictionary);
        Added.Add(dictionary);
    }
}