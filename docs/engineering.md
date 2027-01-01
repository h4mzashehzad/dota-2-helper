# Technical design and verification

[Plan](../PLAN.md) · [Data evidence](research.md) · [Phone workflows](experience.md) · [Skills](skills.md)

## Smallest system that supports the whole match

```text
Dota 2                     Windows companion                 Expo phone
GSI (local HTTP) ─────► normalize player state ─┐
Dota window ──────────► recognize visible icons ┴─► merge ── WSS ──► phone
                                                    │                ├─ advice and alerts
                                         local history and pairing   └─ settings and review
                                         (structured data only)

Permitted public data + original guides ─► offline job ─► signed pack ─► phone
```

No required central account, live relay, overlay, public inbound port or continuous internet connection. Keep external downloads independent from local play. The PC never receives gameplay instructions. Pairing and privacy controls affect the companion only.

### Proposed stack

- **Windows.** C# on [.NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [WinUI 3](https://learn.microsoft.com/en-us/windows/apps/winui/) for a small setup window, [Windows notification area](https://learn.microsoft.com/en-us/windows/win32/shell/taskbar) for background controls, ASP.NET Core [Kestrel](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/kestrel/endpoints) for scoped listeners and SQLite for local sessions. Run one user process at sign-in. No permanent administrator privileges or system-wide Windows service.
- **Phone.** Expo, React Native, TypeScript and Expo Router. Use [development builds](https://docs.expo.dev/develop/) from the start for local discovery and device-specific transport. Prefer platform libraries behind one small [Expo native module](https://docs.expo.dev/workflow/customizing/) when the built-in socket cannot validate a paired local server. Test the actual native stack on both OSes. Pin versions after proving compatibility.
- **Data.** A small scheduled or manually run TypeScript job, a local database and versioned static files. Start with simple grouped counts and original guides. No continuous backend, message broker, model server or per-player API calls. Keep any provider credentials in the job environment.
- **Repository.** Use `apps/windows`, `apps/mobile`, `data` for generation and reviewed content, `protocol` for versioned JSON schemas and synthetic fixtures, and `docs`. Introduce directories when used. CI verifies protocol examples against both languages. Keep the advice implementation in one place on the phone.

### Modules and seams

Apply `codebase-design` by grouping behavior behind a small interface. Introduce a seam where real adapters vary. Apply `ponytail:ponytail` by keeping transport and storage concrete until a second implementation is needed.

| Module | What callers need to know | Work kept inside |
|---|---|---|
| Capture | Emit typed observations with source, session, phase, freshness and evidence quality. | GSI parsing on loopback, window capture and recognition, field allowlist and frame disposal. Use fixture adapters to test both sources. |
| Session | Advance a session with an observation or a lapse in contact. Receive a state and meaningful changes. | Source reconciliation, start/end detection, revision numbers, game clock, pauses, reconnect, swaps, missing intervals and match transitions. |
| Paired link | Pair, subscribe to the latest state, read authorized summaries or revoke a device. | Discovery, certificate trust, authentication, retries, rate limits and version checks. |
| History | Record a normalized sample, finalize a session, list comparable games or delete records. | Local retention, gaps, deduplication, transactions and profile separation. |
| Advice | Given the latest state, known draft, choices, preferences and pack, return ordered suggestions or a reason to abstain. | Matchup estimates, recipe progress, timing eligibility, explanations, confidence and suppression. Deterministic and side-effect free. |
| Presentation | Display the current decision and apply a user action. | Layout, accessibility, feedback, event deduplication, cooldowns and speech. Screens never parse GSI or fetch public stats. |

Test each module through the same interface its callers use. Refactor if handling an unknown field or changed rule requires edits to many screens.

## PC setup and capture

1. Detect Steam libraries and Dota's folder in the current Windows profile. Provide a picker for custom or multiple installations. Validate that the location is Dota. Explain every write and whether elevation is needed.
2. Create only the companion's `game/dota/cfg/gamestate_integration/gamestate_integration_dota2_helper.cfg` under the Dota installation. Use a loopback URI, unique random token, minimal data groups and a measured heartbeat. Preserve unrelated files and launch flags. Never overwrite an unknown file. Test ports for conflicts.
3. Walk the player through [Valve's documented launch flag](https://www.dota2.com/newsentry/4491783379124370818) `-gamestateintegration` where required, with copyable text. Verify actual receipt after restart. Do not silently rewrite Steam configuration. Show separate results for local listener health, game feed, recognition and phone link.
4. Run once at user sign-in if enabled. Close the setup window into the tray. Recover after Windows sleep, Explorer restart and an IP change. Respect disabled startup and pause. When idle, listen without busy polling. Offer repair after Dota moves.
5. On uninstall remove only owned, unchanged files, startup registrations, firewall exceptions and credentials. Offer explicit history export or deletion. Explain any manually added launch flag that might also be used by another tool.

**Listener separation.** Accept game POSTs on loopback only. Check the token, content type compatibility, schema, body size and rate. Never expose the ingest route on the LAN listener, even under a different Host header. Use separate listener routing and integration tests. Drop names, Steam IDs, lobby contents, chat, unexpected player arrays, spectator payloads and unneeded fields before logging or persistence. Unknown mode defaults to limited operation. Avoid recording raw incoming requests.

## Screen recognition and GSI

[WiseDraft](https://wisedraft.online/) identifies two visual inputs. Use the same inputs and keep feedback on the phone. The following Windows implementation is a proposal. WiseDraft does not specify its capture API, algorithm or matching thresholds.

### Capture lifecycle

1. During setup explain the two image regions, allow each to be disabled and obtain consent for the Dota game window. Use [Windows Graphics Capture](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture) with a window target. Never capture the full display. Respect Windows privacy prompts and capture indicators. A system border may appear even though the app draws no overlay.
2. Verify the window belongs to the configured Dota executable before starting. Test [CreateForWindow](https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow) for reacquiring a new game window under the saved preference. Never trust a window title or reused handle alone. If the OS requires renewed consent, report it on the phone and in the tray. Continue GSI without interrupting the game.
3. When Dota is active, use the GSI phase to select draft or ability regions. If GSI starts late, use known draft layout markers in the portrait region to start a provisional draft. Associate it only with the matching game. Reject spectator and replay contexts. Suspend recognition when minimized, out of focus, locked, unsupported or ambiguous. Release buffers on close, pause of capture, revocation or match end.
4. Windows may deliver an entire game-window frame. Crop immediately in memory and analyze only the allowed regions. Process the newest frame only. Start with 2–4 samples per second in draft and short ability-bar checks at hero lock, level changes or layout changes. Tune against measured accuracy and game performance. Never save, upload, stream, log or include frames or crops in diagnostics. No text OCR, player names, chat or minimap analysis.

### Recognition and conflict handling

- **Draft.** Find the team strips using validated layout anchors. Normalize scale and aspect ratio, crop slots, reject placeholders, previews and animations, then compare with authorized reference portraits. Start with template matching. Require a strong match, separation from the runner-up and agreement across successive observations. Determine ally/enemy only with reliable side information. Keep bans manual unless supplied by verified GSI. A hero appearing somewhere in the selection grid is never proof of a pick.
- **Abilities.** Match the player's visible bar against the known hero's valid icons. Use the mapping to show the recommended skill and slot on the phone. Use GSI for learned levels and available points when exposed. A visible icon by itself cannot confirm a level-up. Invalidate the mapping on transformations, copied skills, swaps and layout changes. Fall back to the guide name when the slot is uncertain.
- **Authority.** GSI owns clock, pause, gold, inventory, hero and confirmed skill state. Recognition fills visible draft gaps and maps ability slots. For a conflicting confirmed pick, defer to a verified player-visible GSI field and flag the disagreement. A manual phone correction pins that draft slot for this session until cleared. Keep corrections separate from raw observations. Reject late observations from a previous phase or session. Never refresh the GSI clock from a screen event.
- **Degradation.** Retain confirmed picks through brief occlusion. Mark ambiguous or changed slots unknown until stable. Pause slot-specific prompts if the ability bar becomes stale. Surface recognition status independently from network and GSI health. The player can disable recognition and continue using the same phone session.
- **Validation.** Test 16:9 at 1080p and 1440p first, then ultrawide, window resizing, HUD scaling, alternate icons, localization, color settings and patch changes. Use approved synthetic or separately licensed fixtures with labeled slots, including negative cases. Split validation by game and layout. Count incorrect acceptances, abstentions and misses separately. Disable incompatible templates when a patch changes the HUD. Ship reference assets only with documented rights.

## Pair once, reconnect locally

1. Open pairing deliberately on the PC. Display a short-lived QR containing a protocol version, private endpoint, stable random PC identifier, certificate identity and a high-entropy single-use invitation. Expire it after two minutes. Include no Steam ID. Treat QR images as secrets.
2. The phone requests camera and LAN permission in context. Establish TLS using the PC identity supplied out of band before sending the invitation. Validate with platform trust APIs, including expiry and intended identity. Do not install a device-wide certificate authority, enable global cleartext exceptions or accept arbitrary certificates. For camera-free setup, discover or enter the local address, verify the displayed certificate fingerprint on both devices before exchanging credentials, and approve on the PC.
3. Confirm the new phone on Windows. Issue a revocable per-device credential over the authenticated channel. Keep Windows secret material in OS-protected storage and the phone credential in [Expo SecureStore](https://docs.expo.dev/versions/latest/sdk/securestore/). Avoid credentials in URLs or logs. Refuse reused or expired invitations. Revocation ends live sessions immediately. Re-pair on an untrusted identity change.
4. Discover the paired PC by mDNS/DNS-SD with a generic service label and opaque ID. Try the last working private address too. Discovery is untrusted. Authenticate on every connection. On multicast failure support the current PC address or a new QR. Never scan the subnet or open router ports.
5. Bind only to the selected trusted network interface. Scope the Windows firewall exception to this executable, port, Private profile and [local subnet](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/rules). Stop the listener when the profile becomes Public. Test IPv4, IPv6, multiple adapters, guest Wi-Fi isolation, VPNs and PC Ethernet to phone Wi-Fi. Explain that the same SSID cannot overcome client isolation.

Use [Apple's local network guidance](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy) for usage text and Bonjour service declarations. Follow [Android's target-specific local network permissions](https://developer.android.com/privacy-and-security/local-network-permission), including Android 17 targeting SDK 37 and the system picker option where applicable. Validate the actual sockets used for QR and mDNS. Denial must leave demo mode usable.

The native transport is a phase 0 risk. Validate [Apple server trust](https://developer.apple.com/documentation/Foundation/performing-manual-server-trust-authentication), [Android TLS guidance](https://developer.android.com/privacy-and-security/security-ssl) and [OWASP identity pinning pitfalls](https://mas.owasp.org/MASWE/MASVS-NETWORK/MASWE-0028/). Test wrong identity, changed certificate, invalid date, expired token, revoked device, wrong PC behind a reused IP, oversized frames and a simulated hostile discovery advertisement. Get independent review before release.

## Session protocol

Use an authenticated WebSocket over TLS for small full snapshots initially. Allow only typed companion operations, such as subscribe, resume, request history, pause or resume previously authorized recognition, change recording preference and delete with confirmation. Keep one active phone in v1. Retain no backlog of obsolete live frames.

Example synthetic snapshot with deliberately incomplete draft and inventory knowledge.

```json
{
  "version": 1,
  "type": "snapshot",
  "session": "demo-03",
  "seq": 142,
  "phase": "playing",
  "clockSeconds": 872,
  "paused": false,
  "sourceAgeMs": 120,
  "ruleset": "demo-v1",
  "self": { "heroId": 1, "level": 9, "gold": 680, "items": null },
  "recognition": { "status": "active", "layout": "demo-16x9" },
  "revealedDraft": [
    { "team": "enemy", "slot": 2, "heroId": 5, "source": "screen", "observedAtSeq": 21 }
  ],
  "abilitySlots": [
    { "slot": 1, "ability": "antimage_mana_break", "source": "screen", "observedAtSeq": 142 }
  ]
}
```

- Negotiate protocol range and capabilities at connection. Use a random session ID independent of account identifiers. A new game clears old picks, suppression keys and timers. Never replay an earlier session's live alerts. Treat absent or null information as unknown. An empty array means observed empty.
- Send only accepted identifiers, slots, source and freshness metadata. Use separate recognition states for active, disabled, permission needed and unsupported layout. The snapshot's sourceAgeMs measures GSI freshness. A new screen result cannot revive expired live guidance. Phone corrections survive a reconnect within the same session.
- Model waiting, drafting, pregame, playing and ended. Pause and stale are independent flags. Allow joining midgame. Support a phone-only provisional draft before the first packet. Ask before carrying ambiguous provisional picks into a new game.
- Use source game time, including negative pregame time, for all scheduling. Use monotonic elapsed time only between fresh packets. Never continue through a pause, jump or stale state. Separate phone-to-PC heartbeat from actual GSI freshness. Start with a one-second source heartbeat if verified, stale after three missed heartbeats, and tune based on measured traffic.
- On a gap discard older sequence numbers, fetch a fresh snapshot and re-evaluate from current facts. Back off retries with jitter. Deduplicate by session, rule and scheduled occurrence. Skip expired cues. On app resume, wait for fresh state. Verify an engineering latency target with instrumented round trips and clock offset estimates.
- Keep the phone foreground during play. Offer [keep-awake](https://docs.expo.dev/versions/latest/sdk/keep-awake/) while live, dim mode and immediate release on exit. [iOS can suspend background apps](https://developer.apple.com/documentation/uikit/preparing-your-ui-to-run-in-the-background). Make no promise of continuous locked-screen alerts. The PC can continue recording.

## History and privacy

Windows owns the local session record. Store allowed minute samples, meaningful item/level transitions and gaps, using an app-generated ID. Never backfill games played without the companion. No lookup of a player's external history. If game termination cannot be confirmed after a configurable grace period, mark the record partial and reconcile on reconnect. Do not infer a loss from a disconnect.

The phone may cache completed summaries, preferences and its own annotations for offline use. Key them by paired PC and session. Separate local profiles, exclude private data from cloud backups by default and document device-local access. Propose a configurable 90-day default retention, with keep-until-deleted and no-history options. The PC must acknowledge a recording change. Disable storage on the PC directly when the phone is offline. A private session still supports ephemeral live coaching.

Export only on request. Cascade deletion to connected copies, keep deletion markers for offline devices and purge cached records on next authorized sync. Explain when an offline or revoked device still holds a copy. Unpairing cannot remotely erase exported files. Diagnostics are opt-in and previewable. Sanitize tokens, addresses, identifiers and captured payloads. Disable analytics by default.

## From public statistics to specific advice

### A pack with an audit trail

1. Start with a small original guide pack and pinned ID catalogs. Keep separate manifests for patch, supported modes, languages and media. Track author, evidence, effective dates and reviewer for each rule.
2. Run one permitted data job outside the live path. Sample settled windows using [the research findings](research.md). Check rights and quotas first. As an initial daily ceiling try 100 lineup pages, 10 parsed-ID pages and 300 detail calls spread through the day. At up to 100 rows per lineup page, that is at most 10,000 candidate rows before filtering. Even 300 detailed games yield at most 3,000 player records before splitting by hero, position and patch. Expect sparse data. Honor lower provider limits, cache, back off on 429 and stop on authorization errors.
3. Remove identifiers at ingestion. Deduplicate on match ID in the job only. Check timestamps, completed games, active hero IDs, patch, valid teams, allowed modes, missing ranks and abnormal durations. Keep ranked, unranked, pro and Turbo populations separate. Track selection bias in parsed games. Never infer precise MMR from average tier.
4. Compute candidate counts, wins, ally pairs, enemy pairs, role confidence, build steps and item timing distributions from appropriate samples. Infer a role only when supported by lane, farm and other reviewed evidence. Validate against labeled examples. Fall back to lane or hero-level advice when uncertain.
5. Publish only authorized aggregates, never raw games. Include source, extraction window, sample sizes, coverage, schema, ruleset, content revision, minimum app version and checksums in a signed manifest. Verify with an established signature library and embedded trust key. Enforce size limits, reject executable content and roll back atomically to the last compatible version.
6. Check for updates outside matches, with user controls for Wi-Fi only, manual updates and fully offline use. Pin a pack for a game. If the active patch is unknown or incompatible, disable volatile prices, schedules and numeric recommendations. Continue showing general advice and recorded stats. If redistribution is unavailable, ship original guides and a reproducible permitted local pack builder.

### Recommendation rules

**Draft.** Restrict by availability, selected role and explicit exclusions. Rank by baseline performance, matchup effects against known enemies, synergy with allies, lane fit, team needs and player preference. Use regularized estimates to shrink small samples toward a suitable baseline. For example, estimate a pair's win rate with `(wins + k × expectedRate) / (games + k)`. Estimate expected rate from the heroes' baseline strengths within the same cohort. Tune k on later games. Compare the result with the expected rate. Cap any one pair's influence and average across known picks to limit correlated evidence.

Normalize features to comparable ranges before applying editable weights. Omit unavailable features and rebalance remaining weights. If all weights are zero or evidence is missing, return an unranked pool with explanations. Keep favorites useful from game one. A fit score, if supported, ranks relative suitability within the available pool. It is never a win probability. Show known picks, sample size, source, patch and uncertainty. Do not claim statistical counter evidence from a guide alone.

**Personalization.** Start with declared comfort, role and goals. Offer an optional familiarity signal from completed local games in the chosen role. Cap its effect, discount older patches and never let one win or a losing streak dominate the ranking. Show a separate explanation such as “In your favorites” or “Played six times as support.” Let the player exclude a session, disable learned preferences or reset them by deleting the underlying history. Never penalize a new player for having no records.

**Live.** Combine the selected hero-role guide, known threats and current inventory. For each feasible route subtract owned ingredients once, handle duplicate components, recipes, upgrades, consumables, backpack and stash, then apply the user's reserve. Avoid repeat prompts after sales, transfers and dropped items. Show cheaper components when appropriate. Use conditional wording where an enemy build is unknown. Skill, talent and neutral recommendations obey current mechanics and player overrides. Prefer curated rules for exceptions. Late-game item win rates can reflect being ahead. Compare similar game times and states, and label observed popularity separately from recommendations.

**Review.** Compare like-for-like hero, role, mode, patch and minute windows. Start personal comparisons after five complete comparable previous games as a tunable display rule. Use medians and ranges and show the count. For scarce data, offer a goal instead. Never rank a support by carry farm standards. Optional scores require published role-specific weights, adequate observations and a breakdown. Suppress scores on partial games.

**Validation.** Split historical games chronologically with all players of a match in the same split. Simulate incomplete lineups without leaking later picks. Compare against role popularity and simple role win rates. For outcome models track calibration and Brier score on held-out games. For ranking track coverage, stability, invalid suggestions and blinded player preference. Treat win associations as observational. For item paths compare viability, cost correctness and expert review before any claims of effectiveness. Never market an uplift without appropriate evidence.

## Test and release matrix

| Layer | Required scenarios |
|---|---|
| Parser and session | Partial POST, malformed value, zero and missing gold, negative clock, inactive hero, reconnect, pause, time jump, spectator input, post-game gap, match ID change and two games without restarting. |
| Screen recognition | Draft before first GSI packet, hidden pick, hover, wrong team, swap, ability change, mismatched sources, manual pin, stale frame, focus loss, wrong window, denied permission and restart. Verify no frame data in storage, network or logs. |
| Network and privacy | Permission denied then granted, expired invite, re-pair, revoked credential, multicast blocked, wrong LAN, public network, sleep/resume, stale GSI with live socket, no internet, device deletion and disabled history. |
| Advice | Empty draft, all picks known, enemy removed, swapped hero, unsupported role, duplicate item recipe, new patch, depleted evidence, manual override, all modules muted and a purchase exactly at a threshold. |
| Pack job | Schema drift, missing or duplicate IDs, stale dates, provider downtime, sparse cohorts, data rights disabled, invalid signature, interrupted update and rollback. |
| End to end | Redacted fixtures and demo on Windows plus real iOS and Android devices. Repeat a complete match, including a PC restart, phone process termination, profile change and a phone absent until review. |
| Release | Build from a clean clone, test signed update and uninstall, verify accessibility, confirm data removal and check every capability against the current game build. |

Use Windows CI for capture and session tests, cross-platform CI for TypeScript and fixture replay, and native build checks before beta. Add automated UI coverage for the pairing, mute and reconnect paths first. Track the numerical targets in [the release plan](../PLAN.md).
