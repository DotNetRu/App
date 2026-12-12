namespace DotNetRu.DataStore.Audit.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using DotNetRu.DataStore.Audit.Services;

    public class TalkModel : IIdentified
    {
        private const string Delimiter = "|";

        private string haystack;

        public TalkModel()
        {
            this.Speakers = new List<SpeakerModel>();
            this.Categories = new List<Category>();
        }

        public string Id { get; set; }

        public string Title { get; set; }

        public string ShortTitle { get; set; }

        public string Abstract { get; set; }

        public IEnumerable<SpeakerModel> Speakers { get; set; }

        public IEnumerable<TalkModel> SeeAlsoTalks { get; set; } = Array.Empty<TalkModel>();

        public ICollection<Category> Categories { get; set; }

        public string PresentationUrl { get; set; }

        public string VideoUrl { get; set; }

        public string CodeUrl { get; set; }

        public string Haystack
        {
            get
            {
                if (this.haystack != null)
                {
                    return this.haystack;
                }

                var builder = new StringBuilder();
                builder.Append(Delimiter);
                builder.Append(this.Title);
                builder.Append(Delimiter);
                if (this.Categories != null)
                {
                    foreach (var c in this.Categories)
                    {
                        builder.Append($"{c.Name}{Delimiter}{c.ShortName}{Delimiter}");
                    }
                }

                if (this.Speakers != null)
                {
                    foreach (var p in this.Speakers)
                    {
                        builder.Append($"{p.FullName}{Delimiter}");
                    }
                }

                this.haystack = builder.ToString();
                return this.haystack;
            }
        }

        public Uri SpeakerAvatar => this.Speakers.FirstOrDefault()?.AvatarSmallURL;

        public string SpeakerNames => string.Join(", ", this.Speakers.Select(x => x.FullName));

        public string CommunityID => this.Sessions.FirstOrDefault()?.Meetup?.CommunityID;

        public IEnumerable<SessionModel> Sessions { get; set; }
    }
}
