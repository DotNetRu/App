using System.Linq;
using DotNetRu.AzureService;
using Microsoft.AspNetCore.Mvc;

namespace DotNetRu.Azure
{
    [Route("diagnostics")]
    public class DiagnosticsController : ControllerBase
    {
        private readonly TweetSettings tweetSettings;
        private readonly PushSettings pushSettings;
        private readonly VkontakteSettings vkontakteSettings;

        public DiagnosticsController(
            TweetSettings tweetSettings,
            VkontakteSettings vkontakteSettings,
            PushSettings pushSettings)
        {
            this.tweetSettings = tweetSettings;
            this.vkontakteSettings = vkontakteSettings;
            this.pushSettings = pushSettings;
        }

        [HttpGet]
        [Route("settings")]
        public IActionResult Settings()
        {
            return Ok(new
            {
                TweetSettings = new
                {
                    Configured = !string.IsNullOrWhiteSpace(tweetSettings.ConsumerKey)
                        && !string.IsNullOrWhiteSpace(tweetSettings.ConsumerSecret)
                },
                VkontakteSettings = new
                {
                    Configured = !string.IsNullOrWhiteSpace(vkontakteSettings.ServiceKey)
                },
                PushSettings = new
                {
                    Configured = !string.IsNullOrWhiteSpace(pushSettings.AppCenterApiToken)
                        && pushSettings.AppCenterAppNames?.Any(name => !string.IsNullOrWhiteSpace(name)) == true
                }
            });
        }
    }
}
