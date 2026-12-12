using System.Linq;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.Speakers;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Pages.Speakers;

public partial class SpeakersPage : ContentPage
{
    public SpeakersPage()
    {
        InitializeComponent();
        BindingContext = new SpeakersViewModel();
    }

    private async void OnSelected(object sender, SelectionChangedEventArgs args)
    {
        if (args.CurrentSelection.FirstOrDefault() is SpeakerModel speaker)
        {
            ((CollectionView)sender).SelectedItem = null;
            if (Search.IsFocused)
            {
                await Search.HideSoftInputAsync(default);
                Search.Unfocus();
            }
            await NavigationService.PushAsync(Navigation, new SpeakerDetailsPage(speaker));
        }
    }
}
