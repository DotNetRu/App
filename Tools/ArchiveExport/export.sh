#!/bin/bash
set -eu

cd "$(dirname "$0")/../.."
export DOTNET_ROOT="${DOTNET_ROOT_X64:-/usr/local/share/dotnet/x64}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet="$DOTNET_ROOT/dotnet"

# Keep the old SDK, Fody outputs and Realm lock files isolated from normal builds.
staging=$(mktemp -d)
trap 'rm -rf "$staging"' EXIT
mkdir -p "$staging/Tools/ArchiveExport" "$staging/DotNetRu.Models"
cp -R DotNetRu.Models/{Realm,Social,XML,DotNetRu.Models.csproj,FodyWeavers.xml} "$staging/DotNetRu.Models/"
cp Tools/ArchiveExport/{ArchiveExport.csproj,Program.cs} "$staging/Tools/ArchiveExport/"
cp DotNetRu.DataStore.Audit/DotNetRuOffline.realm "$staging/"
snapshot="$PWD/DotNetRu.Mobile.Core/Archive/DotNetRuOffline.json"
cd "$staging/Tools/ArchiveExport"
"$dotnet" build --configuration Release -p:UseSharedCompilation=false
"$dotnet" bin/Release/netcoreapp3.1/ArchiveExport.dll "$staging/DotNetRuOffline.realm" "$snapshot" "$@"
