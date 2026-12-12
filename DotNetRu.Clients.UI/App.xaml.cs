using DotNetRu.Clients.Portable.Services;

namespace DotNetRu.Clients.UI;

public partial class App : Application
{
    public App()
    {
        LanguageService.Apply(LanguageService.GetCurrentLanguage());
        UserAppTheme = AppTheme.Light;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState activationState) => new(new AppShell());
}
