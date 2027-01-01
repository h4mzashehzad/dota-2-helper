namespace Helper;

record Target(long Generation, bool Draft, Skill[] Skills);
record Snapshot(long Session, PlayerState? State, bool Stale, string Recognition, Hit[] PortraitCandidates,
    Hit[] ConfirmedPicks, Hit[] AbilitySlots, string? Layout, long Packets, long Frames);

sealed class Session(bool portraits = true, bool abilities = true)
{
    readonly Lock gate = new();
    PlayerState? player;
    string match = "";
    long generation, session, lastPacket, lastFrame, packets, frames;
    string status = portraits || abilities ? "waiting" : "off";
    Hit[] previous = [], candidates = [], confirmed = [], bar = [];
    string? layout;
    // Dota can send a brief non-player packet between showcase and pregame.
    // Only bridge that gap for a matching, nonzero game ID and local player state.
    (long Until, string Match, string Team, int Hero, Hit[] Picks)? transition;

    public void Update(PlayerState state, string matchId, long now)
    {
        lock (gate)
        {
            if (now < lastPacket) return;
            var id = long.TryParse(matchId, out long n) && n > 0 ? matchId : "";
            if (state.Phase == "WAITING" && player is { Phase: "TEAM_SHOWCASE" or "STRATEGY_TIME", Team: string team, HeroId: int hero }
                && match != "" && (id == "" || id == match) && now - lastPacket <= 3500)
                transition = (now + 8000, match, team, hero, confirmed);
            bool resume = transition is { } pending && now <= pending.Until && state.Phase == "PRE_GAME"
                && id == pending.Match && state.Team == pending.Team && state.HeroId == pending.Hero;
            if (transition is { } saved && (now > saved.Until || id != "" && id != saved.Match))
                transition = null;
            bool newMatch = (id != "" && match != "" && id != match)
                || (state.InDraft && player?.InGame == true)
                || (!resume && (state.InGame || state.InDraft) && (player is null || player.Phase is "WAITING" or "POST_GAME"));
            if (newMatch || state.Phase == "WAITING")
            {
                if (newMatch) session++;
                match = "";
                confirmed = [];
                layout = null;
            }
            if (id != "") match = id;
            if (newMatch || player?.Phase != state.Phase || player.HeroId != state.HeroId ||
                player.Team != state.Team || !player.Skills.Select(s => s.Name).SequenceEqual(state.Skills.Select(s => s.Name))
                || now - lastPacket > 3500)
            {
                generation++;
                previous = candidates = bar = [];
                if (state.InDraft || player?.Team != state.Team || now - lastPacket > 3500)
                    confirmed = [];
                if (portraits || abilities) status = "waiting";
            }
            if (resume && transition is { } restore) confirmed = restore.Picks;
            if (state.Phase != "WAITING") transition = null;
            player = state;
            lastPacket = now;
            packets++;
        }
    }

    public Target? ForCapture(long now)
    {
        lock (gate)
        {
            if (now - lastPacket > 3500 || player == null) return null;
            if (portraits && player.InDraft) return new(generation, true, []);
            if (abilities && player.InGame && player.HeroId != null && player.Skills.Length > 0)
                return new(generation, false, player.Skills);
            return null;
        }
    }

    public void Unavailable(string reason)
    {
        lock (gate)
        {
            status = reason;
            generation++;
            previous = candidates = bar = [];
            if (player?.InDraft == true) confirmed = [];
        }
    }

    public void Observe(Target target, Reading reading, long now)
    {
        lock (gate)
        {
            if (target.Generation != generation || now - lastPacket > 3500 || now <= lastFrame) return;
            var size = $"{reading.Width}x{reading.Height}/{reading.Geometry}";
            if (layout != size || now - lastFrame > 1800) previous = [];
            layout = size;
            status = target.Draft ? "portraits" : "abilities";
            var stable = reading.Hits.Where(h => previous.Any(p => p.Region == h.Region
                && p.Slot == h.Slot && p.Icon == h.Icon && p.Appearance == h.Appearance)).ToArray();
            if (target.Draft)
            {
                // Duration alone can never promote a hover. A change of appearance
                // or slot identity must earn two fresh observations.
                candidates = stable.Where(h => h.Appearance is Appearance.Tentative or Appearance.Unknown).ToArray();
                confirmed = stable.Where(h => h.Appearance == Appearance.FullColor).ToArray();
            }
            else bar = stable;
            previous = reading.Hits;
            lastFrame = now;
            frames++;
        }
    }

    public Snapshot View(long now)
    {
        lock (gate)
        {
            bool stale = player == null || now - lastPacket > 3500;
            bool expired = stale || now - lastFrame > 1800;
            return new(session, player, stale, expired && status is "portraits" or "abilities" ? "stale" : status,
                expired ? [] : candidates, stale || (expired && player?.InDraft == true) ? [] : confirmed,
                expired ? [] : bar, layout, packets, frames);
        }
    }
}
