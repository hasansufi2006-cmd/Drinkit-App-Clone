namespace DrinkItClone.Services;

/// <summary>
/// Interaction flow log: maps every tap → decision → navigation outcome.
/// Written to %TEMP%\drinkit-flow.log as tab-separated lines:
///   time  page  element  action  detail
/// </summary>
public static class Flow
{
    private static readonly string LogPath =
        Path.Combine(Path.GetTempPath(), "drinkit-flow.log");

    private static readonly object Gate = new();

    /// <summary>Navigator captured from the first loaded page — used by app-level automation (autowalk).</summary>
    public static INavigator? RootNavigator { get; set; }

    public static void Log(string page, string element, string action, string detail = "")
    {
        try
        {
            lock (Gate)
            {
                File.AppendAllText(LogPath,
                    $"{DateTime.Now:HH:mm:ss.fff}\t{page}\t{element}\t{action}\t{detail}\n");
            }
        }
        catch
        {
            // logging must never break the app
        }
    }

    /// <summary>
    /// Log the tap, navigate, then log the outcome (OK / FAILED / NO-NAVIGATOR).
    /// Route "-" performs a true back-navigation; a "/" prefix navigates from the root (clears the stack).
    /// </summary>
    public static async void Navigate(Page from, string element, string route, string detail = "")
    {
        var page = from.GetType().Name;
        Log(page, element, "tap", $"→ {route} {detail}".TrimEnd());
        try
        {
            var nav = from.Navigator();
            if (nav is null)
            {
                Log(page, element, "nav", "NO-NAVIGATOR");
                return;
            }
            RootNavigator = nav;
            var resp = route == "-"
                ? await nav.NavigateBackAsync(from)
                : await nav.NavigateRouteAsync(from, route);
            Log(page, element, "nav", resp?.Success == true ? $"OK → {route}" : $"FAILED → {route}");
        }
        catch (Exception ex)
        {
            Log(page, element, "nav", $"EXCEPTION {ex.GetType().Name}: {ex.Message}");
        }
    }
}
