namespace Helper;

static class Capture
{
    public static async Task Run(Dota dota, Session session, CancellationToken stop)
    {
        GameWindow? window = null;
        nint current = 0;
        try
        {
            var layout = Layout.Load(Path.Combine(AppContext.BaseDirectory, "layout.json"));
            using var references = new References(dota.Archive);
            while (!stop.IsCancellationRequested)
            {
                await Task.Delay(400, stop);
                try
                {
                    var target = session.ForCapture(Environment.TickCount64);
                    var hwnd = target == null ? 0 : GameWindow.Find(dota.Exe);
                    if (hwnd != current || window?.Active == false)
                    {
                        window?.Dispose();
                        window = null;
                        current = hwnd;
                        session.Unavailable("acquiring");
                    }
                    if (hwnd == 0 || target == null)
                    {
                        session.Unavailable(target == null ? "waiting for enabled phase and player GSI" : "Dota not in focus");
                        continue;
                    }
                    if (window == null) { window = new GameWindow(hwnd); continue; }
                    var pixels = await window.Read();
                    if (pixels == null) continue;
                    try
                    {
                        if (!Vision.Supported(pixels.Width, pixels.Height))
                        {
                            session.Unavailable("unsupported layout");
                            continue;
                        }
                        var icons = target.Draft ? references.Heroes : references.Abilities(target.Skills);
                        var result = Vision.Analyze(pixels, layout, target.Draft, icons);
                        if (window.Active) session.Observe(target, result, Environment.TickCount64);
                    }
                    finally { Array.Clear(pixels.Data); }
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    window?.Dispose();
                    window = null;
                    session.Unavailable($"capture unavailable ({e.GetType().Name}, {e.HResult:X8})");
                    await Task.Delay(3000, stop);
                }
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (Exception e) { session.Unavailable($"recognition disabled ({e.GetType().Name})"); }
        finally { window?.Dispose(); }
    }
}
