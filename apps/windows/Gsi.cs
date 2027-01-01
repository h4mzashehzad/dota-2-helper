using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Logging;

namespace Helper;

record Skill(string Name, int? Level);
record PlayerState(string Phase, int? Clock, bool? Paused, string? Team, int? HeroId, int? Level,
    int? Gold, Dictionary<string, string> Items, Skill[] Skills)
{
    public bool InDraft => Phase is "HERO_SELECTION" or "STRATEGY_TIME";
    public bool InGame => Phase is "PRE_GAME" or "GAME_IN_PROGRESS";
}

static class Gsi
{
    public static WebApplication Server(int port, string token, Session session)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Listen(IPAddress.Loopback, port, l => l.Protocols = HttpProtocols.Http1);
            server.Limits.MaxRequestBodySize = 128 * 1024;
            server.Limits.MaxConcurrentConnections = 8;
            server.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(4);
        });
        var app = builder.Build();
        var secret = Encoding.ASCII.GetBytes(token);
        var arrivals = new Queue<long>();
        app.MapPost("/gsi", async (HttpContext ctx) =>
        {
            var now = Environment.TickCount64;
            lock (arrivals)
            {
                while (arrivals.TryPeek(out var first) && now - first >= 1000) arrivals.Dequeue();
                if (arrivals.Count >= 40) return Results.StatusCode(429);
                arrivals.Enqueue(now);
            }
            if (ctx.Request.ContentType != null && !ctx.Request.HasJsonContentType())
                return Results.StatusCode(415);
            try
            {
                using var json = await JsonDocument.ParseAsync(ctx.Request.Body, new() { MaxDepth = 20 }, ctx.RequestAborted);
                var root = json.RootElement;
                var received = root.At("auth").Text("token");
                if (received == null || !CryptographicOperations.FixedTimeEquals(secret, Encoding.UTF8.GetBytes(received)))
                    return Results.Unauthorized();
                if (root.At("provider").Number("appid") is int id && id != 570) return Results.BadRequest();
                var state = Parse(root);
                session.Update(state, root.At("map").At("matchid").ToString(), now);
                return Results.Ok();
            }
            catch (JsonException) { return Results.BadRequest(); }
        });
        return app;
    }

    static JsonElement At(this JsonElement obj, string key) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var value) ? value : default;
    static string? Text(this JsonElement obj, string key) =>
        obj.At(key) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
    static int? Number(this JsonElement obj, string key) =>
        int.TryParse(obj.At(key).ToString(), out int n) ? n : null;

    // Construct a new allowlisted snapshot. Never forward raw player data or previous/delta blocks.
    static PlayerState Parse(JsonElement root)
    {
        var map = root.At("map");
        var player = root.At("player");
        var hero = root.At("hero");
        var team = player.Text("team_name")?.ToLowerInvariant();
        var phase = map.Text("game_state")?.Replace("DOTA_GAMERULES_STATE_", "");
        if (player.Text("activity") != "playing" || team is not ("radiant" or "dire")
            || player.At("team2").ValueKind != JsonValueKind.Undefined
            || hero.At("team2").ValueKind != JsonValueKind.Undefined
            || phase is not ("HERO_SELECTION" or "STRATEGY_TIME" or "TEAM_SHOWCASE" or "PRE_GAME" or "GAME_IN_PROGRESS" or "POST_GAME"))
            return new("WAITING", null, null, null, null, null, null, [], []);

        var items = new Dictionary<string, string>();
        if (root.At("items") is { ValueKind: JsonValueKind.Object } inventory)
            foreach (var entry in inventory.EnumerateObject())
                if (Regex.IsMatch(entry.Name, @"^(slot[0-8]|stash[0-5]|neutral0|teleport0)$")
                    && entry.Value.Text("name") is string item && Regex.IsMatch(item, "^item_[a-z0-9_]{1,80}$"))
                    items[entry.Name] = item;
        var skills = new List<Skill>();
        for (int i = 0; i < 32; i++)
        {
            var ability = root.At("abilities").At("ability" + i);
            if (ability.Text("name") is string name && Regex.IsMatch(name, "^[a-z][a-z0-9_]{1,80}$"))
                skills.Add(new(name, ability.Number("level")));
        }
        bool? paused = map.At("paused").ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
        return new(phase, map.Number("clock_time"), paused, team, hero.Number("id") is > 0 and var h ? h : null,
            hero.Number("level"), player.Number("gold"), items, skills.ToArray());
    }
}
