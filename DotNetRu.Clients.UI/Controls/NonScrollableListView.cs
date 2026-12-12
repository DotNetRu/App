namespace DotNetRu.Clients.UI.Controls
{
    using System.Collections.Generic;
    using System.Linq;

    using Xamarin.Forms;

    public class NonScrollableListView : ListView
    {
        private readonly HashSet<object> cells = new HashSet<object>();

        public NonScrollableListView()
            : base(ListViewCachingStrategy.RecycleElement)
        {
            if (Device.RuntimePlatform == Device.UWP)
            {
                this.BackgroundColor = Color.White;
            }
        }

        public void UseInlineRowsOnIOS()
        {
            // A nested UITableView can hide its first row on iOS 26. Let the page scroll
            // these short lists, keeping the existing templates and selection handlers.
            if (Device.RuntimePlatform != Device.iOS || !(this.Parent is StackLayout parent))
            {
                return;
            }

            this.IsVisible = false;
            var rows = new StackLayout { Spacing = 1, BackgroundColor = this.SeparatorColor };
            var template = this.ItemTemplate;
            var rowHeight = this.HasUnevenRows ? 44 : this.RowHeight;
            BindableLayout.SetItemTemplate(rows, new DataTemplate(() =>
            {
                var cell = (ViewCell)template.CreateContent();
                var content = cell.View;
                cell.View = null;
                var row = new Grid
                {
                    BackgroundColor = Color.White,
                    MinimumHeightRequest = rowHeight,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto },
                    },
                };
                row.Children.Add(content);
                row.Children.Add(new Label
                {
                    Text = "›",
                    FontSize = 24,
                    TextColor = Color.Gray,
                    Margin = new Thickness(0, 0, 16, 0),
                    VerticalOptions = LayoutOptions.Center,
                }, 1, 0);
                var tap = new TapGestureRecognizer();
                tap.Tapped += (sender, args) => this.SelectedItem = row.BindingContext;
                row.GestureRecognizers.Add(tap);
                return row;
            }));
            rows.SetBinding(BindableLayout.ItemsSourceProperty, new Binding(nameof(this.ItemsSource), source: this));
            parent.Children.Insert(parent.Children.IndexOf(this) + 1, rows);
        }

        public void AdjustHeight(ViewCell viewCell)
        {
            if (!this.cells.Contains(viewCell))
            {
                var height = this.CalculateCellHeight(viewCell);
                this.HeightRequest += height;
                this.cells.Add(viewCell);
            }
        }

        public double CalculateCellHeight(ViewCell viewCell)
        {
            var cellSizeRequest = viewCell.View.Measure(this.Width, double.MaxValue, MeasureFlags.IncludeMargins);
            return cellSizeRequest.Request.Height;
        }

        public void UpdateListViewHeight()
        {
            if (!this.TemplatedItems.All(cell => cell is ViewCell))
            {
                return;
            }

            this.HeightRequest = this.CalculateHeight();
        }

        protected override SizeRequest OnMeasure(double widthConstraint, double heightConstraint)
        {
            return base.OnMeasure(widthConstraint, heightConstraint);
        }

        private double CalculateHeight()
        {
            double height = 0;

            foreach (var cell in this.TemplatedItems)
            {
                var viewCell = (ViewCell)cell;

                height += this.CalculateCellHeight(viewCell);
            }

            return height;
        }

        private void OnItemAppearing(object sender, ItemVisibilityEventArgs itemVisibilityEventArgs)
        {
            var source = itemVisibilityEventArgs.Item;

            foreach (Cell cell in this.TemplatedItems)
            {
                if (cell.BindingContext == source)
                {
                    var viewCell = (ViewCell)cell;
                    if (!this.cells.Contains(source))
                    {
                        this.HeightRequest += this.CalculateCellHeight(viewCell);
                        this.cells.Add(source);
                    }
                }
            }
        }
    }
}