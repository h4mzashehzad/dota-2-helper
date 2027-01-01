using Helper;
using System.Text.Json;

try
{
    if (args is ["self-test"]) { await Checks.Run(); return 0; }
    if (args is not (["install"] or ["remove"] or ["listen"] or ["listen", "--screen" or "--draft" or "--abilities"] or ["matrix"] or ["catalog"] or ["check-window"]))
    {
        Console.WriteLine("""
            Dota 2 Helper    Windows capture lab
            install           Create the helper's loopback GSI config, then restart Dota with -gamestateintegration.
            listen            Read local GSI only. Press Ctrl+C to stop.
            listen --screen   Also recognize draft portraits and your ability bar in the foreground Dota window.
                              No screen images are stored or sent. Windows may show a capture border.
            listen --draft    Enable portrait recognition only, alongside GSI.
            listen --abilities Enable ability recognition only, alongside GSI.
            catalog           Verify the local reference icons.
            matrix            Test all installed heroes across screen sizes and HUD profiles.
            check-window      Check capture on the foreground Dota window. Report dimensions only.
            self-test         Run offline checks with synthetic inputs.
            remove            Remove only the helper's unchanged config.
            """);
        return args.Length == 0 ? 0 : 2;
    }
    var dota = Dota.Locate();
    if (args is ["check-window"])
    {
        for (int i = 0; i < 30; i++)
        {
            var hwnd = GameWindow.Find(dota.Exe);
            if (hwnd == 0) { await Task.Delay(500); continue; }
            using var window = new GameWindow(hwnd);
            for (int j = 0; j < 15 && window.Active; j++)
            {
                await Task.Delay(200);
                if (await window.Read() is not Pixels frame) continue;
                Array.Clear(frame.Data);
                Console.WriteLine($"Dota capture OK: {frame.Width}x{frame.Height}");
                return 0;
            }
        }
        throw new IOException("No frame. Keep Dota in the foreground and try borderless window mode.");
    }
    if (args is ["install"]) { dota.Install(); Console.WriteLine("Ready: " + dota.Config); return 0; }
    if (args is ["remove"]) { dota.Remove(); Console.WriteLine("Removed helper config."); return 0; }
    if (args is ["matrix"]) { Checks.Matrix(dota); return 0; }
    if (args is ["catalog"]) { Checks.Catalog(dota); return 0; }

    string? mode = args.ElementAtOrDefault(1);
    var session = new Session(portraits: mode is "--screen" or "--draft", abilities: mode is "--screen" or "--abilities");
    await using var app = Gsi.Server(Dota.Port, dota.ReadToken(), session);
    await app.StartAsync();
    var stop = app.Lifetime.ApplicationStopping;
    Console.Error.WriteLine($"GSI on 127.0.0.1:{Dota.Port}    Recognition {mode ?? "off"}    Ctrl+C to stop");
    using var cancel = stop.Register(() => Console.Error.WriteLine("Stopping capture."));
    var capture = args.Length == 2 ? Task.Run(() => Capture.Run(dota, session, stop)) : Task.CompletedTask;
    while (!stop.IsCancellationRequested)
    {
        Console.WriteLine(JsonSerializer.Serialize(session.View(Environment.TickCount64), JsonSerializerOptions.Web));
        await Task.Delay(1000, stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
    await capture;
    await app.StopAsync();
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine($"{e.GetType().Name}: {e.Message}");
    return 1;
}
