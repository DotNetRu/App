using System;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Pages.Sessions;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Controls;

public partial class RelatedItems : ResourceDictionary
{
    public RelatedItems() => InitializeComponent();

    private async void OnTalkTapped(object sender, TappedEventArgs args)
    {
        if (sender is View view && args.Parameter is TalkModel talk)
        {
            await NavigationService.PushAsync(view.Navigation, new TalkPage(talk));
        }
    }

    private async void OnLinkTapped(object sender, TappedEventArgs args)
    {
        if (Uri.TryCreate(args.Parameter as string, UriKind.Absolute, out var link))
        {
            await ViewModelBase.OpenBrowserAsync(link);
        }
    }
}
