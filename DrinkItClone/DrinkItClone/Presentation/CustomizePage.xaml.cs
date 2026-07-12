using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

public sealed partial class CustomizePage : Page
{
    private IReadOnlyList<ModifierDef> Options =>
        Catalog.Selected.CustomizeIds.Select(Catalog.Modifier).ToList();

    private decimal BasePrice => Catalog.PriceOf(Catalog.Selected, "M");

    private readonly Dictionary<string, int> _selection = new();

    public CustomizePage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            if (_selection.Count == 0 && Catalog.Selected.CustomizeIds.Contains("vanilla"))
            {
                _selection["vanilla"] = 1;
            }
            var n = Catalog.Selected.Nutrition;
            NutCaffeine.Text = n?.CaffeineMg is int mg ? $"{mg} mg" : "—";
            NutKcal.Text = n is null ? "—" : $"{n.Kcal} kcal";
            NutProtein.Text = n is null ? "—" : $"{n.ProteinG:0.0} g";
            NutFats.Text = n is null ? "—" : $"{n.FatsG:0.0} g";
            NutCarbs.Text = n is null ? "—" : $"{n.CarbsG:0.0} g";
            SizeMSub.Text = Catalog.SizeOf(Catalog.Selected, "M").Ml is int ml ? $"{ml} ml" : "";
            BuildGrid();
            Ui.AnimateEntrance((FrameworkElement)Content);
            Flow.Log(nameof(CustomizePage), "page", "loaded");
        };
    }

    private decimal CurrentPrice =>
        BasePrice + _selection.Sum(kv => Catalog.Modifier(kv.Key).Price * kv.Value);

    private void BuildGrid()
    {
        IngredientGrid.Children.Clear();
        var options = Options;
        for (var i = 0; i < options.Count; i++)
        {
            var card = BuildCard(options[i], lastRow: i / 3 == (options.Count - 1) / 3);
            Grid.SetRow(card, i / 3);
            Grid.SetColumn(card, i % 3);
            IngredientGrid.Children.Add(card);
        }
        AddPriceText.Text = $"+ {CurrentPrice:0.0#}";
    }

    private Border BuildCard(ModifierDef ing, bool lastRow)
    {
        var selected = _selection.ContainsKey(ing.Id);
        var fg = new SolidColorBrush(selected ? Color.FromArgb(255, 30, 30, 30) : Colors.White);
        var fgDim = new SolidColorBrush(selected ? Color.FromArgb(150, 30, 30, 30) : Color.FromArgb(170, 255, 255, 255));

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };

        if (ing.Icon is not null)
        {
            panel.Children.Add(new Border
            {
                Width = 48, Height = 48, CornerRadius = new CornerRadius(12),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = new Image
                {
                    Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri($"ms-appx:///Assets/{ing.Icon}")),
                    Stretch = Stretch.UniformToFill,
                },
            });
        }
        else
        {
            panel.Children.Add(new TextBlock
            {
                Text = "+", FontSize = 24, TextAlignment = TextAlignment.Center, Foreground = fg,
            });
        }

        panel.Children.Add(new TextBlock
        {
            Text = ing.Name, FontSize = 14, TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap, Foreground = fg, Margin = new Thickness(0, 4, 0, 0),
        });
        if (ing.Price > 0)
        {
            panel.Children.Add(new TextBlock
            {
                Text = $"+{ing.Price:0.0#}", FontSize = 11.5, TextAlignment = TextAlignment.Center, Foreground = fgDim,
            });
        }

        if (selected)
        {
            var stepper = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 12,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0),
            };
            var minus = MakeStepButton("−");
            minus.Tapped += (_, e) => { e.Handled = true; Step(ing.Id, -1); };
            var plus = MakeStepButton("+");
            plus.Tapped += (_, e) => { e.Handled = true; Step(ing.Id, +1); };
            stepper.Children.Add(minus);
            stepper.Children.Add(new TextBlock
            {
                Text = _selection[ing.Id].ToString(), FontSize = 15,
                VerticalAlignment = VerticalAlignment.Center, Foreground = fg,
            });
            stepper.Children.Add(plus);
            panel.Children.Add(stepper);
        }
        else if (!lastRow)
        {
            panel.Children.Add(new TextBlock
            {
                Text = "+", FontSize = 17, TextAlignment = TextAlignment.Center,
                Foreground = fgDim, Margin = new Thickness(0, 10, 0, 0),
            });
        }

        var card = new Border
        {
            Height = lastRow ? 122 : 168, CornerRadius = new CornerRadius(20),
            Background = selected
                ? new SolidColorBrush(Colors.White)
                : new SolidColorBrush(Color.FromArgb(66, 255, 255, 255)),
            Child = panel,
        };
        card.Tapped += (_, _) => Toggle(ing.Id);
        return card;
    }

    private static Border MakeStepButton(string glyph) => new()
    {
        Width = 36, Height = 36, CornerRadius = new CornerRadius(18),
        Background = new SolidColorBrush(Color.FromArgb(18, 0, 0, 0)),
        Child = new TextBlock
        {
            Text = glyph, FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        },
    };

    private void Toggle(string id)
    {
        if (!_selection.Remove(id)) _selection[id] = 1;
        Flow.Log(nameof(CustomizePage), $"card:{id}", "toggle",
            $"selected={_selection.ContainsKey(id)} price={CurrentPrice:0.0#}");
        BuildGrid();
    }

    private void Step(string id, int delta)
    {
        var q = _selection.GetValueOrDefault(id) + delta;
        if (q <= 0) _selection.Remove(id);
        else _selection[id] = q;
        Flow.Log(nameof(CustomizePage), $"stepper:{id}", delta > 0 ? "increment" : "decrement",
            $"qty={q} price={CurrentPrice:0.0#}");
        BuildGrid();
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(CustomizePage), "page", "shown");
    }

    private void OnCloseTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "back", "-");

    private void OnAddTapped(object sender, TappedRoutedEventArgs e)
    {
        var p = Catalog.Selected;
        Cart.Add($"{p.Name} (custom)", "M", CurrentPrice, Catalog.DisplayImage(p) ?? "");
        Flow.Log(nameof(CustomizePage), "add-pill", "add-to-cart", $"price={CurrentPrice:0.0#} cartTotal={Cart.Total:0.0#}");
        Flow.Navigate(this, "add-pill", "CartPage");
    }
}
