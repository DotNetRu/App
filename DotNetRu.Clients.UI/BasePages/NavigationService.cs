using System.Threading.Tasks;

namespace DotNetRu.Clients.UI.Helpers;

public static class NavigationService
{
    private static bool navigating;

    // All callers run on the UI thread. Ignore a second tap during the push animation.
    public static async Task PushAsync(INavigation navigation, Page page, bool animate = true)
    {
        if (navigating)
        {
            return;
        }

        try
        {
            navigating = true;
            await navigation.PushAsync(page, animate);
        }
        finally
        {
            navigating = false;
        }
    }
}
