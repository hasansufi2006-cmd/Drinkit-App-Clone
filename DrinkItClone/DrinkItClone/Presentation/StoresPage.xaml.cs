using DrinkItClone.Services;
using Microsoft.UI.Xaml.Input;

namespace DrinkItClone.Presentation;

public sealed partial class StoresPage : Page
{
    public StoresPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            Ui.AnimateEntrance((FrameworkElement)Content);
            Flow.Log(nameof(StoresPage), "page", "loaded");
        };
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(StoresPage), "page", "shown");
    }

    private void OnCloseTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "close-x", "-");

    private void OnOrderHereTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "order-here", "/Menu", "store=West Hollywood");
}
