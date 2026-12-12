using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using AndroidX.Core.View;

namespace DotNetRu.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
        ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnResume()
    {
        base.OnResume();
        UpdateStatusBar();
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        UpdateStatusBar();
    }

    private void UpdateStatusBar()
    {
        if (Window != null)
        {
            WindowCompat.GetInsetsController(Window, Window.DecorView)?.AppearanceLightStatusBars = false;
        }
    }
}
