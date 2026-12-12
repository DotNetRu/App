using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using DotNetRu.DataStore.Audit.RealmModels;
using Realms;

namespace DotNetRu.ArchiveExport
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length != 2 && !(args.Length == 3 && args[2] == "--check"))
            {
                Console.Error.WriteLine("Usage: Tools/ArchiveExport/export.sh [--check]");
                return 2;
            }

            var config = new RealmConfiguration(args[0]) { IsReadOnly = true };
            using var archive = Realm.GetInstance(config);
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(args[0]))).Replace("-", "").ToLowerInvariant();
            var snapshot = new
            {
                SchemaVersion = 1,
                RealmSchemaVersion = config.SchemaVersion,
                SourceSha256 = hash,
                AuditRevision = archive.All<AuditVersion>().Single().CommitHash,
                Communities = Rows<Community>(archive, c => c.Id).Select(c => new
                {
                    c.Id, c.Name, c.City, c.TimeZone, c.VkUrl, c.LogoUrl, c.TwitterUrl,
                    c.TelegramChannelUrl, c.TelegramChatUrl, c.TimePadUrl, c.MeetupComUrl
                }),
                Friends = Rows<Friend>(archive, f => f.Id).Select(f => new
                {
                    f.Id, f.Name, f.Url, f.Description, f.LogoSmallURL, f.LogoURL
                }),
                Meetups = Rows<Meetup>(archive, m => m.Id).Select(m => new
                {
                    m.Id, m.Name, m.CommunityId, VenueId = m.Venue?.Id,
                    FriendIds = m.Friends.Select(f => f.Id),
                    SessionIds = m.Sessions.Select(s => s.Id)
                }),
                Sessions = Rows<Session>(archive, s => s.Id).Select(s => new
                {
                    s.Id, TalkId = s.Talk.Id, s.StartTime, s.EndTime
                }),
                Speakers = Rows<Speaker>(archive, s => s.Id).Select(s => new
                {
                    s.Id, s.Name, s.CompanyName, s.CompanyUrl, s.Description, s.BlogUrl, s.TwitterUrl,
                    s.GitHubUrl, s.HabrUrl, s.ContactsUrl, s.AvatarSmallURL, s.AvatarURL
                }),
                Talks = Rows<Talk>(archive, t => t.Id).Select(t => new
                {
                    t.Id, t.Title, t.Description, t.CodeUrl, t.SlidesUrl, t.VideoUrl,
                    SpeakerIds = t.Speakers.Select(s => s.Id),
                    SeeAlsoTalksIds = t.SeeAlsoTalksIds.ToArray()
                }),
                Venues = Rows<Venue>(archive, v => v.Id).Select(v => new
                {
                    v.Id, v.Name, v.Address, v.MapUrl
                })
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(snapshot, options).Replace("\r\n", "\n") + "\n");
            if (args.Length == 3)
            {
                if (!File.Exists(args[1]) || !File.ReadAllBytes(args[1]).SequenceEqual(bytes))
                {
                    Console.Error.WriteLine("Stale snapshot. Regenerate with Tools/ArchiveExport/export.sh.");
                    return 1;
                }

                Console.WriteLine($"Verified complete snapshot against Audit {snapshot.AuditRevision}.");
                return 0;
            }

            File.WriteAllBytes(args[1], bytes);
            Console.WriteLine($"Exported Audit {snapshot.AuditRevision}.");
            return 0;
        }

        // Sort tables on the client to avoid locale-dependent comparison in Realm.
        // Never sort the lists inside a row. The first session and speaker matter.
        private static IEnumerable<T> Rows<T>(Realm archive, Func<T, string> key) where T : RealmObject
        {
            return archive.All<T>().AsEnumerable().OrderBy(key, StringComparer.Ordinal);
        }
    }
}
