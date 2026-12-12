using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.UI.Meetups;

namespace DotNetRu.Clients.UI;

public partial class App : Application
{
    public App()
    {
        LanguageService.Apply(LanguageService.GetCurrentLanguage());
        UserAppTheme = AppTheme.Light;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState activationState)
    {
        var window = new Window(new AppShell());
        window.Resumed += async (_, _) =>
        {
            if (window.Page is Shell { CurrentPage.BindingContext: MeetupDetailsViewModel details })
            {
                await details.RefreshReminderAsync();
            }
        };
        return window;
    }
}
