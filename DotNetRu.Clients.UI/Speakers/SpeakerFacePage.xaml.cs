namespace DotNetRu.Clients.UI.Pages.Speakers
{
    using System;

    public partial class SpeakerFacePage
    {
        public Uri AvatarURL { get; set; }

        public SpeakerFacePage(Uri avatarURL)
        {
            this.InitializeComponent();
            this.AvatarURL = avatarURL;

            this.BindingContext = this;
        }
    }
}
