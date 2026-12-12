using DotNetRu.Clients.Portable.ViewModel;

namespace DotNetRu.Clients.UI.Pages.Subscriptions;

public partial class SubscriptionsPage
{
    public SubscriptionsPage()
    {
        InitializeComponent();
        BindingContext = new SubscriptionsViewModel();
    }
}
