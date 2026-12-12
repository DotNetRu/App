using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.ViewModel;

namespace DotNetRu.Clients.UI.Pages.About;

public partial class AboutPage
{
    public AboutPage()
    {
        InitializeComponent();
        BindingContext = new AboutViewModel(Navigation);
    }

    public override AppPage PageType => AppPage.Information;
}
