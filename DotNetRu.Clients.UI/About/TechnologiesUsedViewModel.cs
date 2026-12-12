using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class TechnologiesUsedViewModel : ViewModelBase
{
    public TechnologiesUsedViewModel()
    {
        TechnologyItems =
        [
            Technology(".NET MAUI", "https://github.com/dotnet/maui"),
            Technology("Mvvm Helpers", "https://github.com/jamesmontemagno/mvvm-helpers"),
            Technology("System.Text.Json", "https://github.com/dotnet/runtime/tree/main/src/libraries/System.Text.Json"),
            Technology("DotNetRu Audit", "https://github.com/DotNetRu/Audit")
        ];
    }

    public IReadOnlyList<TechnologyItem> TechnologyItems { get; }

    private TechnologyItem Technology(string name, string url) =>
        new(name, new Command(async () => await ExecuteLaunchBrowserAsync(new Uri(url))));
}

public sealed record TechnologyItem(string Name, ICommand OpenCommand);
