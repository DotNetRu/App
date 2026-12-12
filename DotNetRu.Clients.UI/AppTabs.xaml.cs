namespace DotNetRu.Clients.UI;

public partial class AppTabs : TabBar
{
    public AppTabs() => InitializeComponent();

    public void ShowAbout() => CurrentItem = AboutTab;
}
