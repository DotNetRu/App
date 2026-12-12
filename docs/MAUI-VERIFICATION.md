# DotNetRu mobile migration log

Worktree `89f5/DotNetRu-Mobile`, local branch `codex/maui-mobile`, target `develop`. Baseline and rollback reference `2a010ae03dfa16e1219205fe7f5726f876b1a982`. No distribution or remote changes.

## 1. Host and baseline

On 12 December 2026 the linked checkout started clean and detached at the baseline. Switched to the existing branch. Compared `release/2.4.0` at `6caadf4`, including `b6b7ec4` and the corrected Russian wording since `d41e84c`. Carried over the release privacy file, About destination, calendar purpose strings, phone and tablet orientations, scene lifecycle and light appearance. Local build 1797074854 increments the observed release plist build 1797074853. Store versions need separate confirmation. The new minima are Android 24 (was 21) and iOS 15 (was 10 on develop).

The original projects are reproducible with `git archive 2a010ae` and the two runbooks at that revision. Captured a separate source copy under ignored `.migration/baseline`. Ran the recipes with SDK 7.0.203 and Mono MSBuild. Output and captures live under `.migration`. The appcenter script was never used.

Selected Pixel 5 AVD `pixel_5_-_api_33` on `emulator-5554` and DotNetRu iPhone 17 iOS 26.5 `54112692-4BF1-4100-AA8F-B255B2070625`. Other simulators are out of scope. First boot failed with a launchd timeout under memory pressure. Check subsequent results below.

### Reachability inventory at 2a010ae

The 30 XAML files include 16 pages. Shell roots are News, Speakers, Meetups and About. The active pushes are speaker details, speaker face, meetup details, talk, Friends, friend details, technologies and subscriptions. Talk and speaker details can link back to each other. The remaining 14 XAML files are the application, Shell and supporting templates, headers and controls. The 16 view model files include the Shell, shared base, menu and feature logic, notifications and feedback.

* No construction or Shell route for ConferenceFeedbackPage, FeedbackPage or FilterSessionsPage. Talk feedback is commented out and the conference and talk feedback feature flags are false. No session filter trigger is exposed.
* SocialPostImagePage has no constructor call. There is no active image navigation subscriber. News shows attached images inline. The old NotificationsViewModel has no rendered page.
* Android filters name the literal TODO host. AppLinks initialization and speaker indexing are commented out. App.OnAppLinkRequestReceived only calls its base. The release preserves iOS scheme registration but has no in-app routing logic. The release also removes shortcut processing and the background fetch stub.
* Replaced platform list sizing/selection effects with CollectionView and small bindable sections, native Shell tabs and clipped images. Removed remote analytics, crash and push paths from the client. A remote notification replacement needs a separate sender, provider, credentials and physical-device tests. Calendar reminders remain local.

## 2. Archive and first launch

* Host `785f5bd`, UI library `877fa8c`. Both Xamarin builds completed (9 Android warnings and 59 iOS warnings). Android baseline screenshots under `.migration/screenshots/android/baseline-*.png` show all tabs and the first meetup, talk, subscription editor and language change. Both native MAUI targets restored with the pinned SDK. iOS debug simulator binary is Mach-O arm64 with the original identifier. First package inspection caught a missing privacy file. Added explicit BundleResource and verified Debug and Release contents.
* Export `df438f8`, tests `15dae1f`, desktop integration `56c3ebf`. See [the reproduction commands](../Tools/ArchiveExport/README.md). Two exports and the independent source check matched. SHA-256 `0ab6e98a43e7e29361961026447688fe52448ae718a8514f87f267a8130dde84` of the Realm gives snapshot `cfc77f919531a8291c6f873a86bd105c75d71f7dcde9dc0cb8ac192321d534d4`. Deliberately changing a disposable copy triggered the expected test failure. The original stayed unchanged. Rosetta .NET Core 3.1.32 console checks passed, including disposal of the copy.
* `Tools/maui.sh run --project ../DotNetRu.Mobile.Tests -c Release` checked 204 meetups, 474 sessions, 474 talks, 303 speakers, 81 venues, 53 friends and 14 communities. Also checked 241 meetup/friend, 547 talk/speaker and 11 related links, the missing venue and logo cases, and original invalid timestamps.
* Pixel upgrade with `adb -s emulator-5554 install -r` preserved first install time (12:48:44). Android uses a different default debug keystore from Xamarin. Verified matching signing certificate using the Xamarin test key. Xamarin saved Russian, 15 VK entries, DotNetRu limit 60 and Moscow disabled. Added synthetic non-VK and calendar ID fixtures in the test app's preferences before the upgrade. MAUI removed the non-VK row, retained all 15 VK entries and preserved CalendarID, WasCalendarUsed=false and calendar_SpbDotNet-86. These synthetic values test retention only.
* The first Android detail push failed because OnAppearing ran before window attachment. Moved resume handling to CreateWindow. In airplane mode with Wi-Fi and data off the repaired app cold-launched, showed a retry state, opened SpbDotNet №119 dated 27 May 2026, its Heartbeat talk and Александр Илларионов. Restored connectivity. Evidence in `.migration/screenshots/android/Debug-offline-*.png`.

## 3–5. Shared features and device checks

* News and subscriptions `e205cf9`, screens `b79279e`, real view-model tests `19926c6`. The client and Tools/check-feed.py received 3 posts from the mock and 20 live posts from both groups. Existing feed tests passed all five groups. Mobile tests cover attachments, 503, offline retry, cancellation, disabled and empty choices. `Tools/maui.sh run --project ../DotNetRu.ViewModel.Tests` passed Debug and Release in both languages.
* Calendar logic `1a42919` and native adapters `fe3fee5`. Automated checks cover legacy event lookup without the usage flag, missing location and writable calendar, denial, repeated add, external removal and invalid intervals. Device results are recorded separately.
