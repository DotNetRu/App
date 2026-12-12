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
