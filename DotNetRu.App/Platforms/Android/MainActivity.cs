using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace DotNetRu.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
        ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Window != null)
        {
            WindowCompat.GetInsetsController(Window, Window.DecorView)?.AppearanceLightStatusBars = false;
        }
    }
}
