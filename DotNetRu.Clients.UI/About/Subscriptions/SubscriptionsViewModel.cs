using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Mobile.Core.Feed;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class SubscriptionsViewModel : ViewModelBase
{
    private readonly Helpers.Settings settings;

    public SubscriptionsViewModel(Helpers.Settings settings = null, Func<string, Task> displayMessage = null)
    {
        this.settings = settings ?? Helpers.Settings.Default;
        displayMessage ??= message => Shell.Current.DisplayAlertAsync(AppResources.Subscriptions, message, "OK");
        var subscriptions = this.settings.CommunitySubscriptions;
        if (subscriptions.Count == 0)
        {
            // Let users opt back in without rewriting their stored empty choice.
            subscriptions = FeedPreferences.Defaults(OfflineArchive.Default.Communities);
            foreach (var subscription in subscriptions)
            {
                subscription.IsSelected = false;
            }
        }

        SubscriptionItems = CreateItems(subscriptions);
        SaveSubscriptionsCommand = new Command(async () =>
        {
            this.settings.CommunitySubscriptions = SubscriptionItems.Select(item => item.Model).ToList();
            await displayMessage(AppResources.SubscriptionsSavedMessage);
        });

        ResetSubscriptionsCommand = new Command(async () =>
        {
            var defaults = FeedPreferences.Defaults(OfflineArchive.Default.Communities);
            this.settings.CommunitySubscriptions = defaults;
            SubscriptionItems = CreateItems(defaults);
            OnPropertyChanged(nameof(SubscriptionItems));
            await displayMessage(AppResources.SubscriptionsResetedMessage);
        });
    }

    public IReadOnlyList<SubscriptionItemViewModel> SubscriptionItems { get; private set; }
    public ICommand SaveSubscriptionsCommand { get; }
    public ICommand ResetSubscriptionsCommand { get; }

    private IReadOnlyList<SubscriptionItemViewModel> CreateItems(IEnumerable<SubscriptionModel> subscriptions) =>
        subscriptions.Select(item => new SubscriptionItemViewModel(item,
            Resources[item.Community.Name] ?? item.Community.City ?? item.Community.Name,
            new Command(async () => await ExecuteLaunchBrowserAsync(item.Community.VkUrl ??
                new Uri($"https://vk.com/{Uri.EscapeDataString(item.Community.Name)}"))))).ToArray();
}
