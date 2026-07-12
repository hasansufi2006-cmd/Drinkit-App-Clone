using System.Diagnostics.CodeAnalysis;
using Uno.Resizetizer;

namespace DrinkItClone;

public partial class App : Application
{
    /// <summary>
    /// Initializes the singleton application object. This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        this.InitializeComponent();
    }

    protected Window? MainWindow { get; private set; }
    protected IHost? Host { get; private set; }

    [SuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "Uno.Extensions APIs are used in a way that is safe for trimming in this template context.")]
    protected async override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var builder = this.CreateBuilder(args)
            // Add navigation support for toolkit controls such as TabBar and NavigationView
            .UseToolkitNavigation()
            .Configure(host => host
#if DEBUG
                // Switch to Development environment when running in DEBUG
                .UseEnvironment(Environments.Development)
#endif
                .UseLogging(configure: (context, logBuilder) =>
                {
                    // Configure log levels for different categories of logging
                    logBuilder
                        .SetMinimumLevel(
                            context.HostingEnvironment.IsDevelopment() ?
                                LogLevel.Information :
                                LogLevel.Warning)

                        // Default filters for core Uno Platform namespaces
                        .CoreLogLevel(LogLevel.Warning);

                    // Uno Platform namespace filter groups
                    // Uncomment individual methods to see more detailed logging
                    //// Generic Xaml events
                    //logBuilder.XamlLogLevel(LogLevel.Debug);
                    //// Layout specific messages
                    //logBuilder.XamlLayoutLogLevel(LogLevel.Debug);
                    //// Storage messages
                    //logBuilder.StorageLogLevel(LogLevel.Debug);
                    //// Binding related messages
                    //logBuilder.XamlBindingLogLevel(LogLevel.Debug);
                    //// Binder memory references tracking
                    //logBuilder.BinderMemoryReferenceLogLevel(LogLevel.Debug);
                    //// DevServer and HotReload related
                    //logBuilder.HotReloadCoreLogLevel(LogLevel.Information);
                    //// Debug JS interop
                    //logBuilder.WebAssemblyLogLevel(LogLevel.Debug);

                }, enableUnoLogging: true)
                .UseConfiguration(configure: configBuilder =>
                    configBuilder
                        .EmbeddedSource<App>()
                        .Section<AppConfig>()
                )
                // Enable localization (see appsettings.json for supported languages)
                .UseLocalization()
                .UseHttp((context, services) => {
#if DEBUG
                // DelegatingHandler will be automatically injected
                services.AddTransient<DelegatingHandler, DebugHttpHandler>();
#endif

})
                .ConfigureServices((context, services) =>
                {
                    // TODO: Register your services
                    //services.AddSingleton<IMyService, MyService>();
                })
                .UseNavigation(ReactiveViewModelMappings.ViewModelMappings, RegisterRoutes)
            );
        MainWindow = builder.Window;
        MainWindow.SetWindowIcon();

        // Borderless phone-portrait window for design-fidelity capture (768x1680 reference at 0.5x)
        MainWindow.ExtendsContentIntoTitleBar = true;
        if (MainWindow.AppWindow?.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
        }
        MainWindow.AppWindow?.Resize(new Windows.Graphics.SizeInt32 { Width = 384, Height = 840 });

        // Deterministic launch route for automated screen capture:
        //   DRINKIT_ROUTE=CartPage DRINKIT_SEED=1 ...
        var startRoute = Environment.GetEnvironmentVariable("DRINKIT_ROUTE");
        var startProduct = Environment.GetEnvironmentVariable("DRINKIT_PRODUCT");
        if (!string.IsNullOrEmpty(startProduct))
        {
            Services.Catalog.Selected = Services.Catalog.Products
                .FirstOrDefault(p => p.Name.Contains(startProduct, StringComparison.OrdinalIgnoreCase))
                ?? Services.Catalog.Selected;
        }
        if (Environment.GetEnvironmentVariable("DRINKIT_SEED") == "1")
        {
            var rasp = Services.Catalog.Products.First(p => p.Id == "raspberry-latte");
            var syrniki = Services.Catalog.Products.First(p => p.Id == "syrniki-jam");
            DrinkItClone.Core.Cart.Add(rasp.Name, "M", Services.Catalog.PriceOf(rasp, "M"), Services.Catalog.DisplayImage(rasp) ?? "");
            DrinkItClone.Core.Cart.Add(syrniki.Name, "—", Services.Catalog.PriceOf(syrniki, "M"), Services.Catalog.DisplayImage(syrniki) ?? "");
            if (Environment.GetEnvironmentVariable("DRINKIT_SEED_MODS") == "1")
            {
                var mod = Services.Catalog.Modifier("vanilla");
                DrinkItClone.Core.Cart.Add($"{rasp.Name} (custom)", "M",
                    Services.Catalog.PriceOf(rasp, "M") + mod.Price,
                    Services.Catalog.DisplayImage(rasp) ?? "", [mod.Name]);
            }
        }

        Host = string.IsNullOrEmpty(startRoute)
            ? await builder.NavigateAsync<Shell>()
            : await builder.NavigateAsync<Shell>(initialNavigate: (services, navigator) =>
                navigator.NavigateRouteAsync(this, startRoute));

        // AppWindow.Resize takes physical pixels; scale so the logical viewport is always 384x840.
        // RasterizationScale is only reliable once the window is up, so re-apply on activation.
        void ApplyPhoneWindowSize()
        {
            var displayScale = MainWindow.Content?.XamlRoot?.RasterizationScale ?? 1.0;
            var w = (int)(384 * displayScale);
            var h = (int)(840 * displayScale);
            var current = MainWindow.AppWindow?.Size;
            Services.Flow.Log("App", "WindowSize", "probe",
                $"scale={displayScale} appWindow={current?.Width}x{current?.Height} contentW={(MainWindow.Content as FrameworkElement)?.ActualWidth}");
            if (current?.Width != w || current?.Height != h)
            {
                MainWindow.AppWindow?.Resize(new Windows.Graphics.SizeInt32 { Width = w, Height = h });
                Services.Flow.Log("App", "WindowSize", "resized",
                    $"requested={w}x{h} appWindow={MainWindow.AppWindow?.Size.Width}x{MainWindow.AppWindow?.Size.Height}");
                // static pages don't repaint the newly exposed region on their own — force a relayout
                if (MainWindow.Content is FrameworkElement root)
                {
                    root.InvalidateMeasure();
                    root.UpdateLayout();
                }
            }
        }
        ApplyPhoneWindowSize();
        _ = MainWindow.DispatcherQueue.TryEnqueue(async () =>
        {
            await Task.Delay(600);
            ApplyPhoneWindowSize();
        });

        HookGlobalClickLogger();

        if (Environment.GetEnvironmentVariable("DRINKIT_AUTOWALK") == "1")
        {
            _ = RunAutoWalkAsync();
        }
    }

    /// <summary>Logs every real pointer-down: position + element hit → flow log (click→decision mapping).</summary>
    private void HookGlobalClickLogger()
    {
        if (MainWindow?.Content is not FrameworkElement root) return;
        root.AddHandler(UIElement.PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, e) =>
        {
            try
            {
                var pt = e.GetCurrentPoint(root).Position;
                var hit = Microsoft.UI.Xaml.Media.VisualTreeHelper
                    .FindElementsInHostCoordinates(pt, root)
                    .OfType<FrameworkElement>()
                    .FirstOrDefault(el => !string.IsNullOrEmpty(el.Name) || el is Border or Button or Image);
                Services.Flow.Log("input", $"({pt.X:0},{pt.Y:0})", "pointer-down",
                    hit is null ? "hit=none" : $"hit={hit.GetType().Name}:{hit.Name}");
            }
            catch
            {
                // never break input
            }
        }), handledEventsToo: true);
    }

    /// <summary>Programmatic end-to-end flow test: walks every route + cart ops, logging outcomes. No input injection.</summary>
    private async Task RunAutoWalkAsync()
    {
        await Task.Delay(4000);
        var nav = Services.Flow.RootNavigator;
        if (nav is null)
        {
            Services.Flow.Log("autowalk", "init", "abort", "NO-NAVIGATOR");
            return;
        }

        async Task Go(string route, string detail = "")
        {
            var tcs = new TaskCompletionSource();
            MainWindow.DispatcherQueue.TryEnqueue(async () =>
            {
                try
                {
                    var resp = await nav.NavigateRouteAsync(this, route);
                    Services.Flow.Log("autowalk", route, "nav", (resp?.Success == true ? "OK" : "FAILED") + $" {detail}".TrimEnd());
                }
                catch (Exception ex)
                {
                    Services.Flow.Log("autowalk", route, "nav", $"EXCEPTION {ex.Message}");
                }
                tcs.TrySetResult();
            });
            await tcs.Task;
            await Task.Delay(1600);
        }

        Services.Flow.Log("autowalk", "run", "start");
        await Go("Menu");
        await Go("DrinkitProduct");
        var walkProduct = Services.Catalog.Products.First(p => p.Id == "raspberry-latte");
        var walkPrice = Services.Catalog.PriceOf(walkProduct, "M") + Services.Catalog.Modifier("vanilla").Price;
        DrinkItClone.Core.Cart.Add($"{walkProduct.Name} (custom)", "M", walkPrice,
            Services.Catalog.DisplayImage(walkProduct) ?? "", [Services.Catalog.Modifier("vanilla").Name]);
        Services.Flow.Log("autowalk", "cart", "add", $"total={DrinkItClone.Core.Cart.Total:0.0#}");
        await Go("CartPage", $"items={DrinkItClone.Core.Cart.Count}");
        DrinkItClone.Core.Cart.Clear();
        Services.Flow.Log("autowalk", "cart", "pay+clear");
        await Go("OrderStatus");
        await Go("Stores");
        await Go("Refer");
        await Go("Menu");
        Services.Flow.Log("autowalk", "run", "complete");
    }

    private static void RegisterRoutes(IViewRegistry views, IRouteRegistry routes)
    {
        views.Register(
            new ViewMap(ViewModel: typeof(ShellModel)),
            new ViewMap<MainPage, MainModel>(),
            new DataViewMap<SecondPage, SecondModel, Entity>(),
            new ViewMap<DrinkitProductPage>(),
            new ViewMap<MenuPage>(),
            new ViewMap<CartPage>(),
            new ViewMap<OrderStatusPage>(),
            new ViewMap<StoresPage>(),
            new ViewMap<ReferPage>()
        );

        routes.Register(
            new RouteMap("", View: views.FindByViewModel<ShellModel>(),
                Nested:
                [
                    new ("Main", View: views.FindByViewModel<MainModel>()),
                    new ("Second", View: views.FindByViewModel<SecondModel>()),
                    new ("Menu", View: views.FindByView<MenuPage>(), IsDefault:true),
                    new ("DrinkitProduct", View: views.FindByView<DrinkitProductPage>()),
                    new ("CartPage", View: views.FindByView<CartPage>()),
                    new ("OrderStatus", View: views.FindByView<OrderStatusPage>()),
                    new ("Stores", View: views.FindByView<StoresPage>()),
                    new ("Refer", View: views.FindByView<ReferPage>()),
                ]
            )
        );
    }
}
