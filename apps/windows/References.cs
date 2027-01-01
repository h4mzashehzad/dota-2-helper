using System.Text;
using System.Text.RegularExpressions;
using SteamDatabase.ValvePak;
using ValveResourceFormat;
using ValveResourceFormat.ResourceTypes;

namespace Helper;

// Resolve only installed UI art and the public hero ID catalog. No extracted files or web calls.
sealed class References : IDisposable
{
    readonly Package pack = new();
    readonly Dictionary<string, List<Icon>> spells = [];
    readonly string[] variants;
    public List<Icon> Heroes { get; } = [];
    public Dictionary<string, string> Portraits { get; } = [];
    public List<(string Id, string Path)> Cosmetics { get; } = [];
    public Dictionary<string, Skill[]> Roster { get; } = [];

    public References(string archive)
    {
        pack.Read(archive);
        const string prefix = "panorama/images/spellicons/";
        variants = pack.Entries!["vtex_c"]
            .Where(e => e.DirectoryName.StartsWith(prefix, StringComparison.Ordinal) && e.FileName.EndsWith("_png"))
            .Select(e => e.DirectoryName["panorama/images/".Length..] + "/" + e.FileName[..^4]).ToArray();
        var list = Text("scripts/npc/npc_heroes.txt");
        foreach (Match entry in Regex.Matches(list, @"heroes/(npc_dota_hero_[a-z0-9_]+)\.txt"))
        {
            var name = entry.Groups[1].Value;
            var definition = Text($"scripts/npc/heroes/{name}.txt");
            if (!int.TryParse(Regex.Match(definition, "\"HeroID\"\\s+\"(\\d+)\"").Groups[1].Value, out var id)
                || id <= 0 || name is "npc_dota_hero_base" or "npc_dota_hero_target_dummy") continue;
            Portraits[id.ToString()] = "heroes/" + name;
            Roster[id.ToString()] = Regex.Matches(definition, "\"Ability[0-9]+\"\\s+\"([a-z0-9_]+)\"")
                .Select(m => m.Groups[1].Value).Where(a => !a.StartsWith("special_bonus_") && a != "generic_hidden")
                .Distinct().Select(a => new Skill(a, 0)).ToArray();
            foreach (var dir in new[] { "heroes", "heroes/selection" })
                if (Read(dir + "/" + name) is Pixels image)
                    Heroes.Add(new(id.ToString(), image));
        }
        var ids = Portraits.ToDictionary(pair => Path.GetFileName(pair.Value), pair => pair.Key);
        foreach (var entry in pack.Entries["vtex_c"].Where(e => e.DirectoryName == "panorama/images/heroes"))
        {
            var match = Regex.Match(entry.FileName, @"^(.+)_(?:alt|persona)\d*_png$");
            if (!match.Success || !ids.TryGetValue(match.Groups[1].Value, out var id)) continue;
            var path = "heroes/" + entry.FileName[..^4];
            if (Read(path) is not Pixels image) continue;
            Cosmetics.Add((id, path));
            Heroes.Add(new(id, image));
        }
        if (Heroes.Count == 0) throw new InvalidDataException("No local hero icons found.");
    }

    public List<Icon> Abilities(Skill[] skills)
    {
        var result = new List<Icon>();
        foreach (var skill in skills)
        {
            if (skill.Name.StartsWith("seasonal_") || skill.Name.StartsWith("plus_")) continue;
            if (!spells.TryGetValue(skill.Name, out var icons))
            {
                icons = [];
                var basePath = "spellicons/" + skill.Name;
                if (Read(basePath) is Pixels image) icons.Add(new(skill.Name, image));
                foreach (var path in variants)
                {
                    var file = Path.GetFileName(path);
                    if (file != skill.Name && !file.StartsWith(skill.Name + "_arcana", StringComparison.Ordinal)
                        && !file.StartsWith(skill.Name + "_immortal", StringComparison.Ordinal)) continue;
                    if (Read(path) is Pixels variant) icons.Add(new(skill.Name, variant));
                }
                spells[skill.Name] = icons;
            }
            result.AddRange(icons);
        }
        return result;
    }

    string Text(string path)
    {
        var entry = pack.FindEntry(path);
        if (entry == null) return "";
        pack.ReadEntry(entry, out var data);
        return Encoding.UTF8.GetString(data);
    }

    public Pixels? Read(string path)
    {
        var entry = pack.FindEntry("panorama/images/" + path + "_png.vtex_c");
        if (entry == null) return null;
        pack.ReadEntry(entry, out var data);
        using var resource = new Resource();
        resource.Read(new MemoryStream(data));
        if (resource.DataBlock is not Texture texture) return null;
        using var bitmap = texture.GenerateBitmap();
        if (bitmap.ColorType != SkiaSharp.SKColorType.Bgra8888 || bitmap.RowBytes != bitmap.Width * 4) return null;
        return new Pixels(bitmap.Width, bitmap.Height) { Data = bitmap.Bytes };
    }

    public void Dispose() => pack.Dispose();
}
