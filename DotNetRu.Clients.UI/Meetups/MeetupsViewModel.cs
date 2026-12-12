using System.Collections.Generic;
using System.Linq;
using DotNetRu.Clients.Portable.Model.Extensions;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using MvvmHelpers;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class MeetupsViewModel : ViewModelBase
{
    public IReadOnlyList<Grouping<string, MeetupModel>> MeetupsByMonth { get; } =
        OfflineArchive.Default.Meetups.GroupByMonth().ToList();
}
