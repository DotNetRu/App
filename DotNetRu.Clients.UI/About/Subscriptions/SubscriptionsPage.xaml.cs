using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.ViewModel;

namespace DotNetRu.Clients.UI.Pages.Subscriptions;

public partial class SubscriptionsPage
{
    public SubscriptionsPage()
    {
        InitializeComponent();
        BindingContext = new SubscriptionsViewModel();
    }

    public override AppPage PageType => AppPage.Subscriptions;
}
