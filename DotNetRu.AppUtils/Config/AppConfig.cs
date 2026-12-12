using System;
using System.IO;
using System.Text.Json;

namespace DotNetRu.AppUtils.Config;

public sealed record AppConfig(string VkontakteFunctionUrl)
{
    public static AppConfig GetConfig()
    {
        using var stream = typeof(AppConfig).Assembly.GetManifestResourceStream("config.json")
            ?? throw new InvalidDataException("Missing embedded feed configuration.");
        using var json = JsonDocument.Parse(stream);
        var endpoint = json.RootElement.GetProperty(nameof(VkontakteFunctionUrl)).GetString();
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidDataException("Invalid feed endpoint.");
        }

        return new AppConfig(endpoint!);
    }
}
