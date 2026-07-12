using DrinkItClone.Services;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

public sealed partial class DrinkitProductPage : Page
{
    private bool _isFavorite;
    private string _size = "M";

    private Product Current => Catalog.Selected;

    private decimal Price => _size == "M" ? Current.Price : Math.Round(Current.Price * 1.2m, 1);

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
    }

    private void ApplyProduct()
    {
        // Raspberry Latte keeps its full styled title + photo scene; others show catalog name/image
        TitleText.Text = Current.HasHeroScene ? "Raspberry Latte\nwith Cheese Foam" : Current.Name;
        HeroImage.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(
            new Uri($"ms-appx:///Assets/{Current.Image}"));
        HeroImage.Stretch = Current.HasHeroScene ? Stretch.UniformToFill : Stretch.Uniform;
        HeroImage.MaxHeight = Current.HasHeroScene ? double.PositiveInfinity : 260;
        HeroImage.Margin = Current.HasHeroScene ? new Thickness(0) : new Thickness(48, 24, 48, 24);
        HeroImage.VerticalAlignment = Current.HasHeroScene ? VerticalAlignment.Stretch : VerticalAlignment.Center;
        _size = "M";
        SizeMLabel.Text = "M";
        SizeMSub.Text = "350 ml";
        SizeLLabel.Text = "L";
        AddPriceText.Text = $"+  {Price:0.0}";
    }

    private void OnCloseTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "close-x", "-");

    private void OnIngredientsTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "ingredients-chip", "Customize");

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
        SizeMSub.Text = size == "M" ? "350 ml" : "450 ml";
        SizeLLabel.Text = size == "M" ? "L" : "M";
        AddPriceText.Text = $"+  {Price:0.0}";
        Flow.Log(nameof(DrinkitProductPage), "size-selector", "select", $"size={size} price={Price:0.0}");
    }

    private void OnAddTapped(object sender, TappedRoutedEventArgs e)
    {
        Cart.Add(Current.Name, _size, Price, Current.Image);
        Flow.Log(nameof(DrinkitProductPage), "add-pill", "add-to-cart",
            $"product={Current.Name} size={_size} price={Price:0.0} cartTotal={Cart.Total:0.0#}");
        Flow.Navigate(this, "add-pill", "CartPage");
    }
}
