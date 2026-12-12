using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Pages;
using DotNetRu.Clients.UI.Pages.Speakers;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Speakers;

public partial class SpeakerDetailsPage : BasePage
{
    private readonly SpeakerModel speaker;

    public SpeakerDetailsPage(SpeakerModel speaker)
    {
        this.speaker = speaker;
        InitializeComponent();
        BindingContext = new SpeakerDetailsViewModel(speaker);
    }

    public override AppPage PageType => AppPage.Speaker;

    private async void OnPhotoTapped(object sender, TappedEventArgs args)
    {
        if (speaker.AvatarURL != null)
        {
            await NavigationService.PushAsync(Navigation, new SpeakerFacePage(speaker.Id, speaker.AvatarURL));
        }
    }
}
