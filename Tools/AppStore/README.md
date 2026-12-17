# DotNetRu iOS releases

Run these commands from the repository root on the signing Mac. They target iOS for `com.pfedotovsky.dotnetru` (Apple app `1293895734`). Only `submit` sends a version to App Review. **Public release is manual** after approval. No scheduled jobs, Git pushes or App Store publication run in the background.

## Next release

Use the desired version in place of `2.5.1`. After the release tools are on `develop`, start with a clean tracked working tree.

```sh
python3 Tools/AppStore/start.py 2.5.1
```

This fetches `origin/develop`, creates a local `release/2.5.1` branch at its tip and sets the iOS version and build in `DotNetRu.App/DotNetRu.App.csproj`. The build defaults to Unix time in seconds. Pass `--build NUMBER` for a specific unused number. The helper stops if the release branch already exists. On a prepared branch, skip this command.

Update the [store metadata](../../AppStoreArtifacts/iOS/metadata) for the release. Edit `en-US/release_notes.txt` and `ru/release_notes.txt` for users, then check `review_notes.txt` against the actual screens. Set `version.txt` to the new version when the notes are ready. Keep reviewer contact details in App Store Connect. Check the [iPhone and iPad flows](../iOS-local.md) and review the release changes before submission.

```sh
node Tools/AppStore/release.mjs plan
node Tools/AppStore/release.mjs submit 2.5.1
node Tools/AppStore/release.mjs status
```

The submit command runs both mobile test projects in Release, publishes a signed ARM64 archive and IPA, checks the embedded archive, production configuration, privacy manifest, signature and entitlements, then validates and uploads through Xcode. It waits for the exact build to become eligible, creates or resumes the version, applies the notes and selects manual release. It verifies the saved fields and build before submitting a single review item. It stops on a conflicting selection or unrelated review items. Apple’s existing localizations, screenshots, review contact and no-login settings must be in place.

## Stop at an earlier step

All commands use the iOS project version and build. `upload`, `prepare` and `submit` also require a matching version argument.

| Command after `node Tools/AppStore/release.mjs` | Last action |
| --- | --- |
| `plan` | Read the local version, check the notes and report local package availability offline |
| `status` | Read Apple’s processing, version, selected build and release status |
| `build` | Test, archive, sign and verify a new IPA locally |
| `verify --ipa PATH` | Inspect an existing signed IPA locally |
| `validate` | Validate the package with Apple without delivery |
| `upload 2.5.1` | Deliver and wait for Apple to process the build |
| `prepare 2.5.1` | Save and verify the draft without sending it for review |
| `submit 2.5.1` | Send to review and report Apple’s confirmation |

Packages stay under `.migration/appstore/<version>-<build>/`. `build` refuses to overwrite a package. Later steps verify and reuse an existing local IPA or build it if missing. Use `--ipa PATH` to specify another existing signed package. Once Apple lists that version and build, delivery steps reuse Apple’s record and skip local packaging. Use a fresh build number for a different binary. Revalidating an already delivered IPA can produce a duplicate build error.

If processing takes over 30 minutes or the network fails, check `status` and rerun the same command. An `upload-started` marker in the package directory prevents a duplicate upload while delivery is uncertain. If Apple never received it, confirm that in delivery history before moving the marker aside or using a new build number. If App Store Connect reports missing information, correct that draft and resume. The tool leaves rejected submissions and releases awaiting publication for a human decision.

## Signing Mac setup

- Use the [pinned MAUI SDK and Xcode](../MAUI.md), Python 3.9+ and Node.js 22+ on PATH. The release scripts use standard libraries. For the verified Xcode 27.3 installation with the 27.2 workload, append `--allow-xcode-mismatch` to the command that builds. This disables the workload version check for that publish only.
- Install an Apple Distribution identity in the login keychain and a matching App Store profile for DotNetRu. The newest compatible unexpired profile is chosen by expiry date. Set `DOTNETRU_IOS_PROFILE` to select a profile by name or UUID.
- Keep a dedicated [App Store Connect team key](https://developer.apple.com/help/app-store-connect/get-started/app-store-connect-api/) with the App Manager role. Team keys cover **every app on the team**. Keep the downloaded `AuthKey_<key ID>.p8` and a plain-text `issuer.txt` containing the issuer UUID in `~/.config/dotnetru/appstore/`. Use owner-only permissions (700 on the directory, 600 on both files). An alternate `DOTNETRU_ASC_DIR` must be a private directory outside the checkout with no symlinks. Never put the key in Git or a shared folder.
- Run `node Tools/AppStore/release.mjs status` to check authentication. The client signs short-lived tokens locally. App Store Connect sign-in is unnecessary for routine releases. Agreements, expired certificates, missing profiles or revoked keys can require account maintenance.

## Offline tests

```sh
python3 -B -m unittest discover -s Tools/AppStore
node --test Tools/AppStore/*.test.mjs
```
