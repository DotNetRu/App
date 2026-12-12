using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Speakers;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Pages.Sessions;

public partial class TalkPage : ContentPage
{
    public TalkPage(TalkModel talk)
    {
        InitializeComponent();
        BindingContext = new TalkViewModel(Navigation, talk);
    }

    private async void OnSpeakerTapped(object sender, TappedEventArgs args)
    {
        if (args.Parameter is SpeakerModel speaker)
        {
            await NavigationService.PushAsync(Navigation, new SpeakerDetailsPage(speaker));
        }
    }
}
