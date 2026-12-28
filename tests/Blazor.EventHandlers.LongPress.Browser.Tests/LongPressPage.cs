using System.Diagnostics;
using Microsoft.Playwright;

namespace Blazor.EventHandlers.LongPress.Browser.Tests;

/// <summary>
/// A page with a button, text fields and other inputs, which counts the longpress events and the button's clicks.
/// It starts the shipping JS initializer the way Blazor does, and that loads the shipping long-press-event.min.js.
/// </summary>
internal sealed class LongPressPage : IAsyncDisposable
{
    private const string Origin = "http://longpress.test";
    private const string ScriptFileName = "long-press-event.min.js";
    private const string InitializerFileName = "Kebechet.Blazor.EventHandlers.LongPress.lib.module.js";

    public const string ButtonSelector = "#target";
    public const string InputSelector = "#input";
    public const string TextAreaSelector = "#textarea";
    public const string EditableContentSelector = "#editable";
    public const string ShadowRootInputSelector = "#shadow-input";
    public const string CheckboxSelector = "#checkbox";
    public const string DateInputSelector = "#date";

    private readonly IBrowserContext _browserContext;
    private readonly IPage _page;
    private readonly Stopwatch _pressStopwatch = new();

    private LongPressPage(IBrowserContext browserContext, IPage page)
    {
        _browserContext = browserContext;
        _page = page;
    }

    /// <param name="shouldPreventDefault">
    /// Whether the longpress listener calls preventDefault, which tells the script to swallow the click that follows.
    /// </param>
    /// <param name="hasTouch">Whether the page runs on a touch device, where the script prevents contextmenu.</param>
    /// <param name="shouldPreventContextMenu">
    /// Whether the page prevents contextmenu itself, where Blazor's @oncontextmenu:preventDefault does it: on the document,
    /// in the bubble phase.
    /// </param>
    public static async Task<LongPressPage> Open(
        IBrowser browser,
        bool shouldPreventDefault = false,
        bool hasTouch = false,
        bool shouldPreventContextMenu = false)
    {
        var pageHtml = $$"""
            <!doctype html>
            <html>
            <head><meta charset="utf-8"></head>
            <body style="margin:0">
            <button id="target" style="position:absolute;left:100px;top:100px;width:200px;height:100px">Hold me</button>
            <input id="input" style="position:absolute;left:100px;top:250px;width:200px;height:40px">
            <textarea id="textarea" style="position:absolute;left:100px;top:300px;width:200px;height:40px"></textarea>
            <div id="editable" contenteditable="true" style="position:absolute;left:100px;top:350px;width:200px;height:40px"></div>
            <div id="shadow-host" style="position:absolute;left:100px;top:400px"></div>
            <input id="checkbox" type="checkbox" style="position:absolute;left:100px;top:450px;width:40px;height:40px">
            <input id="date" type="date" style="position:absolute;left:100px;top:500px;width:200px;height:40px">
            <script>
                window.longPressCount = 0;
                window.clickCount = 0;
                window.isContextMenuPrevented = null;
                const target = document.getElementById('target');
                document.addEventListener('longpress', e => {
                    window.longPressCount++;
                    if ({{(shouldPreventDefault ? "true" : "false")}}) {
                        e.preventDefault();
                    }
                });
                target.addEventListener('click', () => window.clickCount++);
                document.getElementById('shadow-host').attachShadow({ mode: 'open' }).innerHTML =
                    '<input id="shadow-input" style="width:200px;height:40px">';
                if ({{(shouldPreventContextMenu ? "true" : "false")}}) {
                    document.addEventListener('contextmenu', e => e.preventDefault());
                }
                // Read in a later task, once every listener has had the event
                window.addEventListener('contextmenu', e => setTimeout(() => window.isContextMenuPrevented = e.defaultPrevented), true);
            </script>
            <script type="module">
                import { beforeStart } from '/{{InitializerFileName}}';
                beforeStart();
                document.querySelector('script[src$="{{ScriptFileName}}"]').addEventListener('load', () => window.isScriptLoaded = true);
            </script>
            </body>
            </html>
            """;

        var browserContext = await browser.NewContextAsync(new BrowserNewContextOptions { HasTouch = hasTouch });
        var page = await browserContext.NewPageAsync();
        await page.RouteAsync($"{Origin}/**", async route =>
        {
            var requestedFileName = Path.GetFileName(new Uri(route.Request.Url).AbsolutePath);
            var isScriptRequest = requestedFileName is ScriptFileName or InitializerFileName;
            await route.FulfillAsync(new RouteFulfillOptions
            {
                ContentType = isScriptRequest
                    ? "text/javascript"
                    : "text/html",
                Body = isScriptRequest
                    ? await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "BrowserAssets", requestedFileName))
                    : pageHtml,
            });
        });
        await page.GotoAsync($"{Origin}/");
        await page.WaitForFunctionAsync("() => window.isScriptLoaded === true");

        return new LongPressPage(browserContext, page);
    }

    public async Task<int> GetLongPressCount()
    {
        return await _page.EvaluateAsync<int>("() => window.longPressCount");
    }

    public async Task<int> GetClickCount()
    {
        return await _page.EvaluateAsync<int>("() => window.clickCount");
    }

    /// <summary>
    /// Raises a real contextmenu event on the element with a right click, and returns whether the page prevented it. That
    /// is the event Android raises for a long press, and it shows the native menu only when nothing prevented it.
    /// </summary>
    public async Task<bool> IsContextMenuPrevented(string selector)
    {
        await _page.Locator(selector).ClickAsync(new LocatorClickOptions { Button = MouseButton.Right });
        await _page.WaitForFunctionAsync("() => window.isContextMenuPrevented !== null");

        return await _page.EvaluateAsync<bool>("() => window.isContextMenuPrevented");
    }

    /// <summary>
    /// Raises a contextmenu event on the element from a script, so that it arrives during a press on every operating
    /// system: a right click raises it on press on Linux and macOS, and on release on Windows.
    /// </summary>
    public async Task DispatchContextMenu(string selector)
    {
        await _page.Locator(selector).DispatchEventAsync("contextmenu");
    }

    public async Task MoveTo(string selector)
    {
        await _page.Locator(selector).HoverAsync();
    }

    /// <summary>The button's centre in CSS pixels.</summary>
    private async Task<(float X, float Y)> GetButtonCentre()
    {
        var box = await _page.Locator(ButtonSelector).BoundingBoxAsync();
        box.ShouldNotBeNull();

        return (box.X + (box.Width / 2), box.Y + (box.Height / 2));
    }

    public async Task MoveToButton()
    {
        var (x, y) = await GetButtonCentre();
        await _page.Mouse.MoveAsync(x, y);
    }

    /// <summary>Presses the mouse where it is, through the browser's real input pipeline, and starts timing the press.</summary>
    public async Task Press()
    {
        _pressStopwatch.Restart();
        await _page.Mouse.DownAsync();
    }

    public async Task MoveBy(int distancePixels)
    {
        var (x, y) = await GetButtonCentre();
        await _page.Mouse.MoveAsync(x + distancePixels, y);
    }

    /// <summary>Returns once the mouse has been held for <paramref name="holdDuration"/> since <see cref="Press"/>.</summary>
    public async Task WaitUntilHeldFor(TimeSpan holdDuration)
    {
        var remainingDuration = holdDuration - _pressStopwatch.Elapsed;
        if (remainingDuration > TimeSpan.Zero)
        {
            await Task.Delay(remainingDuration);
        }
    }

    public async Task Release()
    {
        await _page.Mouse.UpAsync();
    }

    /// <summary>Releases the mouse once it has been held for <paramref name="holdDuration"/> since <see cref="Press"/>.</summary>
    public async Task ReleaseAfter(TimeSpan holdDuration)
    {
        await WaitUntilHeldFor(holdDuration);
        await Release();
    }

    /// <summary>
    /// Keeps the page's main thread busy for <paramref name="duration"/>, starting right after this returns, the way a
    /// render or a garbage collection in a WebAssembly app does. Input that arrives meanwhile waits in the queue.
    /// </summary>
    public async Task BlockMainThread(TimeSpan duration)
    {
        await _page.EvaluateAsync(
            "durationMilliseconds => setTimeout(() => { const end = performance.now() + durationMilliseconds; while (performance.now() < end) { } }, 0)",
            duration.TotalMilliseconds);
    }

    public async ValueTask DisposeAsync()
    {
        await _browserContext.CloseAsync();
    }
}
