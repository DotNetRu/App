using DotNetRu.Clients.Portable.Interfaces;
using DotNetRu.Clients.Portable.Model;

namespace DotNetRu.Clients.UI.Pages;

public abstract class BasePage : ContentPage, IProvidePageInfo
{
    public abstract AppPage PageType { get; }
    protected string ItemId { get; set; }
}
