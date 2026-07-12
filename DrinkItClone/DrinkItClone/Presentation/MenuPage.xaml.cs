using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace DrinkItClone.Presentation;

public sealed partial class MenuPage : Page
{
    private string _category = "Coffee";

    public MenuPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            Cart.Changed += UpdateCartPill;
            UpdateCartPill();
            StoreNameText.Text = Catalog.Data.Store.Name;
            BuildChips();
            BuildGrid();
            Ui.AnimateEntrance((FrameworkElement)Content);
            Ui.PressFeedback(CartPill, StoreSelector);
            Flow.RootNavigator = this.Navigator();
            Flow.Log(nameof(MenuPage), "page", "loaded");
        };
        Unloaded += (_, _) => Cart.Changed -= UpdateCartPill;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(MenuPage), "page", "shown");
    }

    private void BuildChips()
    {
        ChipsPanel.Children.Clear();
        foreach (var cat in Catalog.Categories)
        {
            var selected = cat == _category;
            var chip = new Border
            {
                Background = new SolidColorBrush(selected ? Color.FromArgb(255, 31, 71, 215) : Color.FromArgb(255, 241, 244, 249)),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(16, 8, 16, 8),
                Child = new TextBlock
                {
                    Text = cat, FontSize = 13,
                    FontWeight = selected ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
                    Foreground = new SolidColorBrush(selected ? Colors.White : Color.FromArgb(255, 30, 30, 30)),
                },
            };
            chip.Tapped += (_, _) =>
            {
                _category = cat;
                Flow.Log(nameof(MenuPage), $"chip:{cat}", "filter", $"category={cat}");
                BuildChips();
                BuildGrid();
            };
            Ui.PressFeedback(chip);
            ChipsPanel.Children.Add(chip);
        }
    }

    private void BuildGrid()
    {
        ProductGrid.Children.Clear();
        var items = Catalog.Products.Where(p => p.Categories.Contains(_category)).ToList();
        if (items.Count == 0)
        {
            var empty = new TextBlock
            {
                Text = "Nothing here yet — new drinks coming soon",
                FontSize = 14, Foreground = new SolidColorBrush(Color.FromArgb(255, 138, 147, 166)),
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 48, 0, 0),
            };
            Grid.SetColumnSpan(empty, 2);
            ProductGrid.Children.Add(empty);
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var card = BuildCard(items[i]);
            Grid.SetRow(card, i / 2);
            Grid.SetColumn(card, i % 2);
            ProductGrid.Children.Add(card);
        }
    }

    private Border BuildCard(ProductDef p)
    {
        var displayImage = Catalog.DisplayImage(p);
        var imageHost = new Border
        {
            CornerRadius = new CornerRadius(20, 20, 0, 0), Height = 130,
            Background = displayImage is null
                ? new SolidColorBrush(Color.FromArgb(255, 226, 232, 242))
                : null,
            Child = displayImage is null
                ? new TextBlock
                {
                    Text = "☕", FontSize = 34,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                }
                : new Image
                {
                    Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")),
                    Stretch = Catalog.HasHeroScene(p) ? Stretch.UniformToFill : Stretch.Uniform,
                    Margin = Catalog.HasHeroScene(p) ? new Thickness(0) : new Thickness(16),
                },
        };
        var info = new StackPanel { Padding = new Thickness(12, 10, 12, 12), Spacing = 6 };
        info.Children.Add(new TextBlock
        {
            Text = p.Name, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)), TextWrapping = TextWrapping.Wrap,
        });
        info.Children.Add(new Border
        {
            Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(10, 5, 10, 5), HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 13,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 31, 71, 215)),
            },
        });

        var stack = new StackPanel();
        stack.Children.Add(imageHost);
        stack.Children.Add(info);

        var card = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(255, 241, 244, 249)),
            CornerRadius = new CornerRadius(20), Child = stack,
            Opacity = p.Available ? 1.0 : 0.45,
        };
        card.Tapped += (_, _) =>
        {
            if (!p.Available)
            {
                Flow.Log(nameof(MenuPage), $"product:{p.Id}", "blocked", "unavailable");
                return;
            }
            Catalog.Selected = p;
            Flow.Navigate(this, $"product:{p.Id}", "DrinkitProduct", $"price={p.Sizes[0].Price:0.0}");
        };
        Ui.PressFeedback(card);
        return card;
    }

    private void UpdateCartPill()
    {
        CartPill.Visibility = Cart.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CartCountText.Text = $"Cart · {Cart.Count}";
        CartTotalText.Text = Cart.Total.ToString("0.0");
    }

    private void OnProductTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "product-card", "DrinkitProduct");

    private void OnCartTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "cart-pill", "CartPage", $"count={Cart.Count} total={Cart.Total:0.0#}");

    private void OnStoresTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "stores-button", "Stores");

    private void OnReferTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "gifts-button", "Refer");
}
