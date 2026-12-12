using System.Linq;
using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.Clients.UI.News;
using DotNetRu.Clients.UI.Pages.Sessions;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Pages.Meetups;

public partial class MeetupsPage : BasePage
{
    private readonly CalendarService calendar;

    public MeetupsPage(CalendarService calendar)
    {
        this.calendar = calendar;
        InitializeComponent();
        BindingContext = new MeetupsViewModel();
    }

    public override AppPage PageType => AppPage.Meetups;

    private async void OnSelected(object sender, SelectionChangedEventArgs args)
    {
        if (args.CurrentSelection.FirstOrDefault() is MeetupModel meetup)
        {
            ((CollectionView)sender).SelectedItem = null;
            await NavigationService.PushAsync(Navigation, new MeetupDetailsPage(meetup, calendar));
        }
    }
}
