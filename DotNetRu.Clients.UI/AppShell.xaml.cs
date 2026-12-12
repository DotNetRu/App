namespace DotNetRu.Clients.UI;

public partial class AppShell : Shell
{
    public AppShell() => InitializeComponent();

    public void ReloadTabs()
    {
        // Rebuild cached pages and localized titles together. Keeping Shell attached
        // preserves Android's bottom bar insets when changing languages.
        var previous = CurrentItem;
        var tabs = new AppTabs();
        tabs.ShowAbout();
        Items.Add(tabs);
        CurrentItem = tabs;
        Items.Remove(previous);
    }
}
