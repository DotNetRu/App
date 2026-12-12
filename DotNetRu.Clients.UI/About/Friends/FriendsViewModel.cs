using System.Collections.Generic;
using System.Linq;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class FriendsViewModel : ViewModelBase
{
    public IReadOnlyList<FriendModel> Friends { get; } = OfflineArchive.Default.Friends
        .OrderByDescending(friend => friend.NumberOfMeetups)
        .ToArray();
}
