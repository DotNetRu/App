using System;
using System.Collections.Generic;
using System.Linq;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using MvvmHelpers;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class SpeakersViewModel : ViewModelBase
{
    private string query;

    public SpeakersViewModel() => SortSpeakers();

    public IReadOnlyList<Grouping<char, SpeakerModel>> Speakers { get; private set; }

    public string Query
    {
        get => query;
        set
        {
            if (SetProperty(ref query, value))
            {
                SortSpeakers();
            }
        }
    }

    private void SortSpeakers()
    {
        var term = Query?.Trim();
        Speakers = OfflineArchive.Default.Speakers
            .Where(s => string.IsNullOrEmpty(term) || s.FullName.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => char.ToUpperInvariant(s.FullName[0]) is >= 'A' and <= 'Z')
            .ThenBy(s => s.FullName)
            .GroupBy(s => char.ToUpperInvariant(s.FullName[0]))
            .Select(g => new Grouping<char, SpeakerModel>(g.Key, g))
            .ToList();
        OnPropertyChanged(nameof(Speakers));
    }
}
