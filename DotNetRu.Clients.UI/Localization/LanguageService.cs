using System.Globalization;
using DotNetRu.Clients.Portable.Helpers;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI;
using DotNetRu.Clients.UI.Localization;

namespace DotNetRu.Clients.Portable.Services;

public static class LanguageService
{
    public static Language GetCurrentLanguage() => Settings.Default.CurrentLanguage ??
        (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? Language.Russian : Language.English);

    public static void SetCurrentLanguage(Language language)
    {
        Settings.Default.CurrentLanguage = language;
        Apply(language);
        ((AppShell)Shell.Current).ReloadTabs();
    }

    internal static void Apply(Language language)
    {
        var culture = CultureInfo.GetCultureInfo(language == Language.Russian ? "ru-RU" : "en-US");
        AppResources.Culture = culture;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = culture;
    }
}
