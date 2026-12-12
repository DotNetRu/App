using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.Clients.UI.Pages.Friends;
using DotNetRu.Clients.UI.Pages.Info;
using DotNetRu.Clients.UI.Pages.Subscriptions;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Utils.Helpers;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class AboutViewModel : ViewModelBase
{
    private int selectedLanguage = (int)LanguageService.GetCurrentLanguage();

    public AboutViewModel(INavigation navigation) : base(navigation)
    {
        var archive = OfflineArchive.Default;
        Communities = archive.Meetups.OrderBy(meetup => meetup.StartTime)
            .Select(meetup => meetup.CommunityID)
            .Distinct()
            .Join(archive.Communities, id => id, community => community.Id, (_, community) =>
                new CommunityItem(
                    Resources[community.Name] ?? community.Name,
                    ImageSource.FromResource(OfflineArchive.LogoResource(community.Id), typeof(OfflineArchive).Assembly),
                    new Command(async () => await ExecuteLaunchBrowserAsync(community.VkUrl))))
            .ToArray();

        FriendsCommand = new Command(async () => await NavigationService.PushAsync(Navigation, new FriendsPage()));
        SubscriptionsCommand = new Command(async () => await NavigationService.PushAsync(Navigation, new SubscriptionsPage()));
        TechnologiesCommand = new Command(async () => await NavigationService.PushAsync(Navigation, new TechnologiesUsedPage()));
        HomeCommand = new Command(async () => await ExecuteLaunchBrowserAsync(new Uri("https://dotnet.ru/")));
        IssuesCommand = new Command(async () => await ExecuteLaunchBrowserAsync(AboutThisApp.IssueTracker));
        PrivacyCommand = new Command(async () => await ExecuteLaunchBrowserAsync(AboutThisApp.IosPrivacyPolicy));
        CreditsCommand = new Command(async () => await Shell.Current.DisplayAlertAsync(AppResources.CreatedBy, AppResources.Credits, "OK"));
        CopyAppVersionCommand = new Command(async () =>
        {
            await Clipboard.Default.SetTextAsync(AppVersion);
            await Shell.Current.DisplayAlertAsync(AppResources.Version, AppResources.Copied, "OK");
        });
    }

    public IReadOnlyList<CommunityItem> Communities { get; }
    public ICommand FriendsCommand { get; }
    public ICommand SubscriptionsCommand { get; }
    public ICommand TechnologiesCommand { get; }
    public ICommand HomeCommand { get; }
    public ICommand IssuesCommand { get; }
    public ICommand PrivacyCommand { get; }
    public ICommand CreditsCommand { get; }
    public ICommand CopyAppVersionCommand { get; }

    public string AppVersion => FormatVersion(AppInfo.Current.VersionString, AppInfo.Current.BuildString);
    public bool ShowPrivacy => DeviceInfo.Current.Platform == DevicePlatform.iOS;
    public string[] Languages { get; } = ["Русский", "English"];

    public static string FormatVersion(string version, string build)
    {
        var groups = build.Chunk(4).Select(chars => new string(chars));
        var display = $"{version} ({string.Join(".", groups)})";
        if (long.TryParse(build, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) &&
            seconds >= DateTimeOffset.MinValue.ToUnixTimeSeconds() && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
        {
            var timestamp = DateTimeOffset.FromUnixTimeSeconds(seconds).ToLocalTime();
            display += $", {timestamp.ToString("g", AppResources.Culture)}";
        }

        return display;
    }

    public int SelectedLanguage
    {
        get => selectedLanguage;
        set
        {
            if (value >= 0 && value < Languages.Length && SetProperty(ref selectedLanguage, value))
            {
                // The native picker still uses its view after updating SelectedIndex.
                // Rebuilding tabs in that callback disconnects the picker too early.
                Shell.Current.Dispatcher.Dispatch(() => LanguageService.SetCurrentLanguage((Language)value));
            }
        }
    }
}

public sealed record CommunityItem(string Name, ImageSource Logo, ICommand OpenCommand);
