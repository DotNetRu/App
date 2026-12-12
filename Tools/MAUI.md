# Build DotNetRu with .NET MAUI 11

Run commands from the repository root on Apple Silicon. The mobile SDK is pinned under [DotNetRu.App](../DotNetRu.App/global.json), so invoking the default SDK at the root still works for the backend. [maui.sh](maui.sh) changes to the host directory, selects the isolated toolchain and passes arguments to dotnet. Paths after the wrapper are relative to DotNetRu.App.

## Prerequisites

* Install Xcode 27.2 and check `xcodebuild -version` and `xcrun simctl list devices available`. The [iOS workload](https://github.com/dotnet/macios/releases/tag/dotnet-11.0.1xx-xcode27.2.11078) used here is 27.2.11078.
* Use the ARM64 .NET 11.0.101 SDK, workload set 11.0.101.1, [Microsoft.Maui.Controls 11.0.20](https://github.com/dotnet/maui/releases/tag/11.0.20) and [Android workload 37.2.65](https://github.com/dotnet/android/releases/tag/37.2.65). The checked version of JDK 21 was Temurin 21.0.13.1+2.
* Check existing installations with `dotnet --list-sdks`, `dotnet workload list`, `/usr/libexec/java_home -V` and `adb devices -l`. Keep other SDKs intact. The default isolated installation root is `$HOME/.local/share/dotnetru-maui`. Override it with MAUI_HOME. Set MAUI_JAVA_HOME and MAUI_ANDROID_HOME for existing toolchains.

For a new installation, download the verified [ARM64 SDK tarball](https://dotnet.microsoft.com/download/dotnet/11.0) and a [Temurin 21 macOS ARM64 JDK](https://adoptium.net/temurin/releases/?version=21). Verify the files against their published hashes. Set SDK_ARCHIVE and JDK_ARCHIVE to their paths. Set SDKMANAGER to the installed Android command-line tools' sdkmanager.

```sh
export MAUI_HOME="$HOME/.local/share/dotnetru-maui"
mkdir -p "$MAUI_HOME/dotnet" "$MAUI_HOME/jdk" "$MAUI_HOME/android-sdk"
tar -xzf "$SDK_ARCHIVE" -C "$MAUI_HOME/dotnet"
tar -xzf "$JDK_ARCHIVE" --strip-components=1 -C "$MAUI_HOME/jdk"
JAVA_HOME="$MAUI_HOME/jdk/Contents/Home" "$SDKMANAGER" --sdk_root="$MAUI_HOME/android-sdk" \
  "platforms;android-37.0" "build-tools;37.0.0" platform-tools
Tools/maui.sh workload install maui-android maui-ios --version 11.0.101.1
Tools/maui.sh workload list
```

## Restore and test

```sh
Tools/maui.sh restore ../DotNetRuApp.sln
Tools/maui.sh build ../DotNetRuApp.sln -c Debug -m:2
for configuration in Debug Release; do
    Tools/maui.sh run --project ../DotNetRu.Mobile.Tests -c "$configuration"
    Tools/maui.sh run --project ../DotNetRu.ViewModel.Tests -c "$configuration"
done
dotnet run --project DotNetRu.FeedService.Tests -c Release
```

Both mobile test projects are console programs. A nonzero exit indicates failure. Set DOTNETRU_FEED_TEST_URL to a complete mock or public feed URL ending in /vkontaktePosts for the optional integration tests. See [FeedService](FeedService.md) and [archive export](ArchiveExport/README.md). Never print private configuration. The runtime config assembly contains only the public feed URL, embedded as config.json. Debug uses config.json and Release uses config.PROD.json. Subscription choices, searches and calendar content stay local.

Use [Android](Android-local.md) and [iOS](iOS-local.md) to build one target, install and launch. Use the same ID and signing identity for upgrades. Before distribution confirm the real store version and signing values. The test build number is local. For a baseline comparison, extract commit `2a010ae` into a separate directory and use its runbooks. The original source archive and backend remain in their own projects.
