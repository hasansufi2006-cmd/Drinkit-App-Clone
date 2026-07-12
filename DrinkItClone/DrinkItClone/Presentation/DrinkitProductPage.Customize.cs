using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

// Customize state: modifier grid + steppers rendered over the product scene.
public sealed partial class DrinkitProductPage
{
    private bool _customizeOpen;

    private void OpenCustomize(string? focusId = null)
    {
        if (Current.CustomizeIds.Count == 0)
        {
            Flow.Log(nameof(DrinkitProductPage), "customize", "no-options", $"product={Current.Id}");
            return;
        }
        if (focusId is not null && Current.CustomizeIds.Contains(focusId) && !_modifiers.ContainsKey(focusId))
        {
            _modifiers[focusId] = 1;
        }
        _customizeOpen = true;
        CustomizeHost.Visibility = Visibility.Visible;
        ModifierCards.Visibility = Visibility.Collapsed; // the carousel would bleed through the scrim
        BuildCustomizeGrid();
        RefreshPrice();
        Flow.Log(nameof(DrinkitProductPage), "customize", "open", $"focus={focusId}");
    }

    private void CloseCustomize()
    {
        _customizeOpen = false;
        CustomizeHost.Visibility = Visibility.Collapsed;
        ModifierCards.Visibility = Visibility.Visible;
        RefreshPrice();
    }

    private void BuildCustomizeGrid()
    {
        CustomizeHost.Children.Clear();
        var options = Current.CustomizeIds.Select(Catalog.Modifier).ToList();

        var grid = new Grid { RowSpacing = 10, ColumnSpacing = 10, Padding = new Thickness(14, 8, 14, 14) };
        for (var c = 0; c < 3; c++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var rows = (options.Count + 2) / 3;
        for (var r = 0; r < rows; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (var i = 0; i < options.Count; i++)
        {
            var card = BuildCustomizeCard(options[i], lastRow: i / 3 == (options.Count - 1) / 3);
            Grid.SetRow(card, i / 3);
            Grid.SetColumn(card, i % 3);
            grid.Children.Add(card);
        }

        var closeRow = new Grid { Padding = new Thickness(14, 10, 14, 0) };
        var back = new Border
        {
            Width = 38, Height = 38, CornerRadius = new CornerRadius(19),
            Background = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "←", FontSize = 15, Foreground = new SolidColorBrush(Colors.White), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        back.Tapped += (_, _) => { CloseCustomize(); Flow.Log(nameof(DrinkitProductPage), "customize", "close"); };
        Ui.PressFeedback(back);
        closeRow.Children.Add(back);

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        panel.Children.Add(closeRow);
        panel.Children.Add(new ScrollViewer { Content = grid, MaxHeight = 560 });

        var scrim = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(120, 20, 16, 10)),
            Child = panel,
        };
        CustomizeHost.Children.Add(scrim);
    }

    private Border BuildCustomizeCard(ModifierDef ing, bool lastRow)
    {
        var selected = _modifiers.ContainsKey(ing.Id);
        var fg = new SolidColorBrush(selected ? Color.FromArgb(255, 30, 30, 30) : Colors.White);
        var fgDim = new SolidColorBrush(selected ? Color.FromArgb(150, 30, 30, 30) : Color.FromArgb(170, 255, 255, 255));

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
        if (ing.Icon is not null)
        {
            panel.Children.Add(new Border
            {
                Width = 48, Height = 48, CornerRadius = new CornerRadius(12), HorizontalAlignment = HorizontalAlignment.Center,
                Child = new Image { Source = Ui.Asset(ing.Icon), Stretch = Stretch.UniformToFill },
            });
        }
        else
        {
            panel.Children.Add(new TextBlock { Text = "+", FontSize = 24, TextAlignment = TextAlignment.Center, Foreground = fg });
        }
        panel.Children.Add(new TextBlock
        {
            Text = ing.Name, FontSize = 14, TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap, Foreground = fg, Margin = new Thickness(0, 4, 0, 0),
        });
        if (ing.Price > 0)
        {
            panel.Children.Add(new TextBlock { Text = $"+{ing.Price:0.0#}", FontSize = 11.5, TextAlignment = TextAlignment.Center, Foreground = fgDim });
        }

        if (selected)
        {
            var stepper = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
            var minus = MakeStepButton("−");
            minus.Tapped += (_, e) => { e.Handled = true; StepModifier(ing.Id, -1); };
            var plus = MakeStepButton("+");
            plus.Tapped += (_, e) => { e.Handled = true; StepModifier(ing.Id, +1); };
            stepper.Children.Add(minus);
            stepper.Children.Add(new TextBlock { Text = _modifiers[ing.Id].ToString(), FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Foreground = fg });
            stepper.Children.Add(plus);
            panel.Children.Add(stepper);
        }
        else if (!lastRow)
        {
            panel.Children.Add(new TextBlock { Text = "+", FontSize = 17, TextAlignment = TextAlignment.Center, Foreground = fgDim, Margin = new Thickness(0, 10, 0, 0) });
        }

        var card = new Border
        {
            Height = lastRow ? 122 : 168, CornerRadius = new CornerRadius(20),
            Background = selected ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Color.FromArgb(66, 255, 255, 255)),
            Child = panel,
        };
        card.Tapped += (_, _) => ToggleModifier(ing.Id);
        return card;
    }

    private static Border MakeStepButton(string glyph) => new()
    {
        Width = 36, Height = 36, CornerRadius = new CornerRadius(18),
        Background = new SolidColorBrush(Color.FromArgb(18, 0, 0, 0)),
        Child = new TextBlock { Text = glyph, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
    };

    private void ToggleModifier(string id)
    {
        if (!_modifiers.Remove(id)) _modifiers[id] = 1;
        Flow.Log(nameof(DrinkitProductPage), $"customize:{id}", "toggle",
            $"selected={_modifiers.ContainsKey(id)} price={RunningTotal:0.0#}");
        BuildCustomizeGrid();
        RefreshPrice();
    }

    private void StepModifier(string id, int delta)
    {
        var q = _modifiers.GetValueOrDefault(id) + delta;
        if (q <= 0) _modifiers.Remove(id);
        else _modifiers[id] = q;
        Flow.Log(nameof(DrinkitProductPage), $"customize-stepper:{id}", delta > 0 ? "increment" : "decrement",
            $"qty={q} price={RunningTotal:0.0#}");
        BuildCustomizeGrid();
        RefreshPrice();
    }
}
