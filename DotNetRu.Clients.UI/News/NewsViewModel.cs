using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using DotNetRu.AppUtils.Logging;
using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.Models.Social;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class NewsViewModel : ViewModelBase
{
    private readonly VkontakteService service;
    private readonly Helpers.Settings settings;
    private IReadOnlyList<VkontaktePost> posts = [];
    private CancellationTokenSource pending;
    private string query;
    private bool socialError;

    public NewsViewModel(VkontakteService service, Helpers.Settings settings = null)
    {
        this.service = service;
        this.settings = settings ?? Helpers.Settings.Default;
        RefreshCommand = new Command(async () => await LoadAsync(forceRefresh: true));
    }

    public ICommand RefreshCommand { get; }

    public IReadOnlyList<VkontaktePost> SocialPosts { get; private set; } = [];

    public string Query
    {
        get => query;
        set
        {
            if (SetProperty(ref query, value))
            {
                Filter();
            }
        }
    }

    public bool SocialError
    {
        get => socialError;
        private set => SetProperty(ref socialError, value);
    }

    public string EmptyText => IsBusy || SocialError || SocialPosts.Count != 0 ? string.Empty :
        string.IsNullOrWhiteSpace(Query) ? AppResources.NoPosts : AppResources.NoSearchResults;

    public async Task LoadAsync(bool forceRefresh = false)
    {
        if (pending != null)
        {
            return;
        }

        using var request = new CancellationTokenSource();
        pending = request;
        IsBusy = true;
        SocialError = false;
        OnPropertyChanged(nameof(EmptyText));
        IList<SubscriptionModel> subscriptions = [];
        try
        {
            subscriptions = settings.CommunitySubscriptions;
            var result = await service.GetVkPostsAsync(subscriptions, forceRefresh, request.Token);
            if (!request.IsCancellationRequested)
            {
                posts = result;
                Filter();
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            // Navigating to the archive should not wait for the public feed.
        }
        catch (Exception error)
        {
            if (!request.IsCancellationRequested)
            {
                DotNetRuLogger.Report(error);
                SocialError = true;
                posts = service.GetCachedPosts(subscriptions);
                Filter();
            }
        }
        finally
        {
            if (pending == request)
            {
                pending = null;
                IsBusy = false;
                OnPropertyChanged(nameof(EmptyText));
            }
        }
    }

    public void Cancel()
    {
        pending?.Cancel();
        pending = null;
        IsBusy = false;
    }

    private void Filter()
    {
        SocialPosts = VkontakteService.Search(posts, Query);
        OnPropertyChanged(nameof(SocialPosts));
        OnPropertyChanged(nameof(EmptyText));
    }
}
