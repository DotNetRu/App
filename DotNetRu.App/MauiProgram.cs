using DotNetRu.App.Platforms;
using DotNetRu.AppUtils.Config;
using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.UI.News;
using DotNetRu.Clients.UI.Pages.Home;
using DotNetRu.Clients.UI.Pages.Meetups;
using DotNetRu.Mobile.Core.Calendar;

namespace DotNetRu.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<Clients.UI.App>();
        builder.Services.AddSingleton<ICalendarStore, NativeCalendarStore>();
        builder.Services.AddSingleton<CalendarService>();
        builder.Services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
        builder.Services.AddSingleton(services => new VkontakteService(
            services.GetRequiredService<HttpClient>(), new Uri(AppConfig.GetConfig().VkontakteFunctionUrl)));
        builder.Services.AddTransient<MeetupsPage>();
        builder.Services.AddTransient<NewsPage>();
        return builder.Build();
    }
}
