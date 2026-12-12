using System.ComponentModel;
using System.Windows.Input;
using DotNetRu.DataStore.Audit.Models;

namespace DotNetRu.Mobile.Core.Feed;

public sealed class SubscriptionItemViewModel(SubscriptionModel model, string city, ICommand openCommand) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    public SubscriptionModel Model { get; } = model;
    public string City { get; } = city;
    public ICommand OpenCommand { get; } = openCommand;

    public bool IsSelected
    {
        get => Model.IsSelected;
        set
        {
            if (value != Model.IsSelected)
            {
                Model.IsSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }
    }

    // The native slider reports fractional values. Keep the saved byte contract
    // and the original five-post step on both platforms.
    public double LoadedPosts
    {
        get => Model.LoadedPosts;
        set
        {
            var limit = (byte)(5 * Math.Round(Math.Clamp(value, 0, 100) / 5));
            if (limit != Model.LoadedPosts)
            {
                Model.LoadedPosts = limit;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LoadedPosts)));
            }
        }
    }
}
