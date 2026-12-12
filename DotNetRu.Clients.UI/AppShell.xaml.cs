namespace DotNetRu.Clients.UI;

public partial class AppShell : Shell
{
    public AppShell(bool showAbout = false)
    {
        InitializeComponent();
        if (showAbout)
        {
            TabBar.CurrentItem = AboutTab;
        }
    }
}
