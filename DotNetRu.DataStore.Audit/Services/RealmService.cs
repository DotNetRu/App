using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AutoMapper;
using DotNetRu.DataStore.Audit.Extensions;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.RealmModels;
using Realms;

namespace DotNetRu.DataStore.Audit.Services
{
    // Legacy desktop tooling only. The mobile app uses OfflineArchive.
    public sealed class RealmService : IDisposable
    {
        private const string RealmOfflineResourceName = "DotNetRuOffline.realm";
        private readonly string workingDirectory;
        private readonly Realm realm;

        public static RealmService Instance { get; private set; }

        public static Realm OfflineRealm => Instance?.realm
            ?? throw new InvalidOperationException("Open the offline database before querying it.");

        private RealmService()
        {
            workingDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workingDirectory);
            try
            {
                var path = Path.Combine(workingDirectory, RealmOfflineResourceName);
                using (var resource = typeof(RealmService).Assembly.GetManifestResourceStream(RealmOfflineResourceName)
                    ?? throw new InvalidDataException("Missing embedded archive."))
                using (var copy = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                {
                    resource.CopyTo(copy);
                }

                realm = Realm.GetInstance(new RealmConfiguration(path) { IsReadOnly = true });
            }
            catch
            {
                Directory.Delete(workingDirectory, recursive: true);
                throw;
            }
        }

        public static RealmService InitializeOfflineDatabase()
        {
            if (Instance != null)
            {
                throw new InvalidOperationException("The offline database is already open.");
            }

            return Instance = new RealmService();
        }

        public void Dispose()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;
            CachedModelsProvider<TalkModel>.Clear();
            realm.Dispose();
            Directory.Delete(workingDirectory, recursive: true);
        }

        private static readonly MapperConfiguration MapperConfiguration = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<Speaker, SpeakerModel>().ConvertUsing(x => x.ToModel());
            cfg.CreateMap<Venue, VenueModel>().ConvertUsing(x => x.ToModel());
            cfg.CreateMap<Friend, FriendModel>().ConvertUsing(x => x.ToModel());
            cfg.CreateMap<Talk, TalkModel>().ConvertUsing(x => x.ToModel());
            cfg.CreateMap<Session, SessionModel>().ConvertUsing(x => x.ToModel());
            cfg.CreateMap<Meetup, MeetupModel>().ConvertUsing(x => x.ToModel());
            cfg.CreateMap<Community, CommunityModel>().ConvertUsing(x => x.ToModel());
        });

        public static IEnumerable<TAppModel> Get<TAppModel>()
        {
            return Get<TAppModel>(OfflineRealm);
        }

        public static IEnumerable<TAppModel> Get<TAppModel>(Realm realm)
        {
            var realmType = MapperConfiguration.GetAllTypeMaps().Single(x => x.DestinationType == typeof(TAppModel)).SourceType;
            var mapper = MapperConfiguration.CreateMapper();
            return realm?.All(realmType.Name).ToList().Select(mapper.Map<TAppModel>);
        }
    }
}
