using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace DrinkItClone.Services;

/// <summary>Shared interaction polish: page entrance animation and pressed-state feedback.</summary>
public static class Ui
{
    /// <summary>Fade + slide-up the page content on load.</summary>
    public static void AnimateEntrance(FrameworkElement root)
    {
        root.Opacity = 0;
        var translate = new TranslateTransform { Y = 16 };
        root.RenderTransform = translate;

        var duration = new Duration(TimeSpan.FromMilliseconds(260));
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        var fade = new DoubleAnimation { To = 1, Duration = duration, EasingFunction = ease, EnableDependentAnimation = true };
        Storyboard.SetTarget(fade, root);
        Storyboard.SetTargetProperty(fade, "Opacity");

        var slide = new DoubleAnimation { To = 0, Duration = duration, EasingFunction = ease, EnableDependentAnimation = true };
        Storyboard.SetTarget(slide, translate);
        Storyboard.SetTargetProperty(slide, "Y");

        var sb = new Storyboard();
        sb.Children.Add(fade);
        sb.Children.Add(slide);
        sb.Completed += (_, _) => { root.Opacity = 1; translate.Y = 0; };
        sb.Begin();

        // safety net: dependent animations can stall on unfocused windows — force final state
        _ = root.DispatcherQueue.TryEnqueue(async () =>
        {
            await Task.Delay(700);
            root.Opacity = 1;
            translate.Y = 0;
        });
    }

    /// <summary>
    /// Resolves a catalog image name to an ImageSource. Single seam for the planned
    /// swap from bundled assets to API-served images (keep all catalog lookups going through here).
    /// </summary>
    public static Microsoft.UI.Xaml.Media.Imaging.BitmapImage? Asset(string? file)
        => file is null ? null : new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri($"ms-appx:///Assets/{file}"));

    /// <summary>Dim elements while the pointer is down so taps feel responsive.</summary>
    public static void PressFeedback(params UIElement[] elements)
    {
        foreach (var el in elements)
        {
            el.PointerPressed += (s, _) => ((UIElement)s).Opacity = 0.55;
            el.PointerReleased += (s, _) => ((UIElement)s).Opacity = 1;
            el.PointerExited += (s, _) => ((UIElement)s).Opacity = 1;
            el.PointerCaptureLost += (s, _) => ((UIElement)s).Opacity = 1;
        }
    }
}
