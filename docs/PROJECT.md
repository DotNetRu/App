# DotNetRu project guide

DotNetRu is the Russian and English app for the DotNetRu .NET user groups. It provides News, Speakers, Meetups and About. The archive is bundled and remains navigable when the live VK feed is unreachable.

## Mobile

Open [DotNetRuApp.sln](../DotNetRuApp.sln). See [setup and tests](../Tools/MAUI.md), [Android](../Tools/Android-local.md), [iOS](../Tools/iOS-local.md) and [the verification record](MAUI-VERIFICATION.md).

| Area | Entry points |
| --- | --- |
| Native host | [MauiProgram](../DotNetRu.App/MauiProgram.cs) registers the feed and platform calendar services. [Platforms](../DotNetRu.App/Platforms) holds Android startup, the iOS scene delegate, permissions, native reminders and privacy manifest. [Project settings](../DotNetRu.App/DotNetRu.App.csproj) preserve Android `com.dotnetru.droid` and iOS `com.pfedotovsky.dotnetru`. |
| Shared UI | [App](../DotNetRu.Clients.UI/App.xaml.cs) creates the window. [AppShell](../DotNetRu.Clients.UI/AppShell.xaml.cs) hosts the four [localized tabs](../DotNetRu.Clients.UI/AppTabs.xaml). The existing feature folders contain MAUI XAML, code-behind and view models. Lists use CollectionView. Each detail page has one scroll container. |
| Language and upgrades | [LanguageService](../DotNetRu.Clients.UI/Localization/LanguageService.cs) applies culture and recreates the tabs inside the current Shell. [Settings](../DotNetRu.Clients.UI/Helpers/Settings.cs) reads CurrentLanguage and CommunitySubscriptions through the unscoped preference store. [FeedPreferences](../DotNetRu.Mobile.Core/Feed/FeedPreferences.cs) preserves VK value 1, limits and empty choices. |
| Local archive | [OfflineArchive](../DotNetRu.Mobile.Core/Archive/OfflineArchive.cs) opens embedded DotNetRuOffline.json, preserves source order and reconstructs links by ID. The core links plain model sources and original images. Use [the export runbook](../Tools/ArchiveExport/README.md) to refresh the snapshot. |
| News | [AppConfig](../DotNetRu.AppUtils/Config/AppConfig.cs) reads the feed endpoint from its own assembly. [VkontakteService](../DotNetRu.Mobile.Core/Feed/VkontakteService.cs) requests the common PascalCase feed, then filters, limits and searches locally. Runtime logging omits requests and personal data. |
| Reminders | [CalendarReminders](../DotNetRu.Mobile.Core/Calendar/CalendarReminders.cs) recovers calendar IDs independently of WasCalendarUsed. [CalendarService](../DotNetRu.Clients.UI/News/CalendarService.cs) supplies localized status messages. The native adapters use Calendar Provider and EventKit. |
| Tests | [Portable checks](../DotNetRu.Mobile.Tests) cover the archive, calendar and feed. [View-model checks](../DotNetRu.ViewModel.Tests) load the actual MAUI library, both languages, config and preferences. |

The archive uses [Audit revision 3173074](https://github.com/DotNetRu/Audit/commit/31730746194b983558b1a10c1e2e6bc799978e07) and contains 208 meetups through Встреча SpbDotNet №123 on 10 December 2026. Each launch uses the packaged snapshot. Existing device Realm files are left untouched. The [iOS privacy policy](PRIVACY-iOS.md) covers the public feed, remote images, links and optional calendars.

## Services and source archive

[DotNetRuBackend.sln](../DotNetRuBackend.sln) retains the .NET 7 [app service](../DotNetRu.AppService), [Realm generation endpoint](../DotNetRu.AppService/Controllers/RealmController.cs) and [Audit importer](../RealmUpdateLibrary). The [VK feed service](../DotNetRu.FeedService) runs on .NET 10 with a development mock and Object Storage cache. Follow [its guide](../Tools/FeedService.md). The old server-side push sender needs a separate provider migration before any future mobile push rollout.

The [original Realm](../DotNetRu.DataStore.Audit/DotNetRuOffline.realm) and legacy models remain available to desktop tooling. The .NET Core 3.1 [console check](../DotNetRu.RealmTests) opens a disposable copy. The mobile graph excludes Realm, Fody and the old App Center SDKs.

## Migration references

Use `2a010ae` to reproduce the Xamarin client. The old MAUI branches `08092ea` and `95c1728` are historical references. Keep `~/Projects/App` read-only. The MAUI host carries forward the iOS 2.4.0 scene, calendar and privacy changes at `b6b7ec4`.
