using System;
using System.IO;
using System.Linq;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.RealmModels;
using DotNetRu.DataStore.Audit.Services;

namespace DotNetRu.RealmTests
{
    internal static class Program
    {
        public static void Main()
        {
            string path;
            using (RealmService.InitializeOfflineDatabase())
            {
                var realm = RealmService.OfflineRealm;
                path = realm.Config.DatabasePath;
                var revision = realm.All<AuditVersion>().Single().CommitHash;
                var meetups = RealmService.Get<MeetupModel>().ToArray();
                var sessions = meetups.SelectMany(meetup => meetup.Sessions).ToArray();
                var links = RealmService.Get<TalkModel>(realm).Sum(talk => talk.SeeAlsoTalks.Count());
                if (meetups.Length == 0 || meetups.Length != realm.All<Meetup>().Count() ||
                    sessions.Length != realm.All<Session>().Count() ||
                    links != realm.All<Talk>().AsEnumerable().Sum(talk => talk.SeeAlsoTalksIds.Count) ||
                    sessions.Any(session => session.Talk == null || string.IsNullOrEmpty(session.Id)))
                {
                    throw new InvalidDataException("Incomplete archive conversion.");
                }

                Console.WriteLine($"Verified Audit {revision}, {meetups.Length} meetups, {sessions.Length} sessions and {links} related talks.");
            }

            if (File.Exists(path))
            {
                throw new InvalidOperationException("Temporary Realm copy was not removed.");
            }
        }
    }
}
