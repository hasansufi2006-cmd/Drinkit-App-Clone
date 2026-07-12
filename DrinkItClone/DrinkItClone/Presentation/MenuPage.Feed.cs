using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace DrinkItClone.Presentation;

// Feed section renderers for the "for you" home tab. One builder per catalog feed type.
public sealed partial class MenuPage
{
    private static readonly Color Ink = Color.FromArgb(255, 30, 30, 30);
    private static readonly Color CardBg = Color.FromArgb(255, 241, 244, 249);
    private static readonly Color Blue = Color.FromArgb(255, 31, 71, 215);
    private static readonly Color DimText = Color.FromArgb(255, 138, 147, 166);

    private static Color Hex(string hex)
    {
        var v = hex.TrimStart('#');
        return Color.FromArgb(255, Convert.ToByte(v[..2], 16), Convert.ToByte(v[2..4], 16), Convert.ToByte(v[4..6], 16));
    }

    private void BuildFeed()
    {
        FeedHost.Children.Clear();
        foreach (var section in Catalog.Data.Feed)
        {
            switch (section.Type)
            {
                case "promos": AddSection(section.Title, BuildPromosRow()); break;
                case "loyalty": AddSection(Catalog.Data.Loyalty!.Title, BuildLoyaltyCard()); break;
                case "gift": AddSection(Catalog.Data.Gift!.Title, BuildGiftCard()); break;
                case "productCarousel": AddSection(section.Title, BuildProductCarousel(section)); break;
                case "compactList": AddSection(section.Title, BuildCompactRow(section)); break;
                case "bigCards": AddSection(section.Title, BuildBigCardsRow(section)); break;
            }
        }
        Flow.Log(nameof(MenuPage), "feed", "built", $"sections={FeedHost.Children.Count}");
    }

    private void AddSection(string? title, UIElement body)
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(0, 10, 0, 10) };
        if (!string.IsNullOrEmpty(title))
        {
            panel.Children.Add(new TextBlock
            {
                Text = title, FontSize = 17, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink), Margin = new Thickness(20, 0, 20, 0),
            });
        }
        panel.Children.Add(body);
        FeedHost.Children.Add(panel);
    }

    private static ScrollViewer HorizontalRow(StackPanel content)
    {
        content.Orientation = Orientation.Horizontal;
        content.Spacing = 10;
        content.Padding = new Thickness(20, 0, 20, 0);
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            Content = content,
        };
    }

    private static Image? AssetImage(string? file, double height)
        => file is null ? null : new Image
        {
            Source = new BitmapImage(new Uri($"ms-appx:///Assets/{file}")),
            Height = height, Stretch = Stretch.Uniform,
        };

    // ---- promos: horizontal cards with title + illustration + Apply pill ----
    private UIElement BuildPromosRow()
    {
        var row = new StackPanel();
        foreach (var promo in Catalog.Data.Promos)
        {
            var grid = new Grid { Padding = new Thickness(14, 12, 14, 12) };
            grid.Children.Add(new TextBlock
            {
                Text = promo.Title, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 200,
                Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left,
            });
            if (AssetImage(promo.Image, 74) is Image img)
            {
                img.HorizontalAlignment = HorizontalAlignment.Right;
                img.VerticalAlignment = VerticalAlignment.Bottom;
                grid.Children.Add(img);
            }
            var apply = new Border
            {
                Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(16),
                Padding = new Thickness(16, 7, 16, 7),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock { Text = promo.Cta, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Blue) },
            };
            apply.Tapped += (_, e) => { e.Handled = true; Flow.Log(nameof(MenuPage), $"promo:{promo.Id}", "apply"); };
            Ui.PressFeedback(apply);
            grid.Children.Add(apply);

            row.Children.Add(new Border
            {
                Width = 252, Height = 160, CornerRadius = new CornerRadius(20),
                Background = new SolidColorBrush(promo.Tint is null ? CardBg : Hex(promo.Tint)),
                Child = grid,
            });
        }
        return HorizontalRow(row);
    }

    // ---- loyalty: progress card toward the next reward box ----
    private UIElement BuildLoyaltyCard()
    {
        var l = Catalog.Data.Loyalty!;
        var panel = new StackPanel { Spacing = 6, Padding = new Thickness(16, 14, 16, 16) };
        panel.Children.Add(new TextBlock
        {
            Text = $"⏱ {l.DaysLeft} days left", FontSize = 12, Foreground = new SolidColorBrush(DimText),
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"{l.Remaining:0.0#} more", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Ink),
        });
        panel.Children.Add(new TextBlock
        {
            Text = "until the Kitbox", FontSize = 14, Foreground = new SolidColorBrush(Ink), Margin = new Thickness(0, -4, 0, 6),
        });

        var fraction = l.Target <= 0 ? 0 : Math.Clamp((double)(1 - l.Remaining / l.Target), 0.02, 1.0);
        var track = new Grid { Height = 10 };
        track.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(255, 222, 229, 240)), CornerRadius = new CornerRadius(5) });
        var fill = new Border
        {
            Background = new SolidColorBrush(Blue), CornerRadius = new CornerRadius(5),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        track.SizeChanged += (_, _) => fill.Width = track.ActualWidth * fraction;
        track.Children.Add(fill);
        var progressRow = new Grid();
        progressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        progressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        progressRow.Children.Add(track);
        var giftIcon = new TextBlock { Text = "🎁", FontSize = 15, Margin = new Thickness(8, -4, 0, 0) };
        Grid.SetColumn(giftIcon, 1);
        progressRow.Children.Add(giftIcon);
        panel.Children.Add(progressRow);

        return new Border
        {
            Background = new SolidColorBrush(CardBg), CornerRadius = new CornerRadius(20),
            Margin = new Thickness(20, 0, 20, 0), Child = panel,
        };
    }

    // ---- gift: pay-it-forward card ----
    private UIElement BuildGiftCard()
    {
        var g = Catalog.Data.Gift!;
        var grid = new Grid { Padding = new Thickness(16, 14, 16, 14), ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        UIElement circleChild = AssetImage(g.Image, 118) is Image img
            ? img
            : new TextBlock { Text = "🎁", FontSize = 40, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (circleChild is Image ci) ci.Stretch = Stretch.UniformToFill;
        var circle = new Border
        {
            Width = 118, Height = 118, CornerRadius = new CornerRadius(59),
            Background = new SolidColorBrush(CardBg),
            Child = circleChild,
        };
        grid.Children.Add(circle);

        var right = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(new TextBlock { Text = g.CardTitle, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Ink) });
        right.Children.Add(new TextBlock { Text = g.Subtitle, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(DimText) });
        var cta = new Border
        {
            Background = new SolidColorBrush(Blue), CornerRadius = new CornerRadius(19),
            Padding = new Thickness(20, 9, 20, 9), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0),
            Child = new TextBlock { Text = g.Cta, FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Colors.White) },
        };
        cta.Tapped += (_, _) => Flow.Navigate(this, "gift-cta", "Refer");
        Ui.PressFeedback(cta);
        right.Children.Add(cta);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);

        return new Border { Margin = new Thickness(20, 0, 20, 0), Child = grid };
    }

    // ---- productCarousel: small cards; unavailable products render the out-of-stock state ----
    private UIElement BuildProductCarousel(FeedSectionDef section)
    {
        var row = new StackPanel();
        foreach (var id in section.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            row.Children.Add(BuildCarouselCard(p));
        }
        return HorizontalRow(row);
    }

    private Border BuildCarouselCard(ProductDef p)
    {
        var panel = new StackPanel { Spacing = 6, Padding = new Thickness(10, 10, 10, 12) };

        var imageHost = new Grid { Height = 92 };
        var displayImage = Catalog.DisplayImage(p);
        if (displayImage is null)
        {
            imageHost.Children.Add(new TextBlock { Text = "☕", FontSize = 30, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        }
        else
        {
            imageHost.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")),
                Stretch = Stretch.Uniform, Opacity = p.Available ? 1.0 : 0.35,
            });
        }
        if (!p.Available)
        {
            imageHost.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(200, 120, 126, 140)), CornerRadius = new CornerRadius(11),
                Padding = new Thickness(10, 4, 10, 4), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = "I ran out", FontSize = 11.5, Foreground = new SolidColorBrush(Colors.White) },
            });
        }
        panel.Children.Add(imageHost);

        panel.Children.Add(new TextBlock
        {
            Text = p.Name, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Height = 34,
            Foreground = new SolidColorBrush(p.Available ? Ink : DimText),
        });

        if (p.Available)
        {
            var bottom = new Grid();
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottom.Children.Add(new TextBlock
            {
                Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Center,
            });
            var plus = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(Colors.White),
                Child = new TextBlock { Text = "+", FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ink) },
            };
            plus.Tapped += (_, e) =>
            {
                e.Handled = true;
                Cart.Add(p.Name, p.Sizes[0].Id, p.Sizes[0].Price, Catalog.DisplayImage(p) ?? "");
                Flow.Log(nameof(MenuPage), $"feed-plus:{p.Id}", "add-to-cart", $"total={Cart.Total:0.0#}");
            };
            Ui.PressFeedback(plus);
            Grid.SetColumn(plus, 1);
            bottom.Children.Add(plus);
            panel.Children.Add(bottom);
        }
        else
        {
            var comeBack = new Border
            {
                Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(15),
                Padding = new Thickness(12, 6, 12, 6), HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = "Come back!", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Ink) },
            };
            comeBack.Tapped += (_, e) => { e.Handled = true; Flow.Log(nameof(MenuPage), $"feed-notify:{p.Id}", "notify-me"); };
            Ui.PressFeedback(comeBack);
            panel.Children.Add(comeBack);
        }

        var card = new Border { Width = 128, CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(CardBg), Child = panel };
        card.Tapped += (_, _) =>
        {
            if (!p.Available) { Flow.Log(nameof(MenuPage), $"feed-card:{p.Id}", "blocked", "unavailable"); return; }
            Catalog.Selected = p;
            Flow.Navigate(this, $"feed-card:{p.Id}", "DrinkitProduct");
        };
        Ui.PressFeedback(card);
        return card;
    }

    // ---- compactList: wide icon + name + price cards ----
    private UIElement BuildCompactRow(FeedSectionDef section)
    {
        var row = new StackPanel();
        foreach (var id in section.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            var grid = new Grid { Padding = new Thickness(12, 10, 12, 10), ColumnSpacing = 12 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var displayImage = Catalog.DisplayImage(p);
            grid.Children.Add(new Border
            {
                Width = 54, Height = 54, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Colors.White),
                Child = displayImage is null
                    ? new TextBlock { Text = "☕", FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    : new Image { Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")), Stretch = Stretch.Uniform, Margin = new Thickness(6) },
            });

            var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
            mid.Children.Add(new TextBlock { Text = p.Name, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Foreground = new SolidColorBrush(Ink) });
            mid.Children.Add(new TextBlock { Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(DimText) });
            Grid.SetColumn(mid, 1);
            grid.Children.Add(mid);

            var chevron = new TextBlock { Text = "›", FontSize = 20, Foreground = new SolidColorBrush(DimText), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(chevron, 2);
            grid.Children.Add(chevron);

            var card = new Border { Width = 300, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(CardBg), Child = grid };
            card.Tapped += (_, _) =>
            {
                Catalog.Selected = p;
                Flow.Navigate(this, $"feed-compact:{p.Id}", "DrinkitProduct");
            };
            Ui.PressFeedback(card);
            row.Children.Add(card);
        }
        return HorizontalRow(row);
    }

    // ---- bigCards: large photo cards ----
    private UIElement BuildBigCardsRow(FeedSectionDef section)
    {
        var row = new StackPanel();
        foreach (var id in section.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            var panel = new StackPanel();
            var displayImage = Catalog.DisplayImage(p);
            panel.Children.Add(new Border
            {
                Height = 250, CornerRadius = new CornerRadius(20, 20, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(255, 226, 232, 242)),
                Child = displayImage is null
                    ? new TextBlock { Text = "🥣", FontSize = 46, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    : new Image { Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")), Stretch = Stretch.UniformToFill },
            });

            var info = new Grid { Padding = new Thickness(14, 10, 14, 14) };
            info.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            info.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel { Spacing = 4 };
            left.Children.Add(new TextBlock { Text = p.Name, FontSize = 14.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Foreground = new SolidColorBrush(Ink) });
            left.Children.Add(new TextBlock { Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Ink) });
            info.Children.Add(left);
            var plus = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = new SolidColorBrush(Colors.White),
                VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock { Text = "+", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ink) },
            };
            plus.Tapped += (_, e) =>
            {
                e.Handled = true;
                Cart.Add(p.Name, p.Sizes[0].Id, p.Sizes[0].Price, Catalog.DisplayImage(p) ?? "");
                Flow.Log(nameof(MenuPage), $"feed-plus:{p.Id}", "add-to-cart", $"total={Cart.Total:0.0#}");
            };
            Ui.PressFeedback(plus);
            Grid.SetColumn(plus, 1);
            info.Children.Add(plus);
            panel.Children.Add(new Border { Background = new SolidColorBrush(CardBg), CornerRadius = new CornerRadius(0, 0, 20, 20), Child = info });

            var card = new Border { Width = 320, CornerRadius = new CornerRadius(20), Child = panel };
            card.Tapped += (_, _) =>
            {
                Catalog.Selected = p;
                Flow.Navigate(this, $"feed-big:{p.Id}", "DrinkitProduct");
            };
            Ui.PressFeedback(card);
            row.Children.Add(card);
        }
        return HorizontalRow(row);
    }
}
