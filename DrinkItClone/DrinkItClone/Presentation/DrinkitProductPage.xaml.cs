using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

public sealed partial class DrinkitProductPage : Page
{
    private bool _isFavorite;
    private string _size = "M";
    private readonly Dictionary<string, int> _modifiers = new(); // modifier id -> qty

    private ProductDef Current => Catalog.Selected;

    private decimal RunningTotal =>
        Catalog.PriceOf(Current, _size) + _modifiers.Sum(kv => Catalog.Modifier(kv.Key).Price * kv.Value);

    private void RefreshPrice() => AddPriceText.Text = $"+  {RunningTotal:0.0#}";

    public DrinkitProductPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            Ui.AnimateEntrance((FrameworkElement)Content);
            Ui.PressFeedback(SizeMCircle, SizeLHit, AddPriceText);
            Flow.Log(nameof(DrinkitProductPage), "page", "loaded");
        };
    }

    private void OnHeartTapped(object sender, TappedRoutedEventArgs e)
    {
        _isFavorite = !_isFavorite;
        HeartIcon.Foreground = new SolidColorBrush(_isFavorite
            ? Color.FromArgb(255, 235, 60, 90)
            : Color.FromArgb(89, 37, 37, 37));
        Flow.Log(nameof(DrinkitProductPage), "heart", "toggle", $"favorite={_isFavorite}");
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ApplyProduct();
        Flow.Log(nameof(DrinkitProductPage), "page", "shown", $"product={Current.Name}");
        // capture harness: DRINKIT_CUSTOMIZE=1 opens the customize state for deterministic screenshots
        if (Environment.GetEnvironmentVariable("DRINKIT_CUSTOMIZE") == "1")
        {
            _ = DispatcherQueue.TryEnqueue(async () =>
            {
                await Task.Delay(1200);
                OpenCustomize("vanilla");
            });
        }
    }

    private void ApplyProduct()
    {
        _modifiers.Clear();
        CloseCustomize();
        SheetOverlay.Visibility = Visibility.Collapsed;

        TitleText.Text = Current.Name;
        var image = Catalog.DisplayImage(Current);
        var scene = Catalog.HasHeroScene(Current);

        var tint = Current.SceneTint ?? "#4E5930";
        PageRoot.Background = new SolidColorBrush(ParseHex(tint));
        TopGradient.Visibility = scene ? Visibility.Visible : Visibility.Collapsed;
        ModifierBand.Visibility = scene ? Visibility.Visible : Visibility.Collapsed;
        BottomBand.Visibility = scene ? Visibility.Visible : Visibility.Collapsed;

        // food hides the size selector; the add pill takes the full row
        SizePill.Visibility = Current.Kind == "food" ? Visibility.Collapsed : Visibility.Visible;

        HeroImage.Source = image is null ? null
            : Ui.Asset(image);
        HeroImage.Stretch = scene ? Stretch.UniformToFill : Stretch.Uniform;
        HeroImage.MaxHeight = scene ? double.PositiveInfinity : 260;
        HeroImage.Margin = scene ? new Thickness(0) : new Thickness(48, 24, 48, 24);
        HeroImage.VerticalAlignment = scene ? VerticalAlignment.Stretch : VerticalAlignment.Center;

        var n = Current.Nutrition;
        NutCaffeine.Text = n?.CaffeineMg is int mg ? $"{mg} mg" : "—";
        NutKcal.Text = n is null ? "—" : $"{n.Kcal} kcal";
        NutProtein.Text = n is null ? "—" : $"{n.ProteinG:0.0} g";
        NutFats.Text = n is null ? "—" : $"{n.FatsG:0.0} g";
        NutCarbs.Text = n is null ? "—" : $"{n.CarbsG:0.0} g";

        BuildModifierCards();

        _size = "M";
        SizeMLabel.Text = "M";
        SizeMSub.Text = FormatMl(Catalog.SizeOf(Current, "M"));
        SizeLLabel.Text = "L";
        RefreshPrice();
    }

    private static string FormatMl(SizeDef s) => s.Ml is int ml ? $"{ml} ml" : "";

    private static Color ParseHex(string hex)
    {
        var v = hex.TrimStart('#');
        return Color.FromArgb(255,
            Convert.ToByte(v[..2], 16), Convert.ToByte(v[2..4], 16), Convert.ToByte(v[4..6], 16));
    }

    private void BuildModifierCards()
    {
        ModifierCards.Children.Clear();
        foreach (var id in Current.ModifierIds)
        {
            var m = Catalog.Modifier(id);
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = m.Icon is null ? 2 : 5 };
            if (m.Icon is not null)
            {
                panel.Children.Add(new Image
                {
                    Source = Ui.Asset(m.Icon),
                    Height = 46,
                });
            }
            else
            {
                panel.Children.Add(new TextBlock
                {
                    Text = "+", FontSize = 24, TextAlignment = TextAlignment.Center,
                    Foreground = new SolidColorBrush(Colors.White),
                });
            }
            panel.Children.Add(new TextBlock
            {
                Text = m.Name, Foreground = new SolidColorBrush(Colors.White), FontSize = 12.5,
                TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, LineHeight = 15,
            });
            var cardBorder = new Border
            {
                Width = 103, Height = 115, CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(m.Tint is null ? Color.FromArgb(66, 255, 255, 255) : ParseHex(m.Tint)),
                Child = panel,
            };
            var modifierId = id;
            cardBorder.Tapped += (_, _) => OpenCustomize(modifierId);
            Ui.PressFeedback(cardBorder);
            ModifierCards.Children.Add(cardBorder);
        }
    }

    private void OnCloseTapped(object sender, TappedRoutedEventArgs e)
    {
        if (_customizeOpen)
        {
            CloseCustomize();
            Flow.Log(nameof(DrinkitProductPage), "close-x", "close-customize");
            return;
        }
        Flow.Navigate(this, "close-x", "-");
    }

    private void OnIngredientsTapped(object sender, TappedRoutedEventArgs e)
    {
        SheetBody.Text = Current.Ingredients ?? "";
        SheetOverlay.Visibility = Visibility.Visible;
        Flow.Log(nameof(DrinkitProductPage), "ingredients-chip", "open-sheet");
    }

    private void OnSheetDismiss(object sender, TappedRoutedEventArgs e)
    {
        SheetOverlay.Visibility = Visibility.Collapsed;
        Flow.Log(nameof(DrinkitProductPage), "ingredients-sheet", "dismiss");
    }

    private void OnSizeMTapped(object sender, TappedRoutedEventArgs e)
    {
        e.Handled = true;
        SetSize(_size == "M" ? "L" : "M");
    }

    private void OnSizeLTapped(object sender, TappedRoutedEventArgs e)
    {
        e.Handled = true;
        SetSize(_size == "M" ? "L" : "M");
    }

    private void SetSize(string size)
    {
        _size = size;
        SizeMLabel.Text = size;
        SizeMSub.Text = FormatMl(Catalog.SizeOf(Current, size));
        SizeLLabel.Text = size == "M" ? "L" : "M";
        RefreshPrice();
        Flow.Log(nameof(DrinkitProductPage), "size-selector", "select", $"size={size} price={RunningTotal:0.0#}");
    }

    private void OnAddTapped(object sender, TappedRoutedEventArgs e)
    {
        var modifierNames = _modifiers.SelectMany(kv => Enumerable.Repeat(Catalog.Modifier(kv.Key).Name, kv.Value)).ToList();
        var size = Current.Kind == "food" ? "—" : _size;
        Cart.Add(Current.Name, size, RunningTotal, Catalog.DisplayImage(Current) ?? "", modifierNames);
        Flow.Log(nameof(DrinkitProductPage), "add-pill", "add-to-cart",
            $"product={Current.Name} size={size} mods={_modifiers.Count} price={RunningTotal:0.0#} cartTotal={Cart.Total:0.0#}");
        Flow.Navigate(this, "add-pill", "CartPage");
    }
}
