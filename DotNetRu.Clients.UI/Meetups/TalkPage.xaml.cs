using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Speakers;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Pages.Sessions;

public partial class TalkPage : BasePage
{
    public TalkPage(TalkModel talk)
    {
        InitializeComponent();
        BindingContext = new TalkViewModel(Navigation, talk);
    }

    public override AppPage PageType => AppPage.Talk;

    private async void OnSpeakerTapped(object sender, TappedEventArgs args)
    {
        if (args.Parameter is SpeakerModel speaker)
        {
            await NavigationService.PushAsync(Navigation, new SpeakerDetailsPage(speaker));
        }
    }
}
