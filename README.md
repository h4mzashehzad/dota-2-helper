# Dota 2 Helper

An open-source project in development for phone-based Dota coaching. The current Windows prototype combines local Game State Integration (GSI) with recognition of visible portraits and ability icons. It emits structured console output. No overlay, phone connection, recommendations or background startup yet.

[Phase 0 measurements](docs/windows-phase0.md) · [Roadmap](PLAN.md) · [Technical design](docs/engineering.md)

## Try the Windows prototype

Use Windows 11 x64, PowerShell and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The first build restores NuGet packages. The launcher also recognizes a private SDK in `%LOCALAPPDATA%\Dota2HelperDev\dotnet`. Run from the repository root.

```powershell
.\helper.ps1 self-test
.\helper.ps1 catalog
.\helper.ps1 install
.\helper.ps1 listen --screen
```

1. **Self-test** exercises the actual HTTP listener on an ephemeral loopback port and synthetic images, without Dota. **Catalog** checks local Dota icons and tests scaled images in memory.
2. **Install** writes one file, `game\dota\cfg\gamestate_integration\gamestate_integration_dota2_helper.cfg`, containing a random local token. Existing integrations and Steam settings are left alone. Do this once. For a nonstandard Steam library, set `$env:DOTA_GAME_DIR` to the full path of the installation's `game` folder first.
3. **Listen** starts this process for the current terminal session. In Steam, open Dota 2 → Properties → General → Launch Options. Add `-gamestateintegration` while keeping your existing flags, then restart Dota. A one-time launch through Steam with the flag works too. [Valve's launch note](https://www.dota2.com/newsentry/4491783379124370818) describes the performance tradeoff.
4. Start a private practice game. Keep Dota foregrounded while testing. The helper uses the window size and searches for a four-, five- or six-slot ability bar. Only 1920×1080 has been sampled in live play. Inspect the terminal after the test. Press **Ctrl+C** to stop. The helper never controls Dota.

The `--screen` flag authorizes the foreground Dota game window for this run. Windows can show a capture indicator. The app samples the portrait strips in draft and the ability bar during play. It discards images in memory. It reads installed UI textures for comparison and does not redistribute them. The client sends no gameplay or image data to a remote backend. Terminal output includes player-state statistics, so treat any logs you choose to save as private.

| Command | Behavior |
|---|---|
| `.\helper.ps1 listen` | Use GSI without screen capture. |
| `.\helper.ps1 listen --draft` | Add only portrait detection. |
| `.\helper.ps1 listen --abilities` | Add only ability icon detection. |
| `.\helper.ps1 matrix` | Exercise the installed roster, alternate portraits, preview changes, locks and scaled ability bars on generated frames. Runs offline after build. |
| `.\helper.ps1 check-window` | Test one foreground Dota frame and report dimensions only. Switch back to Dota within 15 seconds. |
| `.\helper.ps1 remove` | Delete only the unchanged helper configuration. Restart Dota. Remove the launch flag yourself only if no other integrations need it. |

The equivalent direct command is `dotnet run -c Release --project apps/windows/Helper.csproj -- self-test`. Use this form if PowerShell script execution is disabled.

## Interpreting a session

The listener prints a JSON snapshot each second. `packets` counts accepted local posts. `frames` counts analyzed frames. `state` comes from GSI. Slot numbers start at **1**. A score measures visual similarity, not the probability of a lock.

| Field | Meaning |
|---|---|
| `portraitCandidates` | A raised, tinted preview is `Tentative`. Conflicting visual cues are `Unknown`. Neither counts as a pick, however long the image stays visible. |
| `confirmedPicks` | Two consecutive matching hero identities at the lowered position with full color and sufficient contrast. This is a visual inference. Use GSI for the local player's actual hero. |
| `abilitySlots` | Repeated matches between visible icons and GSI skill names. Shared artwork and conflicting slot assignments can leave gaps. |
| `layout` | Window dimensions and active geometry. For example, `1920x1080/5@1` means a five-slot bar at nominal scale. `unresolved` means no reliable row was found. |

When a player changes the preview, the slot must earn fresh evidence. A preview followed by a lock of the same hero also requires two new matching observations. Missing, duplicate and low-confidence images are omitted. Left and right are screen regions, with no automatic enemy assignment.

- **Zero packets** — check the launch flag, restart Dota after installation, and enter a practice lobby. Verify TCP port 47321 is free. The listener binds only to 127.0.0.1. Do not open a firewall port.
- **Waiting or stale** — menu, unknown and spectator states suspend recognition. GSI is stale after 3.5 seconds. A screenshot cannot refresh the game clock.
- **Packets but no frames** — check the selected mode, Dota focus, window dimensions and current game phase. Try borderless mode. Windows capture permissions or an unsupported HUD can prevent recognition.
- **Frames but no matches** — [layout.json](apps/windows/layout.json) defines draft strip geometry by aspect ratio and ability bar geometry in 1080-high units. Draft positions are relative to the top center. Ability rows are relative to the bottom center. The helper tests seven HUD scales from 80% to 110%. For a custom layout, adjust its pitch (distance between slot centers), icon size and offsets, then restart the helper. Unsupported shapes, letterboxing and UI changes may need recalibration.
- **Modified configuration** — the helper refuses to overwrite or remove a file it does not recognize. Review it locally. Never publish its token.

Use the prototype for controlled testing. [Valve's enforcement guidance](https://www.dota2.com/newsentry/3677788723152833273) and the [Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/) apply. There is no guarantee against enforcement or claim of approval.
