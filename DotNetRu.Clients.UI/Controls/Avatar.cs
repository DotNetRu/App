using System;
using System.Linq;
using Microsoft.Maui.Controls.Shapes;

namespace DotNetRu.Clients.UI.Controls;

public sealed class Avatar : Grid
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source), typeof(ImageSource), typeof(Avatar), propertyChanged: (view, _, source) =>
            ((Avatar)view).photo.Source = (ImageSource)source);

    public static readonly BindableProperty DisplayNameProperty = BindableProperty.Create(
        nameof(DisplayName), typeof(string), typeof(Avatar), propertyChanged: (view, _, name) =>
            ((Avatar)view).initials.Text = string.Concat(((string)name ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => part[0])));

    private readonly Label initials = new()
    {
        TextColor = Colors.White,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    private readonly Image photo = new() { Aspect = Aspect.AspectFill };

    public Avatar()
    {
        HeightRequest = WidthRequest = 44;
        VerticalOptions = LayoutOptions.Center;
        HorizontalOptions = LayoutOptions.Center;
        SizeChanged += (_, _) =>
        {
            var radius = Math.Min(Width, Height) / 2;
            if (radius > 0)
            {
                Clip = new EllipseGeometry { Center = new Point(Width / 2, Height / 2), RadiusX = radius, RadiusY = radius };
                initials.FontSize = radius * 0.7;
            }
        };
        Children.Add(new Image
        {
            Source = ImageSource.FromResource("speaker_placeholder.png", typeof(Avatar).Assembly),
            Aspect = Aspect.AspectFill
        });
        Children.Add(initials);
        Children.Add(photo);
    }

    public string DisplayName
    {
        get => (string)GetValue(DisplayNameProperty);
        set => SetValue(DisplayNameProperty, value);
    }

    public ImageSource Source
    {
        get => (ImageSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }
}
