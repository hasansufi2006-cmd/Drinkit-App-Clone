using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace DrinkItClone.Presentation;

public sealed partial class CartPage : Page
{
    public CartPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            HeaderStoreText.Text = $"🐋 {Catalog.Data.Store.Name}";
            HeaderPrepText.Text = $"we'll prepare it in ~{Catalog.Data.Store.PrepMinutes} min";
            PaymentLabelText.Text = Catalog.Data.CartConfig?.Payment?.AddLabel ?? "";
            Ui.PressFeedback(PaymentChip);
            Rebuild();
            Ui.AnimateEntrance((FrameworkElement)Content);
            Ui.PressFeedback(PayBar);
            Flow.Log(nameof(CartPage), "page", "loaded", $"items={Cart.Count} total={Cart.Total:0.0#}");
        };
    }

    private void Rebuild()
    {
        ItemsPanel.Children.Clear();
        foreach (var item in Cart.Items.ToList())
        {
            ItemsPanel.Children.Add(BuildRow(item));
        }
        if (Cart.Items.Count == 0)
        {
            ItemsPanel.Children.Add(new TextBlock
            {
                Text = "Your cart is empty", FontSize = 15,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 138, 147, 166)),
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 60, 0, 0),
            });
        }
        PayTotalText.Text = Cart.Total.ToString("0.0#");
        BuildSections();
    }

    private Border BuildRow(CartItem item)
    {
        var grid = new Grid { ColumnSpacing = 12 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var img = new Border
        {
            Width = 64, Height = 64, CornerRadius = new CornerRadius(16),
            Background = new SolidColorBrush(Colors.White),
            Child = string.IsNullOrEmpty(item.Image) ? null : new Image
            {
                Source = Ui.Asset(item.Image),
                Stretch = Stretch.UniformToFill,
            },
        };
        Grid.SetColumn(img, 0);
        grid.Children.Add(img);

        var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 3 };
        mid.Children.Add(new TextBlock
        {
            Text = item.Name, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)), TextWrapping = TextWrapping.Wrap,
        });
        mid.Children.Add(new TextBlock
        {
            Text = $"{item.Size} · {item.Price:0.0#}", FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 138, 147, 166)),
        });
        foreach (var group in item.Modifiers.GroupBy(m => m))
        {
            mid.Children.Add(new TextBlock
            {
                Text = group.Count() > 1 ? $"+ {group.Key} ×{group.Count()}" : $"+ {group.Key}",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 107, 121, 148)),
            });
        }
        Grid.SetColumn(mid, 1);
        grid.Children.Add(mid);

        // stepper
        var stepper = new Border
        {
            Height = 36, CornerRadius = new CornerRadius(18),
            Background = new SolidColorBrush(Colors.White),
            VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0),
        };
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
        var minus = new TextBlock { Text = "−", FontSize = 17, Padding = new Thickness(10, 6, 10, 6), Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)) };
        minus.Tapped += (_, e) =>
        {
            e.Handled = true;
            Cart.SetQuantity(item, item.Quantity - 1);
            Flow.Log(nameof(CartPage), $"stepper:{item.Name}", "decrement", $"qty={item.Quantity} total={Cart.Total:0.0#}");
            Rebuild();
        };
        var plus = new TextBlock { Text = "+", FontSize = 17, Padding = new Thickness(10, 6, 10, 6), Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)) };
        plus.Tapped += (_, e) =>
        {
            e.Handled = true;
            Cart.SetQuantity(item, item.Quantity + 1);
            Flow.Log(nameof(CartPage), $"stepper:{item.Name}", "increment", $"qty={item.Quantity} total={Cart.Total:0.0#}");
            Rebuild();
        };
        sp.Children.Add(minus);
        sp.Children.Add(new TextBlock { Text = item.Quantity.ToString(), FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)) });
        sp.Children.Add(plus);
        stepper.Child = sp;
        Grid.SetColumn(stepper, 2);
        grid.Children.Add(stepper);

        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(255, 241, 244, 249)),
            CornerRadius = new CornerRadius(20), Padding = new Thickness(10),
            Child = grid,
        };
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(CartPage), "page", "shown", $"items={Cart.Count}");
        Rebuild();
    }

    private void OnBackTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "back", "-");

    private void OnPaymentTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Log(nameof(CartPage), "payment-method", "select", "add-card");

    private void OnPayTapped(object sender, TappedRoutedEventArgs e)
    {
        if (Cart.Items.Count == 0)
        {
            Flow.Log(nameof(CartPage), "pay-bar", "tap-ignored", "cart empty");
            return;
        }
        Flow.Log(nameof(CartPage), "pay-bar", "pay", $"total={Cart.Total:0.0#} items={Cart.Count}");
        Cart.Clear();
        Flow.Navigate(this, "pay-bar", "OrderStatus");
    }
}
