# Migrate the DotNetRu Android and iOS client to .NET MAUI 11

Draft for `codex/maui-mobile` → `develop`. This is a local review description.

## Changes

* Use one ARM64-capable host for `com.dotnetru.droid` and `com.pfedotovsky.dotnetru`. Convert the existing shared UI library in place. Retain four Shell tabs, English and Russian, the VK feed, subscriptions, calendar reminders, native sharing and the linked archive pages.
* Replace on-device Realm initialization with a deterministic read-only snapshot of the existing Audit archive. Keep the original file, models, backend and refresh tooling. Rebuild backlinks locally. Opening the archive requires no network or data migration.
* Carry forward the iOS 2.4.0 scene lifecycle, light appearance, calendar prompts, iPad declarations, privacy manifest, About link and production feed configuration. Strip mobile App Center initialization, credentials, legacy receivers and the pre-build script. Keep the backend sender for a separate provider migration.
* Remove the Xamarin platform projects and obsolete Forms controls and routes. The reachability audit and test evidence are in [the migration log](MAUI-VERIFICATION.md).

## Compatibility and rollout

**Minimum OS versions increase from API 21 to 24 and iOS 10 to 15.0.** Existing installs on older versions cannot upgrade. Version 2.4.0 build 1797074854 is a local test value. Confirm the production version codes and signing identities with the stores before distribution. The release work was reviewed at `6caadf4`. No store metadata changes are included.

The app reads the original preference keys. It retains VK selections, limits and empty choices, removes non-VK rows and checks an existing reminder ID even if the historical usage flag is missing. It never opens or changes an installed Realm file. For a pre-distribution rollback, restore the client from `2a010ae03dfa16e1219205fe7f5726f876b1a982`. A store rollback requires a new signed build with an acceptable version code.

## Review and testing

Follow [setup and test commands](../Tools/MAUI.md), [Android](../Tools/Android-local.md), [iOS](../Tools/iOS-local.md) and [snapshot verification](../Tools/ArchiveExport/README.md).

| Check | Pixel 5 API 33 | iPhone 17 iOS 26.5 and 27.2 |
| --- | --- | --- |
| Clean builds and launches | Debug and Release on ARM64 | Debug and Release on ARM64 |
| Upgrade over Xamarin | Same test key, Russian and all 15 VK entries retained | Translated 26.5 Xamarin → ARM64 MAUI, Russian and all 15 VK entries retained |
| Archive with unreachable feed | Airplane mode, Wi-Fi and data off | Managed HTTP test handler with a process-only failed proxy |
| News, Speakers, Meetups and About | Live posts, Cyrillic search, photos, Friends, languages, version and native share | Live posts, Cyrillic search, photos, Friends, languages, privacy document and native share |
| Calendar | Denial, no writable calendar, add, 60 min, lookup, external deletion and removal | EventKit on 27.2, denial, full access, add, 60 min, lookup and removal |
| Device lifecycle | Cold launch, relaunch, background, landscape and portrait | Cold launch and rotation on both, resume on 27.2 |

The iPad Air 11-inch simulator on iOS 26.5 rendered News, Meetups, meetup details, the talk and speaker. [Landscape talk](maui-screenshots/ipad-talk.png) and [upgrade preferences](maui-screenshots/ios-upgrade.png) are included for review.

The portable tests cover the source hash, record and link counts, malformed time ranges, missing venues, preferences, both VK communities, errors and recovery. The UI tests run the actual shared view models in Russian and English. Source export and the separate desktop Realm reader use the x64 legacy runtime. See the [verification record](MAUI-VERIFICATION.md) for individual results, limitations and screenshot names.

## Before distribution

* Test signed upgrades on physical Android and iPhone devices, physical iPad layouts and real calendar synchronization. Confirm alert delivery with a future event. Simulator checks used disposable historical events.
* Check Android browser destinations after browser setup. The iOS simulator opened the venue map, slides, privacy policy and speaker profile. No shares were sent. Physical-device permission changes and store review are outstanding.
* Remote push, analytics and crash reporting are disabled. Reintroducing those services requires separate provider, privacy and backend work. The client does not request notification permission.
