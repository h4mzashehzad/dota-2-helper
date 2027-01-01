using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Helper;

sealed class Dota(string game)
{
    public const int Port = 47321;
    public string Exe => Path.Combine(game, @"bin\win64\dota2.exe");
    public string Archive => Path.Combine(game, @"dota\pak01_dir.vpk");
    public string Config => Path.Combine(game, @"dota\cfg\gamestate_integration\gamestate_integration_dota2_helper.cfg");

    public static Dota Locate()
    {
        var custom = Environment.GetEnvironmentVariable("DOTA_GAME_DIR");
        if (custom != null) return Check(custom);
        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (steam != null)
        {
            var roots = new List<string> { steam };
            var libraries = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
            if (File.Exists(libraries))
                foreach (var line in File.ReadLines(libraries))
                {
                    var fields = line.Split('"');
                    if (fields.Length >= 5 && fields[1] == "path")
                        roots.Add(fields[3].Replace(@"\\", @"\"));
                }
            foreach (var root in roots.Distinct())
            {
                var dir = Path.Combine(root, @"steamapps\common\dota 2 beta\game");
                if (File.Exists(new Dota(dir).Exe)) return Check(dir);
            }
        }
        throw new IOException(@"Set DOTA_GAME_DIR to the Dota installation's game folder.");

        static Dota Check(string path)
        {
            var dota = new Dota(Path.GetFullPath(path));
            if (!File.Exists(dota.Exe) || !File.Exists(dota.Archive))
                throw new IOException("Expected Dota executable and pak01_dir.vpk under " + path);
            return dota;
        }
    }

    public string ReadToken()
    {
        if (!File.Exists(Config)) throw new IOException("Run install once before starting the listener.");
        var text = File.ReadAllText(Config);
        var token = Regex.Match(text, "[A-F0-9]{64}").Value;
        if (token.Length != 64 || text != Render(token))
            throw new IOException("Unrecognized or modified configuration. Left untouched: " + Config);
        return token;
    }

    public void Install()
    {
        if (File.Exists(Config)) { ReadToken(); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(Config)!);
        using var writer = new StreamWriter(File.Open(Config, FileMode.CreateNew, FileAccess.Write));
        writer.Write(Render(Convert.ToHexString(RandomNumberGenerator.GetBytes(32))));
    }

    public void Remove()
    {
        ReadToken();
        File.Delete(Config);
    }

    static string Render(string token) => $$"""
        "Dota 2 Helper"
        {
            "uri" "http://127.0.0.1:{{Port}}/gsi"
            "timeout" "3.0"
            "buffer" "0.1"
            "throttle" "0.2"
            "heartbeat" "1.0"
            "auth"
            {
                "token" "{{token}}"
            }
            "data"
            {
                "provider" "1"
                "map" "1"
                "player" "1"
                "hero" "1"
                "items" "1"
                "abilities" "1"
            }
        }
        """;
}
