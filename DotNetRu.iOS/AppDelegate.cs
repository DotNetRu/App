namespace DotNetRu.iOS
{
    using System;
    using System.ComponentModel;

    using CoreSpotlight;
    using DotNetRu.Clients.UI;
    using DotNetRu.iOS.Renderers;
    using FFImageLoading.Forms.Platform;
    using FFImageLoading.Transformations;
    using FormsToolkit.iOS;
    using Foundation;
    using ImageCircle.Forms.Plugin.iOS;
    using UIKit;
    using Xamarin.Forms;
    using Xamarin.Forms.Platform.iOS;

    [Register("AppDelegate")]
    public partial class AppDelegate : FormsApplicationDelegate
    {
        public override bool FinishedLaunching(UIApplication uiApplication, NSDictionary launchOptions)
        {
            Forms.Init();
            InitializeDependencies();
            this.LoadApplication(new App());
            InitializeThemeColors();

            // Forms builds the root controller in base.FinishedLaunching. Wait for the scene's window.
            return true;
        }

        internal UIWindow ConnectWindow(UIWindowScene scene)
        {
            if (this.Window == null)
            {
                this.Window = new UIWindow(scene);
                base.FinishedLaunching(UIApplication.SharedApplication, null);
            }
            else
            {
                // A disconnected scene can return while the Forms app is still running.
                this.Window.WindowScene = scene;
                this.Window.MakeKeyAndVisible();
            }

            return this.Window;
        }

        private static void InitializeDependencies()
        {
            Toolkit.Init();

            ImageCircleRenderer.Init();
            NonScrollableListViewRenderer.Initialize();
            SelectedTabPageRenderer.Initialize();

            CachedImageRenderer.Init();

            // this is needed to tell linker to keep this type. See https://github.com/luberda-molinet/FFImageLoading/issues/462
            var ignore = new CircleTransformation();

            // this is needed to tell linker to keep this type
            var dummy = new DateTimeOffsetConverter();
        }

        private static void InitializeThemeColors()
        {
            // Set up appearance after loading theme resources in App.xaml
            var primaryColor = ((Color)Xamarin.Forms.Application.Current.Resources["Primary"]).ToUIColor();
            UINavigationBar.Appearance.BarTintColor =
                ((Color)Xamarin.Forms.Application.Current.Resources["BarBackgroundColor"]).ToUIColor();
            UINavigationBar.Appearance.TintColor = primaryColor; // Tint color of button items
            UIBarButtonItem.Appearance.TintColor = primaryColor; // Tint color of button items
            UITabBar.Appearance.TintColor = primaryColor;
            UISwitch.Appearance.OnTintColor = primaryColor;
            UIAlertView.Appearance.TintColor = primaryColor;

            UIView.AppearanceWhenContainedIn(typeof(UIAlertController)).TintColor = primaryColor;
            UIView.AppearanceWhenContainedIn(typeof(UIActivityViewController)).TintColor = primaryColor;
        }
    }

    [Register("SceneDelegate")]
    public sealed class SceneDelegate : UIWindowSceneDelegate
    {
        public override UIWindow Window { get; set; }

        private static AppDelegate AppDelegate => (AppDelegate)UIApplication.SharedApplication.Delegate;

        public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions connectionOptions)
        {
            this.Window = AppDelegate.ConnectWindow((UIWindowScene)scene);
            // Xamarin.iOS can return null for both sets on an ordinary launch.
            this.OpenUrlContexts(scene, connectionOptions?.UrlContexts);
            var activities = connectionOptions?.UserActivities;
            if (activities == null)
            {
                return;
            }

            foreach (NSUserActivity activity in activities)
            {
                this.ContinueUserActivity(scene, activity);
            }
        }

        public override void DidBecomeActive(UIScene scene)
        {
            AppDelegate.OnActivated(UIApplication.SharedApplication);
        }

        public override void WillResignActive(UIScene scene)
        {
            AppDelegate.OnResignActivation(UIApplication.SharedApplication);
        }

        public override void OpenUrlContexts(UIScene scene, NSSet<UIOpenUrlContext> urlContexts)
        {
            if (urlContexts == null)
            {
                return;
            }

            foreach (UIOpenUrlContext context in urlContexts)
            {
                OpenLink(context.Url?.AbsoluteString);
            }
        }

        public override void DidUpdateUserActivity(UIScene scene, NSUserActivity userActivity)
        {
            this.ContinueUserActivity(scene, userActivity);
        }

        public override void ContinueUserActivity(UIScene scene, NSUserActivity userActivity)
        {
            switch (userActivity.ActivityType)
            {
                case "NSUserActivityTypeBrowsingWeb":
                    OpenLink(userActivity.WebPageUrl?.AbsoluteString);
                    break;
                case "com.apple.corespotlightitem":
                    OpenLink(userActivity.UserInfo?[CSSearchableItem.ActivityIdentifier]?.ToString());
                    break;
                default:
                    OpenLink(userActivity.UserInfo?["link"]?.ToString());
                    break;
            }
        }

        private static void OpenLink(string link)
        {
            if (Uri.TryCreate(link, UriKind.Absolute, out var uri))
            {
                ((App)Xamarin.Forms.Application.Current).SendOnAppLinkRequestReceived(uri);
            }
        }
    }
}
