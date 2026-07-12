using DrinkItClone.Services;
using Microsoft.UI.Xaml.Input;

namespace DrinkItClone.Presentation;

public sealed partial class ReferPage : Page
{
    public ReferPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            Ui.AnimateEntrance((FrameworkElement)Content);
            Flow.Log(nameof(ReferPage), "page", "loaded");
        };
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(ReferPage), "page", "shown");
    }

    private void OnBackTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "back", "-");

    private void OnInviteTapped(object sender, TappedRoutedEventArgs e)
    {
        InviteText.Text = "Link copied ✓";
        Flow.Log(nameof(ReferPage), "invite-button", "invite", "link copied");
    }
}
