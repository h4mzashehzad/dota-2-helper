using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Helper;

static partial class Checks
{
    static void Expect(bool success, string test)
    {
        if (!success) throw new InvalidOperationException("Failed: " + test);
        Console.WriteLine("PASS   " + test);
    }

    public static async Task Run()
    {
        var testRoot = Directory.CreateTempSubdirectory("dota-helper-check-");
        try
        {
            var fake = new Dota(testRoot.FullName);
            fake.Install();
            var key = fake.ReadToken();
            fake.Install();
            Expect(key.Length == 64 && fake.ReadToken() == key, "idempotent test installation");
            fake.Remove();
            File.WriteAllText(fake.Config, "unrelated");
            try { fake.Install(); } catch (IOException) { }
            try { fake.Remove(); } catch (IOException) { }
            Expect(File.ReadAllText(fake.Config) == "unrelated", "preserve foreign config");
        }
        finally { testRoot.Delete(true); }

        var session = new Session();
        await using var app = Gsi.Server(0, "test-secret", session);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        async Task Send(string phase, string match = "123", string team = "radiant", string auth = "test-secret",
            HttpStatusCode expected = HttpStatusCode.OK)
        {
            var data = new
            {
                auth = new { token = auth },
                provider = new { appid = 570 },
                map = new { matchid = match, game_state = "DOTA_GAMERULES_STATE_" + phase, clock_time = -10, paused = true },
                player = new { activity = "playing", team_name = team, gold = 0, name = "do-not-forward", steamid = "private-account" },
                hero = new { id = 1, level = 0 },
                items = new { slot0 = new { name = "item_blink" }, slot1 = new { name = "empty" } },
                abilities = new { ability0 = new { name = "antimage_mana_break", level = 0 } }
            };
            using var response = await client.PostAsJsonAsync("/gsi", data);
            if (response.StatusCode != expected) throw new InvalidOperationException("GSI HTTP " + response.StatusCode);
        }
        using var invalid = await client.PostAsync("/gsi", new StringContent("{", Encoding.UTF8, "application/json"));
        Expect(invalid.StatusCode == HttpStatusCode.BadRequest, "reject malformed JSON");
        await Send("HERO_SELECTION", auth: "wrong", expected: HttpStatusCode.Unauthorized);
        Expect(session.View(Environment.TickCount64).Packets == 0, "reject invalid token");
        using var oversized = await client.PostAsync("/gsi", new StringContent(new string(' ', 131073), Encoding.UTF8, "application/json"));
        Expect(oversized.StatusCode == HttpStatusCode.RequestEntityTooLarge, "reject oversized GSI body");
        await Send("HERO_SELECTION");
        var now = Environment.TickCount64;
        var draft = session.ForCapture(now)!;
        var view = session.View(now);
        var json = JsonSerializer.Serialize(view);
        Expect(draft.Draft && view.State is { Clock: -10, Gold: 0, Paused: true, Items.Count: 1 }
            && !json.Contains("do-not-forward") && !json.Contains("private-account") && !json.Contains("test-secret"),
            "loopback HTTP to redacted player state preserves zero values, pauses and negative time");

        var layout = Layout.Load(Path.Combine(AppContext.BaseDirectory, "layout.json"));
        var portrait = Synthetic(128, 72, 1);
        var ability = Synthetic(128, 128, 2);
        var heroes = new List<Icon> { new("1", portrait), new("2", Synthetic(128, 72, 3)) };
        var pixels = new Pixels(1920, 1080);
        Expect(Vision.Analyze(pixels, layout, true, heroes).Hits.Length == 0, "blank draft");
        Draw(pixels, layout.Portraits(1920, 1080)[0], portrait);
        var observation = Vision.Analyze(pixels, layout, true, heroes);
        Expect(observation.Hits is [{ Region: "left", Slot: 1, Icon: "1" }], "find a scaled and dimmed portrait");
        var tentative = new Pixels(1920, 1080);
        var raised = layout.Portraits(1920, 1080)[0] with { Y = 0 };
        Draw(tentative, raised, portrait);
        var transitioning = Vision.Analyze(tentative, layout, true, heroes);
        Expect(transitioning.Hits is [{ Appearance: Appearance.Unknown }], "abstain on a raised portrait even in full color");
        Tint(tentative, raised);
        var hover = Vision.Analyze(tentative, layout, true, heroes);
        Expect(hover.Hits is [{ Appearance: Appearance.Tentative }], "recognize a tinted preview without game assets");
        session.Observe(draft, hover, ++now);
        session.Observe(draft, hover, ++now);
        Expect(session.View(now) is { PortraitCandidates.Length: 1, ConfirmedPicks.Length: 0 }, "repeated previews stay outside confirmed picks");
        session.Observe(draft, observation, ++now);
        Expect(session.View(now) is { ConfirmedPicks.Length: 0, PortraitCandidates.Length: 0 }, "first lock frame cannot reuse hover evidence");
        session.Observe(draft, observation, ++now);
        Expect(session.View(now).ConfirmedPicks.Length == 1, "join repeated image evidence to GSI");
        var obscured = new Session();
        obscured.Update(view.State!, "1", now);
        var slotTarget = obscured.ForCapture(now)!;
        obscured.Observe(slotTarget, observation, now + 100);
        obscured.Observe(slotTarget, observation, now + 500);
        obscured.Observe(slotTarget, observation with { Hits = [] }, now + 900);
        Expect(obscured.View(now + 900).ConfirmedPicks.Length == 0, "an obscured slot cannot remain live");
        heroes.Add(new("3", portrait));
        Expect(Vision.Analyze(pixels, layout, true, heroes).Hits.Length == 0, "abstain on ambiguous references");
        heroes.RemoveAt(2);
        Draw(pixels, layout.Portraits(1920, 1080)[5], portrait);
        Expect(Vision.Analyze(pixels, layout, true, heroes).Hits.Length == 0, "reject duplicate slot detections");

        await Send("TEAM_SHOWCASE");
        Expect(session.ForCapture(Environment.TickCount64) == null &&
            session.View(Environment.TickCount64).ConfirmedPicks.Length == 1,
            "suspend capture during team showcase without losing the draft");
        await Send("GAME_IN_PROGRESS");
        now = Math.Max(now, Environment.TickCount64);
        var target = session.ForCapture(now)!;
        session.Observe(draft, new(1920, 1080, []), ++now);
        session.Observe(draft, new(1920, 1080, []), ++now);
        Expect(!target.Draft && session.View(now).ConfirmedPicks.Length == 1, "drop prior-phase frames");
        foreach (var retry in new[] { "123", "987" })
        {
            var bridge = new Session();
            bridge.Update(view.State!, "123", now);
            var request = bridge.ForCapture(now)!;
            bridge.Observe(request, observation, now + 100);
            bridge.Observe(request, observation, now + 500);
            bridge.Update(view.State! with { Phase = "TEAM_SHOWCASE" }, "123", now + 1000);
            bridge.Update(view.State! with { Phase = "WAITING", Team = null, HeroId = null }, "", now + 1200);
            Expect(bridge.View(now + 1200).ConfirmedPicks.Length == 0, "hide draft while player context is missing");
            bridge.Update(view.State! with { Phase = "PRE_GAME" }, retry, now + 1800);
            Expect(bridge.View(now + 1800).ConfirmedPicks.Length == (retry == "123" ? 1 : 0), "carry confirmed picks only across the same match");
        }
        Draw(pixels, Layout.Buttons(1920, 1080, layout.Bars.Single(b => b.Slots == 5), 1)[2], ability);
        var skill = Vision.Analyze(pixels, layout, false, [new(target.Skills.Single().Name, ability)]);
        session.Observe(target, skill, ++now);
        session.Observe(target, skill, ++now);
        Expect(session.View(now).AbilitySlots is [{ Slot: 3, Icon: "antimage_mana_break" }], "map GSI ability to visible slot");
        session.Unavailable("Dota not in focus");
        session.Observe(target, skill, ++now);
        session.Observe(target, skill, ++now);
        Expect(session.View(now).AbilitySlots.Length == 0, "focus loss discards in-flight frames");
        target = session.ForCapture(now)!;
        session.Observe(target, skill, ++now);
        session.Observe(target, skill with { Width = 2560, Height = 1440 }, ++now);
        Expect(session.View(now).AbilitySlots.Length == 0, "require fresh agreement after resize");
        session.Observe(target, skill, now + 5000);
        Expect(session.View(now + 5000) is { Stale: true, AbilitySlots.Length: 0 } && session.ForCapture(now + 5000) == null,
            "screen evidence cannot refresh stale GSI");
        await Send("HERO_SELECTION", "456");
        Expect(session.View(Environment.TickCount64) is { Session: 2, ConfirmedPicks.Length: 0, AbilitySlots.Length: 0 },
            "clear data between games");
        await Send("GAME_IN_PROGRESS", "456", "spectator");
        Expect(session.ForCapture(Environment.TickCount64) == null, "suspend on spectator input");
        var disabled = new Session(false, false);
        disabled.Update(view.State!, "1", now);
        Expect(disabled.View(now).Recognition == "off" && disabled.ForCapture(now) == null, "GSI-only mode stays off");
        var barsOnly = new Session(false, true);
        barsOnly.Update(view.State!, "1", now);
        Expect(barsOnly.ForCapture(now) == null, "ability-only mode skips the draft");
        Expect(!Vision.Supported(1080, 1920), "reject unsupported aspect ratios");
        var spells = new List<Icon> { new("same-art-a", ability), new("same-art-b", ability) };
        Expect(Vision.Analyze(pixels, layout, false, spells).Hits.Length == 0, "identical cast and cancel icons are ambiguous");
        foreach (var (width, height) in new[] { (1280, 720), (1600, 1200), (1920, 1080), (2560, 1440), (3440, 1440) })
        {
            var canvas = new Pixels(width, height);
            var icons = Enumerable.Range(1, 8).Select(i => Synthetic(128, 128, i)).ToArray();
            var templates = icons.Select((p, i) => new Icon($"ability{i + 1}", p)).ToList();
            foreach (var profile in layout.Bars)
            {
                foreach (var scale in new[] { .85, 1.0, 1.1 })
                {
                    var regions = Layout.Buttons(width, height, profile, scale);
                    Array.Clear(canvas.Data, width * height * 3, width * height);
                    for (int i = 0; i < regions.Length; i++) Draw(canvas, regions[i], icons[i]);
                    var row = Vision.Analyze(canvas, layout, false, templates.Take(profile.Slots).ToList());
                    if (row.Hits.Length < profile.Slots - 1 || row.Hits.Any(h => h.Icon != $"ability{h.Slot}"))
                        throw new InvalidOperationException($"Misaligned {width}x{height} {profile.Slots}@{scale}: {row.Geometry}");
                }
            }
        }
        Console.WriteLine($"PASS   {layout.Bars.Length * 15} synthetic ability layouts across the configured profiles");
        await app.StopAsync();
    }

    public static void Catalog(Dota dota)
    {
        using var refs = new References(dota.Archive);
        Console.WriteLine($"{refs.Heroes.Select(i => i.Name).Distinct().Count()} heroes, {refs.Heroes.Count} templates");
        var layout = Layout.Load(Path.Combine(AppContext.BaseDirectory, "layout.json"));
        var spell = refs.Read("spellicons/antimage_mana_break")!;
        var hero = refs.Read("heroes/npc_dota_hero_antimage")!;
        foreach (var height in new[] { 1080, 1440 })
        {
            var canvas = new Pixels(height * 16 / 9, height);
            var buttons = Layout.Buttons(canvas.Width, height, layout.Bars.Single(b => b.Slots == 5), 1);
            Draw(canvas, layout.Portraits(canvas.Width, height)[0], hero);
            Draw(canvas, buttons[0], spell);
            Expect(Vision.Analyze(canvas, layout, true, refs.Heroes).Hits is [{ Icon: "1" }], $"installed portrait in synthetic {height}p draft");
            var abilities = refs.Abilities([new("antimage_mana_break", 1), new("antimage_blink", 0)]);
            Expect(Vision.Analyze(canvas, layout, false, abilities).Hits is [{ Icon: "antimage_mana_break" }], $"installed ability in synthetic {height}p bar");
            if (buttons.Length == 5)
            {
                var names = new[] { "spectre_spectral_dagger", "spectre_shadow_step", "spectre_dispersion", "spectre_reality", "spectre_haunt" };
                var templates = refs.Abilities(names.Select(n => new Skill(n, 0)).ToArray());
                for (int i = 0; i < names.Length; i++)
                {
                    var cosmetic = refs.Read($"spellicons/spectre/spectre_arcana/{names[i]}_arcana");
                    Draw(canvas, buttons[i], cosmetic ?? refs.Read("spellicons/" + names[i])!);
                }
                var hits = Vision.Analyze(canvas, layout, false, templates).Hits;
                Expect(hits.Select(h => h.Icon).SequenceEqual(names), $"five-slot cosmetic variant regression at {height}p");
            }
        }
    }

    static Pixels Synthetic(int width, int height, int seed)
    {
        var p = new Pixels(width, height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                for (int c = 0; c < 3; c++)
                    p.Data[4 * (y * width + x) + c] = (byte)(125 + 48 * Math.Sin((x + seed * y + c * 20) * seed * .035) + 53 * Math.Cos((x * seed - y * 3 + c * 12) * .061));
        return p;
    }

    static void Draw(Pixels dst, Box box, Pixels src)
    {
        for (int y = 0; y < box.H; y++)
            for (int x = 0; x < box.W; x++)
            {
                int a = ((y + box.Y) * dst.Width + x + box.X) * 4;
                int b = (y * src.Height / box.H * src.Width + x * src.Width / box.W) * 4;
                for (int c = 0; c < 3; c++) dst.Data[a + c] = (byte)(.8 * src.Data[b + c]);
            }
    }
}
