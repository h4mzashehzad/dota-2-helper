# Dota 2 Helper · implementation plan

27 December 2026 · Planning baseline · [Product brief](PRODUCT.md) · [Research and data tests](docs/research.md) · [Phone experience and feature list](docs/experience.md) · [Technical design](docs/engineering.md) · [Development skills](docs/skills.md)

**Build a Windows companion that quietly listens to Dota and a native Expo app that handles every match decision on the phone.** After a one-time setup, open the phone app on the same home network and play. The PC can be wired. A paired phone should work with the internet unplugged.

**Use two sources from the first playable release.** Follow [WiseDraft's published approach](https://wisedraft.online/). Game State Integration (GSI) supplies the player's hero, gold, inventory and game clock. Windows recognizes revealed hero portraits during the draft and the player's visible ability icons during play. The phone automatically updates its draft advice and shows which skill to level. All coaching stays on the phone.

Recognition runs locally after setup consent. The PC sends only structured observations to the phone and discards the images. When a portrait is unclear, leave the slot unknown and let the player correct it. If capture is disabled or unavailable, keep GSI and manual entry working. See [capture and conflict handling](docs/engineering.md#screen-recognition-and-gsi).

## Decisions

| Confirmed with the owner | Consequence |
|---|---|
| Android and iOS together, Windows background client, no overlay | Both phones are release criteria from the first prototype. Windows UI handles setup, health and privacy only. |
| Draft, live help, personal stats and post-game coaching all matter in the first playable version | Deliver one connected game across all four areas before expanding the depth of any one tool. |
| Use GSI and screen recognition together while minimizing account risk | Analyze only visible draft portraits and the player's own ability bar. Exclude opponent profiling, hidden information, client manipulation and automated input. No claim of Valve approval or zero ban risk. |
| Only games observed while running | Start personal history empty. No Steam login, past-match import, account crawling or personal data contribution to public models. |
| Free by default with optional paid data later | Local recommendations, free starter content and cached statistics. A hosted data job must be replaceable by a local build. |
| Full customization | A player can disable all advice, silence one reminder, choose heroes and roles, adjust prioritization, change a build and save profiles. |

**Proposed defaults** are Windows 11 x64, C# with .NET 10 LTS and WinUI 3, Expo with TypeScript and native development builds, one paired phone active at a time, English first, and standard public All Pick first. Validate actual mode IDs and ranked eligibility before including ranked play. Treat Turbo separately. Choose the license before opening contributions. MIT is the proposed code license, subject to dependency review. Artwork, data and trademarks need their own permissions.

## What a successful first game looks like

1. Install the signed PC app. It finds Dota, adds its own GSI configuration with consent, explains any launch option needed and verifies a heartbeat. Authorize Dota-window recognition and check its status. Enable automatic start at sign-in. Scan once from the phone and confirm the device on Windows.
2. Choose position and favorites on the phone. As portraits are revealed, watch recognized allies and enemies fill in automatically. See why the top three suggestions change. Tap only to correct a mistake or supply missing information.
3. On hero lock, see a short lane plan, starting purchases and a danger to watch for. When the feed confirms the player's hero, reconcile swaps. Keep an explicit user choice if the feed is ambiguous.
4. During play, the phone shows the suggested skill by name and recognized slot when leveling, progress toward a purchase and the next enabled timing. Actual purchases change the path. A game pause freezes timers. Dropping Wi-Fi suppresses stale tips.
5. At match end, get a timeline, one concrete improvement and a personal comparison if enough earlier captured games exist. Reopen it tomorrow without internet. Reconnect after a PC restart without repeating setup.

See the [feature matrix and worked example](docs/experience.md) for coverage of every WiseDraft feature, additions from five alternatives, and differences required for fair play.

## Delivery sequence

These estimates are planning ranges for one experienced full-time developer with a Windows PC, Mac build access and physical iOS and Android devices. They include routine tests. External approvals, artwork licensing, review turnaround and extensive hero-specific editorial work can extend the schedule. Re-estimate after phase 0.

| Phase | Effort | Deliverable and exit test |
|---|---:|---|
| 0 · Prove the assumptions | 2–3 weeks | Verify the player feed, screen recognition and LAN security on real hardware. Test usable public data by patch. Complete the release risk review below. Produce redacted fixtures and a written capability table. |
| 1 · Connect one game | 2–3 weeks | PC setup, start at sign-in, tray controls, secure pairing, reconnect, simulator, merged GSI and screen observations and automatic transition through a match. Both phones replay the same session with no account or internet. |
| 2 · First playable | 5–7 weeks | Ship automatic portrait and ability recognition on validated layouts. Connect all four coaching areas, five positions, basic profiles, reviewed starter guides, initial population stats, local history, mute and delete. Complete the first-game walkthrough on both platforms. **Cumulative estimate 9–13 weeks.** |
| 3 · Public beta | 4–6 weeks | Expand supported resolutions, guide and matchup coverage, signed stats updates, full settings, build alternatives, skill and talent paths, manual event reminders, accessibility and sustained field tests. Publish coverage by patch. |
| 4 · Stable release | 3–5 weeks | Resolve remaining parity items or publish explicit limitations, harden upgrades and uninstallation, finish distribution and contributor docs. Prove one patch rollover and rollback. **Cumulative estimate 16–24 weeks** if the gates pass. |
| Later experiments | Separate decisions | Turbo-specific packs, additional languages, practice drafts, richer reviews, opt-in paid data for better coverage. Require a measured benefit and a free fallback. |

### First playable scope

- **Draft** covers the complete known hero catalog, positions 1–5, personal pool, automatic ally/enemy portrait recognition, manual bans, exclusions, synergy and counter explanations. Show scores only where supported. Manual selection and clear unknowns are required.
- **Live** offers broad role defaults, a reviewed starter set of at least two hero-role guides per position, editable next item, affordability when observable, next skill with recognized ability slot when available, lane advice and configurable objective reminders. Outside guide coverage, show a role checklist and manual plan. Publish which combinations are covered.
- **Personal** includes own live stats, comparable prior recorded games, local history, role preferences and editable goals. Hide unsupported metrics.
- **Review** includes a minute timeline, key item timings, one evidence-backed next-game goal and a clear partial-session flag. For the first game, use a reviewed goal or qualified population benchmark.
- **Control** includes individual switches for every shipped suggestion, a quiet preset, layout priority, session mute, per-role settings, and no-history mode. Advanced profile editing comes in beta.

### Expanding beyond the starter set

Track guide coverage as a matrix of hero, position, mode and patch. Each cell records whether the app has a basic role fallback, a reviewed guide, a sufficient statistical sample or an outdated rule. Prioritize common combinations from qualified public samples and requests from contributors. Include every active hero in search even when its guide is pending. A reviewed guide needs a lane plan, purchase rationale, viable alternative, ability sequence, exceptions and a patch reference. A patch that changes one hero should invalidate only affected content when the impact is known.

Before calling a release feature-complete, publish a checklist against the [combined backlog](docs/experience.md). Identify automatic, manual and unsupported features separately. Report the share of active heroes with at least one current guide, the share of sampled hero-role picks covered and the share of recommendations that had to fall back. A usable stable release can precede full parity. Keep remaining gaps visible.

### Phase 0 work queue

**Implementation status, 27 December 2026.** The [Windows capture lab](README.md) implements an initial slice of 01, 02 and 02a. Visual lock detection now separates tentative and confirmed slots. A repeatable roster test covers multiple aspect ratios and ability layouts. See [live observations, synthetic results and remaining gates](docs/windows-phase0.md). The final classifier still needs independent live validation. The tray UI, mobile connection, public data job and release approvals remain open.

| Order | Work | Proof to keep | If it fails |
|---|---|---|---|
| 01 | Review [Valve's enforcement notice](https://www.dota2.com/newsentry/3677788723152833273) and [Steam Subscriber Agreement §4](https://store.steampowered.com/subscriber_agreement/). Inventory exactly what each suggestion reads and does. | Reviewed allowlist, excluded behaviors and dated policy notes. Seek clarification for ambiguous features before public release. | Withhold disputed functionality. Keep standalone reference tools and permitted post-game review. |
| 02 | Test current GSI onboarding in a controlled lobby first, then supported player modes after review. Include a swap, pause, disconnect and a second game. | Field-by-phase matrix, setup instructions and redacted examples. Record actual packet and resource costs. | Remove assumptions, use phone confirmation or hide the feature. If no live clock works, stop the live milestone and resolve it first. |
| 02a | Prototype local draft portrait and ability icon recognition. Verify window reacquisition after restarting Dota, a resolution change, Alt-Tab and loss of permission. | Per-layout accuracy, missed detections, time to phone, CPU/GPU cost and proof that no frames leave memory. | Restrict automatic recognition to validated layouts. Preserve GSI and manual correction. Track any missing recognition path as an incomplete milestone. |
| 03 | Pair a PC with each physical phone using an authenticated encrypted connection, then block internet access, restart Windows and change the PC's IP. | Measurements of reconnect and perceived delay, rejected unpaired access and a denied-permission recovery recording. | Fix native transport before polishing UI. Use direct QR address discovery when multicast fails. |
| 04 | Audit public data across seven days of time windows and validate rights for code, data, art and redistribution separately. | Coverage by mode, rank, hero and patch, daily quota cost, permissions ledger, and a sample pack with no player identifiers. | Launch with original guides and local comparisons. Keep distribution of unapproved data or art disabled. |
| 05 | Prototype a full match on both devices with a synthetic fixture, small phones, large text and one-handed use. | Players can add a hero, recognize the next suggestion and mute it without coaching. | Simplify the interaction before adding more tools. |

## Release criteria

Targets below are proposed acceptance tests, not measured results.

- **Pairing and reliability.** At least 9 of 10 first-time testers complete setup unaided within five minutes excluding install and Dota restart. Demonstrate 20 successive reconnects on each OS, no repeat pairing after sign-in and no PC window stealing focus.
- **Responsiveness.** On a healthy home LAN, p95 from receiving a GSI packet on Windows to painting it on the phone under 500 ms. Measure source delay separately. Restore a fresh session within five seconds of LAN reachability in 95% of attempts. No duplicate reminder, incorrect pause countdown or stale buy prompt in scripted failure tests.
- **Recognition.** On held-out examples for each supported layout, target at least 99% correct accepted matches and 95% coverage of identifiable icons, measured separately for draft picks and ability slots. Target p95 under two seconds from a stable revealed pick to the phone update. Require zero automatic picks from hidden slots or hover previews in the test suite.
- **Performance.** Profile a full hour on modest hardware, including Windows CPU/memory, frame times for baseline, GSI alone and GSI plus recognition, phone battery drain and heat. Target under 1% average total PC CPU for the helper during play. Investigate any repeatable game frame-time regression over 3%.
- **Advice quality.** Every suggestion can show its input, patch, rationale and suppression control. Zero impossible purchases or unavailable picks in the fixture suite. Test all roles, partial drafts and unsupported patches. Require players to identify the top action within two seconds at normal desk distance in at least 9 of 10 representative trials.
- **Privacy and safety.** Audit traffic with updates disabled. No WAN dependency for paired play, unpaired reads, saved or transmitted frames, capture of other windows, player identifiers in diagnostics or accidental history imports. Exercise data deletion and revocation. Recheck policy and provider terms before every release.
- **Field readiness.** Before public beta, complete at least 30 consenting test sessions across both phone platforms, all positions and multiple network configurations, including recovery from phone sleep. Record failures by game build and device. A sample of this size tests reliability, not win-rate improvement or account safety.

## Open-source operations and costs

Use one repository. Before accepting contributions, publish a clear license, README with data-flow diagram, SECURITY.md, privacy notice, contributing guide, fixture policy, issue templates and third-party notices. Include a no-Dota demo for contributors and store reviewers. Separate guide changes from app releases. Require a patch reference and second review for gameplay rules. No community-submitted scripts in content packs.

Build signed Windows releases with checksums, clear update notes and rollback. Budget separately for [Windows signing](https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options), Apple hardware or hosted iOS builds, release hosting and optional data. The [Apple Developer Program](https://developer.apple.com/programs/) lists US$99 annually and [Google Play Console](https://support.google.com/googleplay/android-developer/answer/6112435) lists US$25 once, subject to eligibility, local terms and changes. Free use can coexist with real maintainer costs. Start with a small signed static pack when distribution is allowed. Measure bandwidth as active installations × updates × compressed bytes, and add paid infrastructure only when justified.

Use [the development skills guide](docs/skills.md) at each phase. The first implementation milestone is a redacted GSI fixture and a local portrait and ability recognition test driving a real phone, with secure pairing and a clock that survives a pause. No model training or full hero art import is needed for that milestone.
