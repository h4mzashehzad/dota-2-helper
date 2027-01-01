# Playing with the companion

[Plan](../PLAN.md) · [Research](research.md) · [Technical design](engineering.md)

## Design brief for development

Use **Operate** mode for setup, drafting, live play and settings. Use **Read** mode for the report and guide details. A player with one hand on a mouse and the other on a keyboard should be able to use a phone on a stand. Design the no-touch path first. Live play must be useful even with all sound off.

The first design exercise is a real-sized phone at desk distance showing the same moment in three states — a purchase in progress, an upcoming objective and a connection interruption. Test landscape on a stand and portrait on a small phone. Decide the visual identity after this trial using `impeccable`. The following layout and behavior are proposals.

### First run and ordinary use

| Moment | Windows | Phone |
|---|---|---|
| First launch | One setup window with Dota path, GSI test, Dota-window recognition consent and status, network scope, start at sign-in and a pairing QR. State what will change and how to undo it. | Offer **Pair PC** and **Try a sample match**. Ask for camera and LAN access when needed. Offer a camera-free pairing path. |
| Paired | Confirm the phone once. Show tray status and controls for pause, devices, test, startup, diagnostics and exit. | Show PC name and last contact. Choose role, favorite heroes, coaching intensity and history preference. All skippable. |
| Waiting for Dota | Stay in the tray. No game window, alerts or overlay. | Show connected and waiting separately. Offer draft preparation, a saved profile or previous report. |
| Match | Combine GSI and recognized icons in the background. Discard frames immediately. Store structured history only when enabled. | Move the Match tab from draft to lane plan to live play. Never navigate away from something the player is actively editing. |
| Finished | Finish the local record even if the phone disconnected. | Offer the report immediately or when the phone reconnects. Mark missing intervals. Keep a manual draft separate from the next game. |

Use three main destinations — **Match**, **History** and **Settings**. Place guide search and build editing within Match. A compact persistent control opens the current profile, session mute and visibility settings. Keep connection and data freshness visible even if every suggestion is off.

## Combined feature backlog

Each row is a decision about what to ship. **First** is the first playable release, **Beta** expands coverage, **Stable** requires proven inputs, and **Later** is optional. The [comparison](research.md) identifies the reference products. Matching a feature means helping with the same decision on the phone. No desktop overlay is planned.

| Capability and reference | Phone behavior | Delivery and dependency |
|---|---|---|
| Mode, side, position and hero swaps · WiseDraft | Confirm or change detected hero, choose position 1–5, select mode if unknown and correct a swap. | First. Separate Turbo schedules later. |
| Automatic picks · WiseDraft | Fill revealed allies and enemies from recognized portraits. Show unknown slots and let the player correct or clear a result. Keep a correction through reconnect. | First. Detection runs on the PC after consent. Manual entry remains available. |
| My heroes, bans and locks · WiseDraft | Favorite, avoid or hide heroes by role. Remove known unavailable choices. Undo any mistaken entry. Show how many picks are known. | First. Respect unknown slots. |
| Ranked suggestions · WiseDraft, DotaPlus | Three prominent picks and a searchable full roster by role. Show a 0–10 fit scale only with adequate evidence, alongside reasons, limitations and sample size. | First with qualitative confidence. Beta adds validated numeric scores. |
| Synergy and counters · DotaPlus, Dota Plus | Highlight one team need, one threat and a reason a familiar choice might be better. Let the user test a hypothetical pick without committing it. | First for reasons. Beta for what-if comparison and editable lane assignments. |
| Draft breakdown · WiseDraft | On lock, turn the draft into a starting shopping list, lane objective, matchup caution and optional item swaps. | First for covered guides. Use role advice otherwise. |
| Per-enemy playbook · WiseDraft, Dota Coach | Select a known opponent to see a short tactic, counter option and conditions where it fails. Surface a usage tip after a relevant purchase. | First for priority matchups. Beta expands reviewed content. |
| Flexible item paths · WiseDraft, Valve Dota Plus, Dotabuff | Starting items, boots where appropriate, components and up to six final inventory targets. Replace, skip, pin, undo or switch to a second route. Respect unusual inventories. | First editable path. Beta alternatives and automatic recalculation after deviations. |
| Buy prompts · WiseDraft, Dotabuff | Show next purchase, gold gap, near threshold and affordable state. Accept a reserve and a personal target time. Avoid instructions to buy if shop access is unknown. | First with reliable prices, gold and inventory. Beta for reserve logic and timing comparisons. |
| Ability and talent advice · WiseDraft | Name the suggested ability and show its icon and recognized bar position on the phone. Recalculate after a different choice. Show a two-branch talent view with tradeoffs. | First guide step and slot recognition. Beta live skill points and talent tree when observable. |
| Neutral items and enchantments · WiseDraft | Rank only choices the player confirms or the feed reliably supplies for this tier. Explain the recommendation. | Beta or Stable after validating current mechanics. Hide retired systems. |
| Scheduled reminders · WiseDraft, Dota Coach, Dotabuff | Select patch-valid rune, lotus, stack, pull, ward-check, wave and other objective timings. Provide separate support defaults. | First for a verified subset. Beta for the complete reviewed schedule. A ward check is a prompt, never an inferred enemy ward. |
| Event timers · Dota Coach | Allow a manual Roshan or Aegis mark, correction and undo. Show an estimated window where timing is variable. | Beta after policy review. Never reveal an unobserved event or infer an enemy cooldown. |
| Text, sound, speech and haptics · WiseDraft, Dota Coach | Choose quiet visual cues or independent opt-in device audio, speech and vibration. Set volume and lead time per category. | First visual and mute. Beta additional channels, tested with audio routing and system silence settings. |
| Personal performance · Dota Coach | Own K/D/A, last hits, denies, gold and pace against a personal target, where observable. Optional comparison at the same game minute. | First. Avoid inferred net worth or GPM from wallet balance. |
| Post-game report · WiseDraft | Minute-by-minute farm, deaths, gold observations and completion times with a key turning point and one next-game exercise. | First. Add qualified population percentiles and a transparent optional 0–100 score in Beta. |
| Position heatmap · WiseDraft | Own movement only, adjustable time range, visible gaps and explicit opt-in. | Stable only if reliable own coordinates and a permitted map exist. Otherwise show a time chart and omit spatial claims. |
| Improvement across sessions · additional | Filter recorded games by hero, role, patch and mode. Track personally chosen goals and review previous suggestions. | First history and one goal. Beta trends, export and comparison controls. |
| Practice and portability · additional | Replay a sample game without a PC, edit presets safely, export settings separately from history and rehearse hypothetical drafts. | First sample. Beta settings transfer. Later full draft sandbox. |

Do not include opponent dossiers, remote control, enemy-only data, auto-chat, a wagering feature, exact win probabilities or a cloud conversation that consumes live match data. A local **Why?** view should answer the common coaching question without a remote model.

### Five roles, five different defaults

These examples describe priorities for the starter guides. The player picks the role. A hero choice alone cannot determine it.

| Position | Draft question | First live priority | Review example |
|---|---|---|---|
| 1 · Carry | Who can give me a safe lane and time to farm? | Next farming or defensive item, with the player's preferred timing | Last-hit pace before the first major item |
| 2 · Mid | Which known lane opponent should I prepare for? | Lane plan and an enabled rune reminder | Level and item timings at the same minute |
| 3 · Offlane | Does the lineup need initiation or durability? | First teamfight item or a player-selected alternative | Time to the chosen utility item |
| 4 · Soft support | Can our lane pressure the enemy safely? | Pull or stack preparation and a rotation checklist | Progress toward a chosen support item |
| 5 · Hard support | Do we have protection for our cores? | Lane protection advice, ward checks and a support spending reserve | Timing of the first save or positioning item |

Keep these as editable starting points. A reminder about a rotation is a prompt to consider it. The app cannot know that another lane is safe. Never use a reminder firing as evidence that an objective was taken.

## A match on the phone

**Draft.** The player chooses position 5, favorites three heroes and sees the first revealed enemy appear automatically. The screen shows three choices, the enemy that influenced them and the team's known gaps. Tapping a result opens evidence. Selecting a hero in the app only changes the plan. To correct an error, tap the slot and choose a replacement. A single persistent entry control switches between allies, enemies and bans. Support aliases, recent heroes, favorites, alphabetical search and one-step undo. Test entry of a known hero in under three seconds. If no opponents are known, label the recommendations “Based on your role and hero pool.”

**Live.** Keep the top decision in the same place as the match changes. Example with illustrative values only, shown as a hierarchy sketch.

```text
MATCH                            14:32   ● Live
Position 5                         3 enemies known

NEXT PURCHASE
Force Staff
320 gold remaining                       Why?

Your team needs a way to disengage.
                                Change   Hold

UP NEXT
Stack reminder                          0:18

Last hits  24       Assists  6       Mute match
```

If a player changes the intended item, explain which competing need will be deferred. If the player buys something else, preserve explicitly locked choices. If inventory is uncertain, say “Check your plan” and suppress the gold gap. During a pause the clock stops. When the connection goes stale, replace timed cues with “Connection lost · Last update 14:32” and the retry action. Keep the written guide accessible.

**Review.** Start with one actionable, measurable observation. Example using fictional data — “Your first utility item arrived at 16:40. Your median in six comparable games was 14:55.” Show the underlying games and why they qualify. Offer a next-game timing goal. Avoid suggesting the delay caused a loss. With no prior games, show the timeline and the option to save a baseline. Incomplete games stay out of comparison statistics by default.

## Control over every recommendation

| User question | Control and behavior |
|---|---|
| What can appear? | Switch each tool and individual advice family on or off. Hide the score, public comparisons or all suggestions while keeping raw stats. Allow an empty layout and easy reset. |
| What deserves attention? | Pin, hide, reorder and resize supported sections. Select compact, standard or large glance mode. Adjust comfort, meta, lane, synergy and counter importance. Preview the effect with sample data. |
| When should it interrupt me? | Choose phases, lead times, repeat limits, quiet windows and cooldowns. Snooze one event, mute a family, mute the current match or change the default. No burst of missed reminders on reconnect. |
| How should it alert me? | Select visual, vibration, speech or sound independently, including none. Respect device permissions, Do Not Disturb and accessibility settings. Test without starting Dota. |
| What is Windows reading? | Show GSI and screen recognition status separately. Let the player pause recognition from the phone or tray. Offer separate draft and ability recognition switches. Require PC consent before first use. Explain that images stay in memory on the PC. |
| What does it remember? | Control recording, retention, comparisons, private sessions, export and deletion. Keep preferences separate. Allow a local profile on a shared PC. |
| How are conflicts settled? | Safety, missing inputs and privacy restrictions always win. Then apply session overrides, hero-plus-role, role, global and defaults in that order. A session mute always silences every alert channel. Show inherited settings and allow reset at each level. |

Offer **Quiet**, **Core**, **Support** and **Custom** starting profiles. Presets seed settings and never silently overwrite later edits. Keep voice off initially. Default to one primary action and one timing. Prioritize an imminent enabled reminder over a routine build tip, suppress duplicates and avoid reshuffling during interaction. Provide a single gesture or visible button to undo any recommendation override.

## Visual and accessibility criteria

- Use stable text and icon positions, aligned tabular numbers and recognizable, licensed portraits with text labels. Reserve saturated color for action and state. Test a dim desk theme and a bright-room theme. Never encode a team, confidence or connection state by color alone.
- Preserve iOS system typography, Dynamic Type, native sheets, edge-back and safe areas. Respect Android Material sizing, font scaling, predictive Back and system bars. Target 44 pt on iOS and 48 dp on Android. Test at 200% text size with VoiceOver and TalkBack. Announce meaningful changes once, never every clock tick.
- Test at desk distance with sound off, minimal brightness, missing art, long localized labels, reduced motion, contrast changes, slow hardware and both orientations. On larger screens make room for evidence alongside the decision. Respect rotation lock.
- Use native Windows setup controls with keyboard navigation, Narrator labels, high contrast and scaling through 200%. Make the recovery step specific, such as “Waiting for Dota to restart” or “Phone is on a guest network.” Only diagnose causes that can be verified. Otherwise show possible fixes.
- During implementation, use `impeccable` to compare directions and then document the chosen typography, spacing, color, icon, motion and state rules in DESIGN.md. Review actual device captures for every phase before polishing secondary screens.
