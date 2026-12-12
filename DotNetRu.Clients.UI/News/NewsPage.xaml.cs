using System;
using System.Linq;
using DotNetRu.Clients.Portable.Model;
using DotNetRu.Clients.Portable.Services;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.Models.Social;

namespace DotNetRu.Clients.UI.Pages.Home;

public partial class NewsPage
{
    private readonly NewsViewModel viewModel;

    public NewsPage(VkontakteService service)
    {
        InitializeComponent();
        BindingContext = viewModel = new NewsViewModel(service);
    }

    public override AppPage PageType => AppPage.News;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }

    protected override void OnDisappearing()
    {
        viewModel.Cancel();
        base.OnDisappearing();
    }

    private async void OnPostSelected(object sender, SelectionChangedEventArgs args)
    {
        if (args.CurrentSelection.FirstOrDefault() is VkontaktePost post)
        {
            ((CollectionView)sender).SelectedItem = null;
            if (Uri.TryCreate(post.Url, UriKind.Absolute, out var url) && url.Scheme is "http" or "https")
            {
                await viewModel.ExecuteLaunchBrowserAsync(url);
            }
        }
    }
}
