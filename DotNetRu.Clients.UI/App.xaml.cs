using Xamarin.Forms.Xaml;
using System;
using System.Globalization;

using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.DataStore.Audit.Services;

using Microsoft.AppCenter;
using Microsoft.AppCenter.Analytics;
using Microsoft.AppCenter.Crashes;
using Microsoft.AppCenter.Push;
using Xamarin.Essentials;
using Xamarin.Forms;
using System.Collections.Generic;
using DotNetRu.AppUtils.Logging;
using DotNetRu.AppUtils.Config;

[assembly: XamlCompilation(XamlCompilationOptions.Compile)]

namespace DotNetRu.Clients.UI
{
    public partial class App
    {
        private static ILogger logger;

        public static bool IsAppCtorCalled { get; set; } = false;

        public static bool IsOnStartCalled { get; set; } = false;

        public App()
        {
            VersionTracking.Track();

            var language = LanguageService.GetCurrentLanguage();
            AppResources.Culture = new CultureInfo(language.GetLanguageCode());
           
            if (!IsAppCtorCalled)
            {
                RealmService.InitializeOfflineDatabase();

                IsAppCtorCalled = true;
            }

            this.InitializeComponent();
            this.MainPage = new AppShell();
        }

        // TODO change to SeriLog
        public static ILogger Logger => logger ?? (logger = DependencyService.Get<ILogger>());

        public void SecondOnResume()
        {
            this.OnResume();
        }

        public new void SendOnAppLinkRequestReceived(Uri uri)
        {
            this.OnAppLinkRequestReceived(uri);
        }

        protected override void OnStart()
        {
            if (IsOnStartCalled)
            {
                return;
            }

            // App Center has retired. Do not register iOS devices for its push or telemetry services.
            if (Xamarin.Forms.Device.RuntimePlatform == Xamarin.Forms.Device.iOS)
            {
                IsOnStartCalled = true;
                return;
            }

            var config = AppConfig.GetConfig();

            AppCenter.Start(
                $"ios={config.AppCenteriOSKey};android={config.AppCenterAndroidKey};",
                typeof(Analytics),
                typeof(Crashes),
                typeof(Push));

            Analytics.TrackEvent("AppStarted", new Dictionary<string, string>()
                {
                    {nameof(config.AppCenterAndroidKey), config.AppCenterAndroidKey },
                    {nameof(config.AppCenteriOSKey), config.AppCenteriOSKey },
                    {"TimeZone", TimeZoneInfo.Local.ToSerializedString()}
                });

            IsOnStartCalled = true;
        }

        protected override void OnResume()
        {

        }

        protected override void OnAppLinkRequestReceived(Uri uri)
        {
            base.OnAppLinkRequestReceived(uri);
        }

        protected override void OnSleep()
        {

        }
    }
}
