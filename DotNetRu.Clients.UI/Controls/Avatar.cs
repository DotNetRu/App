using Microsoft.Maui.Controls.Shapes;

namespace DotNetRu.Clients.UI.Controls;

public sealed class Avatar : Grid
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source), typeof(ImageSource), typeof(Avatar), propertyChanged: (view, _, source) =>
            ((Avatar)view).photo.Source = (ImageSource)source);

    private readonly Image photo = new() { Aspect = Aspect.AspectFill };

    public Avatar()
    {
        HeightRequest = WidthRequest = 44;
        VerticalOptions = LayoutOptions.Center;
        HorizontalOptions = LayoutOptions.Center;
        Clip = new EllipseGeometry { Center = new Point(22, 22), RadiusX = 22, RadiusY = 22 };
        Children.Add(new Image
        {
            Source = ImageSource.FromResource("speaker_placeholder.png", typeof(Avatar).Assembly),
            Aspect = Aspect.AspectFill
        });
        Children.Add(photo);
    }

    public ImageSource Source
    {
        get => (ImageSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }
}
