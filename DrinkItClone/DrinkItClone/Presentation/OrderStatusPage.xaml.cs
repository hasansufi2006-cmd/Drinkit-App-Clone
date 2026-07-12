using DrinkItClone.Services;
using Microsoft.UI.Xaml.Input;

namespace DrinkItClone.Presentation;

public sealed partial class OrderStatusPage : Page
{
    public OrderStatusPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            StatusStoreText.Text = $"🐋 {Catalog.Data.Store.Name}";
            PointsText.Text = Catalog.Data.OrderStatus.Points.ToString();
            BaristaText.Text = Catalog.Data.OrderStatus.Barista;
            Ui.AnimateEntrance((FrameworkElement)Content);
            Flow.Log(nameof(OrderStatusPage), "page", "loaded");
        };
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(OrderStatusPage), "page", "shown");
    }

    private void OnDoneTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "done-card", "/Menu");
}
