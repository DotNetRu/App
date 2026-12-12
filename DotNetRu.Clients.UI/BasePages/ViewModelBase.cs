using System;
using System.Threading.Tasks;
using System.Windows.Input;
using DotNetRu.AppUtils.Logging;
using DotNetRu.Clients.Portable.Helpers;
using MvvmHelpers;

namespace DotNetRu.Clients.Portable.ViewModel;

public class ViewModelBase(INavigation navigation = null) : BaseViewModel
{
    private ICommand launchBrowserCommand;

    public LocalizedResources Resources { get; } = new();

    public ICommand LaunchBrowserCommand => launchBrowserCommand ??= new Command<Uri>(
        async link => await ExecuteLaunchBrowserAsync(link));

    protected internal INavigation Navigation { get; } = navigation;

    public Task ExecuteLaunchBrowserAsync(Uri link) => OpenBrowserAsync(link);

    public static async Task OpenBrowserAsync(Uri link)
    {
        if (link is not { IsAbsoluteUri: true, Scheme: "https" or "http" })
        {
            return;
        }

        try
        {
            await Browser.Default.OpenAsync(link, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception exception)
        {
            DotNetRuLogger.Report(exception);
        }
    }
}
