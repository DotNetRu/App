using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using DotNetRu.Clients.Portable.Model;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Utils.Helpers;
using MvvmHelpers;

namespace DotNetRu.Clients.Portable.ViewModel
{
    public sealed class TalkViewModel : ViewModelBase
    {
        public TalkModel TalkModel { get; }

        public ObservableRangeCollection<LocalizableMenuItem> SessionMaterialItems { get; } = new();

        public TalkViewModel(INavigation navigation, TalkModel talkModel)
            : base(navigation)
        {
            TalkModel = talkModel;

            if (!string.IsNullOrWhiteSpace(talkModel.PresentationUrl))
            {
                this.SessionMaterialItems.Add(
                    new LocalizableMenuItem
                        {
                            ResourceName = "PresentationSlides",
                            Parameter = talkModel.PresentationUrl,
                            Icon = "icon_presentation.png"
                        });
            }

            if (!string.IsNullOrWhiteSpace(talkModel.VideoUrl))
            {
                this.SessionMaterialItems.Add(
                    new LocalizableMenuItem
                        {
                            ResourceName = "TalkRecording",
                            Parameter = talkModel.VideoUrl,
                            Icon = "icon_video.png"
                        });
            }

            if (!string.IsNullOrWhiteSpace(talkModel.CodeUrl))
            {
                this.SessionMaterialItems.Add(
                    new LocalizableMenuItem
                        {
                            ResourceName = "CodeFromSession",
                            Parameter = talkModel.CodeUrl,
                            Icon = "icon_code.png"
                        });
            }

            ShareCommand = new Command(async () => await ExecuteShareCommandAsync());
        }

        public bool ShowSessionMaterials => SessionMaterialItems.Any();
        public bool ShowSeeAlso => TalkModel.SeeAlsoTalks.Any();
        public bool HasAbstract => !string.IsNullOrWhiteSpace(TalkModel.Abstract);
        public ICommand ShareCommand { get; }

        private async Task ExecuteShareCommandAsync()
        {
            try
            {
                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Text = $"{TalkModel.Title} {EventInfo.HashTag} {TalkModel.VideoUrl}".TrimEnd()
                });
            }
            catch (System.Exception exception)
            {
                AppUtils.Logging.DotNetRuLogger.Report(exception);
            }
        }
    }
}
