# DotNetRu on Android

Follow [the setup guide](MAUI.md) first. The client targets Android 37 and requires API 24 or newer. These commands produce local ARM64 test APKs. Run from the repository root.

```sh
for configuration in Debug Release; do
    Tools/maui.sh build -f net11.0-android -r android-arm64 -c "$configuration" -m:2 -t:SignAndroidPackage
done
```

For a Xamarin upgrade use the **same test signing key**. On the baseline Mac the Xamarin and .NET defaults differ. Add this argument to both commands on a Mac with the old debug key. Check the two certificates with `apksigner verify --print-certs` before installing. Never uninstall or clear app data to resolve a mismatch during upgrade testing.

```sh
-p:_ApkDebugKeyStore="$HOME/.local/share/Xamarin/Mono for Android/debug.keystore"
```

Reuse the existing Pixel 5 API 33 ARM64 AVD. If it is stopped run the emulator command in a separate terminal. Keep the emulator installation and AVD location separate from the compilation SDK.

```sh
sdk="$HOME/Library/Developer/Xamarin/android-sdk-macosx"
adb="$sdk/platform-tools/adb"
"$adb" devices -l
"$sdk/emulator/emulator" -list-avds
# Only if needed
ANDROID_HOME="$sdk" "$sdk/emulator/emulator" -avd pixel_5_-_api_33 -read-only -no-snapshot -no-boot-anim
```

Choose the serial explicitly and verify the AVD name and boot state. Set configuration to Debug or Release.

```sh
serial=emulator-5554
"$adb" -s "$serial" emu avd name
"$adb" -s "$serial" shell getprop sys.boot_completed
configuration=Debug
apk=DotNetRu.App/bin/$configuration/net11.0-android/android-arm64/com.dotnetru.droid-Signed.apk
"$adb" -s "$serial" install -r --no-incremental "$apk"
activity=$("$adb" -s "$serial" shell cmd package resolve-activity --brief \
    -a android.intent.action.MAIN -c android.intent.category.LAUNCHER com.dotnetru.droid | tail -n 1 | tr -d '\r')
"$adb" -s "$serial" shell am start -W -n "$activity"
"$adb" -s "$serial" exec-out screencap -p > /tmp/dotnetru-android.png
```

Verify the four tabs and an actual talk. Turn off Wi-Fi and data on this emulator for a cold launch, open Meetups → SpbDotNet №119 → Heartbeat → Александр Илларионов, then restore both connections. Check the News retry state and live refresh. Confirm the original selections in About after an upgrade. Only grant calendar permissions on a test device with a disposable calendar. Release test APKs use a local test certificate.
