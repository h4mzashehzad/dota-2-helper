# Phase 0 · Windows capture report

27 December 2026 · [Run the prototype](../README.md) · [Remaining work](../PLAN.md#phase-0-work-queue)

**Result.** The Windows console prototype received real Dota player GSI and recognized ability icons in the same running session. The portrait matcher also identified repeatable candidates from a second live draft. Full-game coverage and recognition accuracy remain unproven.

## Test conditions

- Windows 11 x64, build 26300, .NET SDK 10.0.405, Dota client build 7052, 1920×1080 capture. The player operated private practice games. Steam received the launch flag for this launch. The helper installed its own config and left the other three integrations untouched.
- GSI used authenticated HTTP on IPv4 loopback port 47321 with a 1 s heartbeat and 0.2 s throttle. Windows Graphics Capture targeted the verified foreground Dota executable. The test ran without an overlay.
- [ValveResourceFormat](https://github.com/ValveResourceFormat/ValveResourceFormat) decoded installed hero and ability art from the local game package. The catalog loaded 128 distinct hero IDs and 256 portrait variants. This established local technical access only. No game art or screenshots are part of the repository.
- Only reduced observations are reported below. Temporary console logs were deleted after aggregation. No PC screen images were written to disk or sent to another device.

## Observed fields and limits

| Moment | Evidence from practice | Interpretation |
|---|---|---|
| Draft | Player team, phase, changing negative clock and gold. Hero ID was initially absent. | Start visual draft checks when the feed confirms a playing user and team. No automatic pre-GSI draft mode yet. |
| Strategy | Own hero ID appeared, level was still absent, GSI continued. | A hero lock and a level-up are distinct events. |
| Pregame | Local hero 67, level, ability names and levels, gold, negative game clock and a teleport slot. | Rely on GSI for these facts. A visible icon alone cannot determine a learned level. |
| In game | Clock crossed zero, gold changed, ability levels changed and the PC returned matched ability slots alongside GSI. | Clock and learned levels remain GSI observations. The ability bar establishes the visual order. |
| Leaving player mode | Feed returned to a waiting state. | Capture suspended. Unknown transitions may split the session or clear provisional picks. Test actual post-game and disconnect paths separately. |

The test did not establish that Dota supplies every pick, ban or player position. The helper configuration requests no observer or all-player data.

## Live calibration

**Ability bar.** The initial guessed positions missed the icons. A grayscale comparison at calibrated positions found Shadow Step in slot 2. The other icons required cosmetic variants. After adding variant matching, the merged listener reported all five Spectre icons in 22 one-second snapshots. These were repeated observations of the same HUD, not 22 independent examples. The following values are from a representative snapshot.

| Visible slot | Match | Correlation |
|---:|---|---:|
| 1 | Spectral Dagger | 0.943 |
| 2 | Shadow Step | 0.841 |
| 3 | Dispersion | 0.877 |
| 4 | Reality | 0.967 |
| 5 | Haunt | 0.877 |

**Draft.** The first layout assumed taller selection cards and matched nothing. In the second draft a calibration probe using the same matcher found the same nine hero IDs in two 1080p frames. From left to right the left strip yielded 67, 94, 69, 27, 30 and the right strip yielded unknown, 47, 26, 9, 71. The player feed independently confirmed hero 67. Other identities and lock status were not independently labeled. Nine detections cannot be interpreted as 90% recall. The corrected rectangles are now in [layout.json](../apps/windows/layout.json). A full live draft-to-game run on the final build is still needed.

## Hover and lock calibration

The player previewed **Luna**, switched to **Slark**, then locked **Slark** in private practice. The initial fixed search missed the local player's slot in this sequence, including the final pick. A wider diagnostic search on the repeat run identified both preview identities and the locked portrait. GSI independently reported hero 93 after the lock. The measurements below are from the leftmost 1080p slot. No images were retained.

| Live observation | Best rectangle, in pixels | Mean intensity | Contrast | Color variation |
|---|---|---:|---:|---:|
| Luna preview | x 210, y 0, 118 × 66 | 80 | 13.0 | 0.002 typical |
| Slark preview | x 210, y 0, 118 × 66 | 74 | 12.9 | 0.002 |
| Slark lock | x 208, y 6, 118 × 66 | 93 | 48.1 | 0.132 |

The controls in the installed draft interface move a tentative portrait up, desaturate it and apply a tint. Mean brightness alone was unreliable. The revised matcher compares a normalized 10×10 grayscale pattern for identity, then uses vertical position, contrast, brightness and spatial variation of color ratios for state. It requires 0.82 correlation, a 0.08 lead over another identity and two consecutive observations of the same appearance in the same slot. A nearly tied raised crop blocks confirmation. Duplicate identities and conflicting signals are withheld. A long preview never qualifies by duration. Unconfirmed observations expire on phase or layout changes.

The updated profile also uses measured locations for Pounce and Saltwater Shiv on Slark's four-slot bar. The live diagnostic located these middle icons, but the original normal listener could not resolve the row. The new version uses the number of distinct mapped GSI abilities as a tiebreaker when multiple icons match. Unresolved assignments stay empty. It bridges a short gap between showcase and pregame only if a nonzero match ID, team and own hero agree. The final changes were verified using measured values and reconstructed test cases. A new live end-to-end run is outstanding.

## Repeatable checks

Run `.\helper.ps1 self-test` without a game and `.\helper.ps1 catalog` with the game installed. They cover authenticated HTTP requests, rejection of malformed and oversized bodies, redaction, configuration ownership, negative and paused clocks, ambiguous and repeated matches, stale state, disabled sources, spectator suppression, generation changes, resolution changes, and local art rendered onto synthetic 1080p and 1440p canvases in memory. Synthetic placement checks validate the matching pipeline. They cannot measure live HUD alignment at 1440p.

### Installed roster matrix

Run `.\helper.ps1 matrix` on the Windows PC with Dota installed. This generates test images in memory from local art. It also tests the observed tone values separately and places the local Luna and Slark portraits at the independently measured positions. Each hover is held for ten simulated seconds before the next change.

**Draft.** Build 7052 supplied 128 base heroes and 50 alternate wide portraits. For each identity or appearance, the test rendered a locked portrait, a raised tinted preview and a raised full-color transition. The 12 window sizes were 1024×768, 1280×720, 1280×1024, 1366×768, 1440×900, 1920×1080, 1920×1200, 2560×1080, 2560×1440, 3440×1440, 3840×2160 and 5120×1440. Results were 2,136/2,136 full-color picks, 2,136/2,136 tentative previews, zero wrong identities and zero false locks across the previews and transitions.

**Abilities.** The test rendered 801 readable ability references per configuration in groups of up to six. The first run of each group supplies the corresponding names as simulated GSI input. The stress run supplies the whole hero catalog, including mutually exclusive and visually identical skills. The test includes every installed hero with a compatible icon. It does not imply that all synthetic groupings can occur in play.

| Window | HUD scale | Correct slots with active names | Unresolved |
|---|---:|---:|---:|
| 1280×720 | 80% | 759 / 801 | 42 |
| 1440×900 | 85% | 753 / 801 | 48 |
| 1920×1080 | 100% | 776 / 801 | 25 |
| 2560×1440 | 90% | 776 / 801 | 25 |
| 3440×1440 | 110% | 777 / 801 | 24 |

Overall, 3,841/4,005 slots (95.9%) matched with active names and 3,679/4,005 (91.9%) matched under full-catalog stress. There were no incorrect assignments in either run. Both smaller configurations fell short of 95% coverage. A correct abstention still counts as missing coverage. Cast and cancel variants, blank placeholder icons and sparse rows are particular limitations.

**Interpretation.** The generated matrix shares reference artwork and geometry with the recognizer. It tests scaling, selection, state transitions and matching logic. It does not establish precision or recall on independent live screens. The separate practice regression uses fixed measured coordinates, independent of the geometry generator. No live testing has established broad coverage across dimensions, spectator contexts, alternate skins, HDR, letterboxing or UI changes.

## Remaining gates

1. Validate the updated hover classifier with fresh human-labeled games, including bans, rapid swaps, missing GSI during draft, team orientation and reconnects. No draft advice should depend on an unconfirmed candidate.
2. Validate four- and six-slot abilities, alternate HUD settings, other cosmetic variants, additional heroes and resolutions. Collect per-layout precision, coverage, delay and abstentions using consented human labels. Never log a raw frame.
3. Measure CPU, GPU, memory, latency and game frame time against the three baselines in the plan. The current implementation copies the game window into memory before reading the allowed regions. Check the cost on modest hardware and reduce readback if needed.
4. Verify actual pause, loss of focus, permission denial, restart, reconnect and game-end behavior on real hardware. Repeat a full controlled match after changes. No ranked, public or tournament approval has been established.
5. Review the permitted use of local art, distribution rights, [Valve's policy statement](https://www.dota2.com/newsentry/3677788723152833273) and [Steam terms](https://store.steampowered.com/subscriber_agreement/) before any wider rollout. There is no automated input, player scouting, injection, game-memory reading or game traffic interception.
6. The phone link, encrypted pairing, mobile walkthrough, sustained public-data audit and Windows tray UI have not been implemented in this slice.
