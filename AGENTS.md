# DotNetRu agent guide

The Android and iOS app uses .NET MAUI 11. Start with [the project guide](docs/PROJECT.md), [contribution rules](CONTRIBUTING.md) and [.editorconfig](.editorconfig). Target `develop` for pull requests.

## Repository layout

- `DotNetRuApp.sln` contains the single `DotNetRu.App` host, shared MAUI library `DotNetRu.Clients.UI`, portable core and executable tests. Keep native startup, permissions and calendar adapters in the host. Keep UI, MVVM and localization in the library.
- Preserve the two application identifiers, preference keys, XAML names, explicit English and Russian resource names, embedded config.json, speaker placeholder, logos and archive names. Use the owning assembly for resource lookup. Never print or commit private config, signing data or user preferences.
- `DotNetRuBackend.sln` contains independent services. Keep its SDK selection and archive tooling separate from mobile. The mobile app uses a deterministic snapshot of the original Realm file. Regenerate and check it with [the export guide](Tools/ArchiveExport/README.md). Never open a user's database during export or startup.

## Build and verify

- Inspect installed SDKs and running virtual devices first. Use [the MAUI setup and tests](Tools/MAUI.md) and [Android](Tools/Android-local.md) or [iOS](Tools/iOS-local.md) runbook. The wrapper selects a pinned SDK only for mobile. The archive and feed checks can also run on the default .NET 10 SDK.
- Select the exact test serial or simulator UDID and use the same test key for upgrades. Keep existing data. Verify the app's own UI, including SpbDotNet №119, its first talk and speaker with an unavailable feed. Report build, platform, device, screen and unverified behavior separately.
- Keep analytics and remote push disabled. Request calendar access only after a reminder action. Use disposable calendar entries on test devices.
- The comparison baseline is commit `2a010ae`. Treat older MAUI branches as references and `~/Projects/App` as read-only.
