using System.Security.Cryptography;
using DotNetRu.DataStore.Audit.Services;

namespace DotNetRu.Mobile.Tests;

internal static partial class Program
{
    private static void CheckArchive()
    {
        var archive = OfflineArchive.Default;
        using var realm = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "DotNetRuOffline.realm"));
        Check(Convert.ToHexStringLower(SHA256.HashData(realm)) == archive.SourceSha256,
            "The embedded archive is stale. Regenerate with Tools/ArchiveExport/export.sh.");
        Check(archive.AuditRevision == "65e8ba444d2526f476bb6e10ed21b4ae1ef42067", "Unexpected Audit revision.");
        Check(archive.Meetups.Count == 204 && archive.Sessions.Count == 474 && archive.Talks.Count == 474 &&
              archive.Speakers.Count == 303 && archive.Venues.Count == 81 && archive.Friends.Count == 53 &&
              archive.Communities.Count == 14, "Missing archive records.");

        var sessions = archive.Meetups.SelectMany(m => m.Sessions).ToArray();
        Check(sessions.Length == 474 && sessions.Distinct().Count() == 474 &&
              sessions.All(s => s.Meetup.Sessions.Contains(s) && s.Talk.Sessions.Contains(s)),
            "Each session needs exactly one parent and a reverse link from its talk.");
        Check(archive.Meetups.Sum(m => m.Friends.Count()) == 241 &&
              archive.Meetups.All(m => m.Friends.All(f => f.Meetups.Contains(m))), "Broken meetup–friend links.");
        Check(archive.Talks.Sum(t => t.Speakers.Count()) == 547 &&
              archive.Talks.All(t => t.Speakers.All(s => s.Talks.Contains(t))), "Broken talk–speaker links.");
        Check(archive.Talks.Sum(t => t.SeeAlsoTalks.Count()) == 11, "Missing related talks.");
        var series = archive.Talks.Single(t => t.Id == "Lack-of-CPlusPlus-in-CSharp-1");
        Check(series.SeeAlsoTalks.Select(t => t.Id).SequenceEqual(["Lack-of-CPlusPlus-in-CSharp-2", "Lack-of-CPlusPlus-in-CSharp-3"])
              && series.SeeAlsoTalks.First().SeeAlsoTalks.First() == series, "Related talk order or cyclic reference changed.");

        var meetup = archive.Meetups.Single(m => m.Id == "SpbDotNet-119");
        var first = meetup.Sessions.First();
        Check(first.StartTime == new DateTimeOffset(2026, 5, 27, 16, 0, 0, TimeSpan.Zero) &&
              meetup.StartTime == first.StartTime.LocalDateTime &&
              meetup.EndTime == meetup.Sessions.Last().EndTime.LocalDateTime, "Unexpected meetup date or time.");
        Check(meetup.Friends.Select(f => f.Id).SequenceEqual(["Altenar", "DotNext"]) &&
              first.Talk.Id == "Heartbeat-from-Ping-to-Management" &&
              first.Talk.Speakers.First().FullName == "Александр Илларионов", "First offline navigation path changed.");
        Check(archive.Meetups.Count(m => m.Venue == null) == 34 &&
              archive.Meetups.Single(m => m.Id == "SpbDotNet-86").Venue == null, "Missing venue should remain null.");

        var equal = archive.Sessions.Single(s => s.Id == "What-is-New-in-Performance-10");
        var inverted = archive.Sessions.Single(s => s.Id == "Small-data-starts-to-grow");
        Check(equal.StartTime == equal.EndTime && inverted.EndTime < inverted.StartTime, "Do not rewrite source timestamps.");

        foreach (var community in archive.Communities)
        {
            var resource = OfflineArchive.LogoResource(community.Id);
            Check(resource == (community.Id == "SevDotNet" ? "DotNetRu.png" : community.Id + ".png"),
                $"Unexpected logo for {community.Id}.");
            using var image = typeof(OfflineArchive).Assembly.GetManifestResourceStream(resource);
            Check(image is { Length: > 0 }, $"Missing resource {resource}.");
        }

        Console.WriteLine($"Archive {archive.AuditRevision} verified, including {meetup.Title} → {first.Talk.Title} → {first.Talk.SpeakerNames}.");
    }
}
