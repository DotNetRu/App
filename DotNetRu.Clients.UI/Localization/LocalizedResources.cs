using DotNetRu.Clients.UI.Localization;

namespace DotNetRu.Clients.Portable.Helpers;

public sealed class LocalizedResources
{
    public string this[string key] => AppResources.ResourceManager.GetString(key, AppResources.Culture);
}
