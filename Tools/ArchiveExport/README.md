# Refresh the embedded mobile archive

Run these commands from the repository root. Normal builds use the versioned snapshot in [DotNetRu.Mobile.Core](../../DotNetRu.Mobile.Core/Archive/DotNetRuOffline.json). Opening a meetup reads that embedded resource without downloading data or opening an installed database.

```sh
dotnet run --project DotNetRu.Mobile.Tests --configuration Release
```

The console tests run on .NET 10 or 11. They hash the original file as bytes and compare it with the embedded metadata, then exercise the loaded graph, including cyclic links and missing venues. The tests need neither Realm nor a mobile workload.

## Regenerate after updating DotNetRuOffline.realm

On Apple Silicon, use Rosetta and the x64 .NET Core 3.1 SDK. This procedure was verified with SDK 3.1.426, runtime 3.1.32 and Realm 5.1.2. Set `DOTNET_ROOT_X64` if the installation lives outside `/usr/local/share/dotnet/x64`.

```sh
Tools/ArchiveExport/export.sh
Tools/ArchiveExport/export.sh --check
dotnet run --project DotNetRu.Mobile.Tests --configuration Release
```

The script restores and builds the exporter and the original `DotNetRu.Models` project in a private temporary directory. It opens a disposable copy of [the source Realm](../../DotNetRu.DataStore.Audit/DotNetRuOffline.realm) in read-only mode. The first command writes the snapshot. The second independently exports all rows again and compares every byte with the checked-in JSON. Review changes in the source revision, counts and sample records before updating [the acceptance checks](../../DotNetRu.Mobile.Tests/ArchiveTests.cs). Commit the original archive, snapshot and corresponding changes to the tests together.

Format 1 stores the source SHA-256, Audit revision, Realm schema version and seven tables in ordinal ID order. It retains forward relationships in their original order, including multi-speaker talks and related talks. Only IDs cross table boundaries. The [mobile loader](../../DotNetRu.Mobile.Core/Archive/OfflineArchive.cs) creates one instance per row and reconstructs reverse links. Session timestamps stay as stored, including the zero and negative intervals in Audit `65e8ba4`. Display dates use device local time. Calendar handling checks for invalid intervals before writing events.

For an offline UI check open **Meetups → Встреча SpbDotNet №119 → Heartbeat → Александр Илларионов**. Also check `SpbDotNet-86` without a venue and the bundled DotNetRu icon used when a community has no logo, currently `SevDotNet`.

## Check the desktop Realm reader

The original [Audit project](../../DotNetRu.DataStore.Audit) still embeds `DotNetRuOffline.realm` under that logical name. This separate console check loads a read-only temporary copy from the owning assembly, compares converted records with the Realm tables and verifies that the copy disappears on disposal. Use the same x64 SDK as for export.

```sh
(
    export DOTNET_ROOT="${DOTNET_ROOT_X64:-/usr/local/share/dotnet/x64}"
    "$DOTNET_ROOT/dotnet" build DotNetRu.RealmTests --configuration Release -m:1 -p:UseSharedCompilation=false &&
    "$DOTNET_ROOT/dotnet" DotNetRu.RealmTests/bin/Release/netcoreapp3.1/DotNetRu.RealmTests.dll
)
```
