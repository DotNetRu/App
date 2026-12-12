#!/bin/sh
set -eu
export MAUI_HOME="${MAUI_HOME:-$HOME/.local/share/dotnetru-maui}"
export DOTNET_ROOT="$MAUI_HOME/dotnet"
export JAVA_HOME="${MAUI_JAVA_HOME:-$MAUI_HOME/jdk/Contents/Home}"
export ANDROID_HOME="${MAUI_ANDROID_HOME:-$MAUI_HOME/android-sdk}"
export PATH="$DOTNET_ROOT:$JAVA_HOME/bin:$ANDROID_HOME/platform-tools:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
cd "$(dirname "$0")/../DotNetRu.App"
exec "$DOTNET_ROOT/dotnet" "$@"
