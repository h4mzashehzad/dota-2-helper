namespace Helper;

static partial class Checks
{
    public static void Matrix(Dota dota)
    {
        using var refs = new References(dota.Archive);
        var layout = Layout.Load(Path.Combine(AppContext.BaseDirectory, "layout.json"));
        PracticeSequence(refs, layout);
        var portraits = refs.Portraits.Select(p => (Id: p.Key, Image: refs.Read(p.Value)!)).ToArray();
        foreach (var p in portraits.Where(p => p.Image == null)) Console.WriteLine($"Missing {p.Id} {refs.Portraits[p.Id]}");
        Expect(portraits.Length > 100 && portraits.All(p => p.Image != null), $"all {portraits.Length} installed wide portraits");
        // Use one appearance of an identity per frame to avoid duplicate-slot rejection.
        var groups = portraits.Chunk(10).ToList();
        foreach (var variant in refs.Cosmetics)
        {
            var image = refs.Read(variant.Path)!;
            var index = groups.FindIndex(g => g.Length < 10 && g.All(p => p.Id != variant.Id));
            if (index < 0) groups.Add([(variant.Id, image)]);
            else groups[index] = [.. groups[index], (variant.Id, image)];
        }
        int incorrect = 0, falseLocks = 0, total = 0, locks = 0, previews = 0;
        var perLayout = portraits.Length + refs.Cosmetics.Count;
        foreach (var (width, height) in new[] { (1024,768), (1280,720), (1280,1024), (1366,768), (1440,900),
            (1920,1080), (1920,1200), (2560,1080), (2560,1440), (3440,1440), (3840,2160), (5120,1440) })
        {
            var frame = new Pixels(width, height);
            var slots = layout.Portraits(width, height);
            int full = 0, hover = 0;
            foreach (var group in groups)
                foreach (var state in new[] { Appearance.FullColor, Appearance.Tentative, Appearance.Unknown })
                {
                    var preview = state != Appearance.FullColor;
                    Array.Clear(frame.Data, 0, width * height / 10 * 4);
                    for (int i = 0; i < group.Length; i++)
                    {
                        var rect = slots[i] with { X = slots[i].X + (i % 3 - 1), Y = preview ? 0 : slots[i].Y };
                        Draw(frame, rect, group[i].Image);
                        if (state == Appearance.Tentative) Tint(frame, rect);
                    }
                    var reading = Vision.Analyze(frame, layout, true, refs.Heroes);
                    foreach (var hit in reading.Hits)
                    {
                        var index = hit.Slot - 1 + (hit.Region == "right" ? 5 : 0);
                        if (index >= group.Length || hit.Icon != group[index].Id) incorrect++;
                        if (preview && hit.Appearance == Appearance.FullColor) falseLocks++;
                        if (state == Appearance.Tentative && hit.Appearance == Appearance.Tentative) hover++;
                        if (!preview && hit.Appearance == Appearance.FullColor) full++;
                    }
                }
            Console.WriteLine($"{width}x{height}  full={full}  tentative={hover}  each out of {perLayout}");
            locks += full; previews += hover; total += perLayout;
        }
        Console.WriteLine($"Draft: full {locks}/{total}, tentative {previews}/{total}, wrong identities {incorrect}, false locks {falseLocks}");
        Expect(incorrect == 0 && falseLocks == 0 && locks >= .95 * total && previews >= .95 * total, "draft regression gate");
        AbilityMatrix(refs, layout);
    }

    // Independent 1080p coordinates and reduced tone observations from the practice run.
    // No captured pixels. Render the installed art at the measured positions.
    static void PracticeSequence(References refs, Layout layout)
    {
        var frame = new Pixels(1920, 1080);
        var draft = new PlayerState("HERO_SELECTION", -25, false, "radiant", null, null, 600, [], []);
        var session = new Session();
        long time = 1000;
        Snapshot Advance(Reading reading)
        {
            time += 400;
            session.Update(draft, "1", time);
            session.Observe(session.ForCapture(time)!, reading, time);
            return session.View(time);
        }
        foreach (var (id, tone) in new[] { ("48", new Tone(80, 13, .002f)), ("93", new Tone(74, 12.9f, .002f)) })
        {
            var icon = refs.Heroes.First(h => h.Name == id);
            Expect(tone.Compare(icon.Tone, true) == Appearance.Tentative, $"measured tentative tone for hero {id}");
            var b = new Box(210, 0, 118, 66);
            Draw(frame, b, refs.Read(refs.Portraits[id])!);
            Tint(frame, b);
            var reading = Vision.Analyze(frame, layout, true, refs.Heroes);
            var first = Advance(reading);
            Expect(first.PortraitCandidates.Length == 0 && first.ConfirmedPicks.Length == 0, "changed preview requires fresh evidence");
            for (int repeat = 0; repeat < 25; repeat++)
            {
                var held = Advance(reading);
                if (held.ConfirmedPicks.Length != 0 || held.PortraitCandidates is not [{ Appearance: Appearance.Tentative } h] || h.Icon != id)
                    throw new InvalidOperationException($"Held preview failed for {id}");
            }
            Console.WriteLine($"PASS   held hero {id} stays tentative for ten seconds");
        }
        Expect(new Tone(93, 48.1f, .132f).Compare(refs.Heroes.First(h => h.Name == "93").Tone, false) == Appearance.FullColor,
            "measured Slark lock tone");
        Array.Clear(frame.Data);
        Draw(frame, new Box(208, 6, 118, 66), refs.Read(refs.Portraits["93"])!);
        var locked = Vision.Analyze(frame, layout, true, refs.Heroes);
        Expect(Advance(locked).ConfirmedPicks.Length == 0 && Advance(locked).ConfirmedPicks is [{ Icon: "93", Slot: 1 }],
            "Slark needs two full-color observations after the hover");
        var partial = locked with { Hits = [new("left", 1, "93", .99, Appearance.Unknown)] };
        Expect(Advance(partial).ConfirmedPicks.Length == 0 && Advance(partial).ConfirmedPicks.Length == 0,
            "unclear appearance demotes the slot even at high identity confidence");
        var slark = new[] { "slark_dark_pact", "slark_pounce", "slark_saltwater_shiv", "slark_shadow_dance" };
        var icons = refs.Abilities(slark.Select(n => new Skill(n, 0)).ToArray());
        Draw(frame, new Box(892, 948, 50, 50), refs.Read("spellicons/slark_pounce")!);
        Draw(frame, new Box(958, 950, 46, 46), refs.Read("spellicons/slark_saltwater_shiv")!);
        var bar = Vision.Analyze(frame, layout, false, icons);
        Expect(bar.Hits is [{ Slot: 2, Icon: "slark_pounce" }, { Slot: 3, Icon: "slark_saltwater_shiv" }],
            "partially visible Slark bar at measured positions");
    }

    static void AbilityMatrix(References refs, Layout layout)
    {
        var cases = new[] { (1280, 720, 0.8), (1440, 900, 0.85), (1920, 1080, 1.0), (2560, 1440, 0.9), (3440, 1440, 1.1) };
        var heroes = refs.Roster.Select(entry => (
            Id: entry.Key,
            Icons: refs.Abilities(entry.Value),
            Images: entry.Value.Select(skill => (skill.Name, Image: refs.Read("spellicons/" + skill.Name)))
                .Where(x => x.Image != null).ToArray())).ToArray();
        Expect(heroes.All(h => h.Images.Length > 0), "at least one mapped ability per installed hero");
        int count = 0, correct = 0, incorrect = 0, stress = 0;
        foreach (var (width, height, scale) in cases)
        {
            var frame = new Pixels(width, height);
            int before = correct, expected = count;
            foreach (var hero in heroes)
                foreach (var group in hero.Images.Chunk(6))
                {
                    var bar = layout.Bars.MinBy(b => Math.Abs(b.Slots - group.Length))!;
                    var boxes = Layout.Buttons(width, height, bar, scale);
                    for (int i = 0; i < group.Length; i++)
                    {
                        Draw(frame, boxes[i], group[i].Image!);
                        count++;
                    }
                    // Live recognition compares against the names in the current GSI packet.
                    // Also test the harder case of every mutually exclusive variant at once.
                    var active = refs.Abilities(group.Select(x => new Skill(x.Name, 1)).ToArray());
                    int Check(List<Icon> icons)
                    {
                        var result = Vision.Analyze(frame, layout, false, icons);
                        foreach (var hit in result.Hits)
                            if (hit.Slot > group.Length || hit.Icon != group[hit.Slot - 1].Name)
                            {
                                incorrect++;
                                Console.WriteLine($"Unexpected hit for {hero.Id} in {result.Geometry}: {hit}");
                            }
                        return result.Hits.Length;
                    }
                    int placed = Check(active);
                    correct += placed;
                    stress += active.SequenceEqual(hero.Icons) ? placed : Check(hero.Icons);
                    foreach (var b in boxes)
                        for (int y = b.Y; y < b.Y + b.H; y++) Array.Clear(frame.Data, 4 * (y * width + b.X), 4 * b.W);
                }
            Console.WriteLine($"{width}x{height} HUD {scale}: {correct - before}/{count - expected} correctly placed");
        }
        Console.WriteLine($"Abilities: {correct}/{count} with active names, {stress}/{count} with full catalog, wrong slots or identities {incorrect}");
        Expect(incorrect == 0 && correct >= .95 * count, "ability regression gate");
    }

    // Independent test rendering for a dark, desaturated draft preview with a cool tint.
    static void Tint(Pixels frame, Box b)
    {
        for (int y = b.Y; y < b.Y + b.H; y++)
            for (int x = b.X; x < b.X + b.W; x++)
            {
                var offset = 4 * (y * frame.Width + x);
                var d = frame.Data;
                var gray = (d[offset] * .114 + d[offset + 1] * .587 + d[offset + 2] * .299) * .3;
                d[offset] = (byte)(gray * .87);
                d[offset + 1] = (byte)(gray * .75);
                d[offset + 2] = (byte)(gray * .67);
            }
    }
}
