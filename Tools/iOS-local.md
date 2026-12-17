# DotNetRu on iOS Simulator

Use [the isolated mobile tools](MAUI.md) from the repository root. The app supports iPhone and iPad from iOS 15.0. Both test configurations run natively on Apple Silicon.

For signed device archives, upload and App Review, use the [iOS release workflow](AppStore/README.md).

```sh
xcodebuild -version
xcrun simctl list runtimes
xcrun simctl list devices available
for configuration in Debug Release; do
    Tools/maui.sh build -f net11.0-ios -r iossimulator-arm64 -c "$configuration" -m:2
done
```

Select the dedicated DotNetRu iPhone 17 by its UDID. Use `bootstatus -b` to boot only that simulator if needed. Install over the existing fixture for upgrade testing. Never erase a simulator to resolve a boot error.

```sh
simulator=54112692-4BF1-4100-AA8F-B255B2070625
configuration=Debug
app=DotNetRu.App/bin/$configuration/net11.0-ios/iossimulator-arm64/DotNetRu.App.app
file "$app/DotNetRu.App"
plutil -extract CFBundleIdentifier raw "$app/Info.plist"
plutil -lint "$app/PrivacyInfo.xcprivacy"
xcrun simctl bootstatus "$simulator" -b
xcrun simctl install "$simulator" "$app"
xcrun simctl launch --terminate-running-process "$simulator" com.pfedotovsky.dotnetru
xcrun simctl io "$simulator" screenshot /tmp/dotnetru-ios.png
```

The Xamarin comparison needs the Universal 26.5 runtime and x86_64 translation. Use the historical runbook at commit `2a010ae` for that installation. The .NET app uses the normal ARM64 launch. Check all four tabs, offline navigation, the privacy link in About, both languages, the selected VK groups and calendar authorization on demand. Simulator builds do not validate device provisioning, App Store signing or real account synchronization.

## Repeat the unavailable-network check

The simulator shares the Mac's network. For a reproducible cold start with failing HTTP requests use the SDK's managed HTTP handler **for this check only**. Pass a closed local proxy only to the launched process. Other simulators and the Mac keep their usual network. The default native iOS handler does not use these environment variables.

```sh
Tools/maui.sh build -f net11.0-ios -r iossimulator-arm64 -c Debug -m:1 -p:UseNativeHttpHandler=false
xcrun simctl install "$simulator" DotNetRu.App/bin/Debug/net11.0-ios/iossimulator-arm64/DotNetRu.App.app
SIMCTL_CHILD_http_proxy=http://127.0.0.1:1 SIMCTL_CHILD_https_proxy=http://127.0.0.1:1 \
SIMCTL_CHILD_HTTP_PROXY=http://127.0.0.1:1 SIMCTL_CHILD_HTTPS_PROXY=http://127.0.0.1:1 \
SIMCTL_CHILD_NO_PROXY='' xcrun simctl launch --terminate-running-process "$simulator" com.pfedotovsky.dotnetru
```

Wait for the News retry state. Follow the [archive check](ArchiveExport/README.md) through the first speaker, then relaunch without the proxy. Cached images may still appear. Rebuild with the normal settings for the final native-handler tests.
