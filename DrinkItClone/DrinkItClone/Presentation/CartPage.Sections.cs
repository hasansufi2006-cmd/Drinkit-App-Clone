using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

// Checkout sections below the item list: upsell, discounts, photo-on-receipt.
public sealed partial class CartPage
{
    private static readonly Color Ink = Color.FromArgb(255, 30, 30, 30);
    private static readonly Color CardBg = Color.FromArgb(255, 241, 244, 249);
    private static readonly Color DimText = Color.FromArgb(255, 138, 147, 166);

    private static Color Hex(string hex)
    {
        var v = hex.TrimStart('#');
        return Color.FromArgb(255, Convert.ToByte(v[..2], 16), Convert.ToByte(v[2..4], 16), Convert.ToByte(v[4..6], 16));
    }

    private void BuildSections()
    {
        SectionsPanel.Children.Clear();
        var cc = Catalog.Data.CartConfig;
        if (cc is null) return;
        if (cc.Upsell is { } upsell) AddSection(upsell.Title, BuildUpsellRow(upsell));
        if (cc.Discount is { } discount) AddSection(discount.Title, BuildDiscountCard(discount));
        if (cc.PhotoOnReceipt is { } photo) AddSection(photo.Title, BuildPhotoCard(photo));
    }

    private void AddSection(string title, UIElement body)
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(new TextBlock
        {
            Text = title, FontSize = 17, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Ink),
        });
        panel.Children.Add(body);
        SectionsPanel.Children.Add(panel);
    }

    private UIElement BuildUpsellRow(CartUpsellDef upsell)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var id in upsell.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            var panel = new StackPanel { Spacing = 5, Padding = new Thickness(10, 10, 10, 10) };

            var imageHost = new Grid { Height = 72 };
            var displayImage = Catalog.DisplayImage(p);
            if (displayImage is null)
            {
                imageHost.Children.Add(new TextBlock { Text = "🥐", FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            }
            else
            {
                imageHost.Children.Add(new Image { Source = Ui.Asset(displayImage), Stretch = Stretch.Uniform });
            }
            panel.Children.Add(imageHost);

            panel.Children.Add(new TextBlock
            {
                Text = p.Name, FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Height = 32,
                Foreground = new SolidColorBrush(Ink),
            });
            var bottom = new Grid();
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottom.Children.Add(new TextBlock
            {
                Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Center,
            });
            var plus = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(Colors.White),
                Child = new TextBlock { Text = "+", FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ink) },
            };
            plus.Tapped += (_, e) =>
            {
                e.Handled = true;
                Cart.Add(p.Name, p.Sizes[0].Id == "STD" ? "—" : p.Sizes[0].Id, p.Sizes[0].Price, Catalog.DisplayImage(p) ?? "");
                Flow.Log(nameof(CartPage), $"upsell:{p.Id}", "add-to-cart", $"total={Cart.Total:0.0#}");
                Rebuild();
            };
            Ui.PressFeedback(plus);
            Grid.SetColumn(plus, 1);
            bottom.Children.Add(plus);
            panel.Children.Add(bottom);

            row.Children.Add(new Border { Width = 112, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(CardBg), Child = panel });
        }
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            Content = row,
        };
    }

    private UIElement BuildDiscountCard(CartDiscountDef discount)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 12, 14, 12),
            Background = new SolidColorBrush(discount.Tint is null ? CardBg : Hex(discount.Tint)),
            Child = new TextBlock
            {
                Text = discount.Text, FontSize = 13, TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Ink),
            },
        };
    }

    private UIElement BuildPhotoCard(CartPhotoDef photo)
    {
        var grid = new Grid { ColumnSpacing = 12, Padding = new Thickness(12, 12, 12, 12) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new Border
        {
            Width = 52, Height = 52, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Colors.White),
            Child = new TextBlock { Text = "📸", FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var right = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(new TextBlock { Text = photo.Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(DimText) });
        var cta = new Border
        {
            Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = photo.Cta, FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(255, 31, 71, 215)) },
        };
        cta.Tapped += (_, _) => Flow.Log(nameof(CartPage), "photo-on-receipt", "add-photo");
        Ui.PressFeedback(cta);
        right.Children.Add(cta);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        return new Border { Background = new SolidColorBrush(CardBg), CornerRadius = new CornerRadius(16), Child = grid };
    }
}
