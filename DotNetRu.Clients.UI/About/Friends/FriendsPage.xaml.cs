using System.Linq;
using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Helpers;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Clients.UI.Pages.Friends;

public partial class FriendsPage
{
    public FriendsPage()
    {
        InitializeComponent();
        BindingContext = new FriendsViewModel();
    }

    public override AppPage PageType => AppPage.Friends;

    private async void OnFriendSelected(object sender, SelectionChangedEventArgs args)
    {
        if (args.CurrentSelection.FirstOrDefault() is FriendModel friend)
        {
            ((CollectionView)sender).SelectedItem = null;
            await NavigationService.PushAsync(Navigation, new FriendDetailsPage(friend));
        }
    }
}
