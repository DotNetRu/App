using System.Collections.Generic;
using System.Linq;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.RealmModels;
using DotNetRu.DataStore.Audit.Services;

namespace DotNetRu.DataStore.Audit.Extensions
{
    public static class TalkExtensions
    {
        public static TalkModel ToModel(this Talk talk)
        {
            return new TalkModel
            {
                Id = talk.Id,
                Title = talk.Title,
                Abstract = talk.Description,
                PresentationUrl = talk.SlidesUrl,
                VideoUrl = talk.VideoUrl,
                CodeUrl = talk.CodeUrl,
                ShortTitle = talk.Title,
                Speakers = talk.Speakers.Select(x => x.ToModel()),
                Sessions = talk.Sessions.ToList().Select(x => x.ToModel()),
                SeeAlsoTalks = RelatedTalks(talk.SeeAlsoTalksIds.ToArray())
            };
        }

        // Defer traversal until the user actually opens the linked talks.
        private static IEnumerable<TalkModel> RelatedTalks(string[] ids)
        {
            foreach (var talk in CachedModelsProvider<TalkModel>.Get(ids))
            {
                yield return talk;
            }
        }
    }
}
