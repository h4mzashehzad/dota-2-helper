# Research and data feasibility

[Plan](../PLAN.md) · [Feature matrix](experience.md) · [Engineering](engineering.md)

Research snapshot, 27 December 2026. Competitor descriptions below come from their published pages. No competitor binaries were installed, and marketing claims about accuracy or enforcement have not been independently verified. API observations are direct, unauthenticated, read-only checks.

## Competitive landscape

| Product | Relevant evidence | Decision for this project |
|---|---|---|
| [WiseDraft](https://wisedraft.online/) | Rates candidates by position, prioritizes a personal pool, revises item plans, cues level-ups and purchases, suggests neutral choices, provides voice reminders and analyzes the finished game. It also describes portrait and ability recognition on screen. | Use as the feature checklist. Replace on-screen highlights with phone cues. Recognize revealed draft portraits and the player’s own ability icons locally. The capture API and matching method are not publicly specified on the page. |
| [Dota Coach](https://dotacoach.gg/en/app/features) | Combines hero-specific coaching with counter-items, timers for objectives, and peer and personal performance comparisons. | Add per-enemy advice, role reminders, explicit user-marked events and prior-game baselines. Omit game chat and inputs. |
| [DotaPlus on Overwolf](https://www.overwolf.com/app/overwolf-dotaplus) | Highlights draft synergy, counters, lane fit and scouting. This is a third-party app distinct from Valve's subscription. | Explain why a pick fits allies and lane opponents. Exclude tracking individuals and pre-match account scouting. |
| [Valve Dota Plus](https://www.dota2.com/plus) | Suggests picks, multiple shopping sequences and ability order based on lineup and player choices. | Honor build deviations. Use a chosen role and player-edited plan instead of treating the most frequent path as mandatory. |
| [Dotabuff App launch article](https://www.dotabuff.com/blog/2022-04-12-dotabuff-app-update-inside-your-game) | Describes second-screen tools, selectable assistants, skip and rebuild controls, gold progress, timing and skills. This is a 2022 design reference. | Make every tool optional and let the user change a recommendation in place. The article does not establish current availability or API access. |
| [Batru](https://batru.gg/dota2/app) | Advertises a browser-based phone view tied to sign-in, counter-items, voice coaching and live win estimates. | The phone itself is an existing idea. Differentiate with local pairing, native accessibility, no compulsory account, offline use and transparent suggestions. Avoid uncalibrated win predictions. |
| [NineOuttaTen](https://nineouttaten.io/) | Describes a desktop link, a mobile companion, remote controls and a draft assistant. | Borrow the continuity between the PC and phone. Exclude remote game control. |

The central usability test is whether a player who never touches the phone after picking still gets value. Allow deeper exploration before the horn and after the match.

## What can be observed

[Valve's GSI launch-option notice](https://www.dota2.com/newsentry/4491783379124370818) documents a launch flag and potential performance cost. [Dota2GSI](https://github.com/antonpup/Dota2GSI) and [xzion's integration notes](https://github.com/xzion/dota2-gsi) describe the configuration file, local HTTP updates and player/spectator distinction. These are implementation references. A library's list of fields is insufficient evidence that a player receives them. A [recent empty-draft report](https://www.reddit.com/r/DotA2/comments/1rm9bm4/) reinforces the need for a live test.

| Input | Working assumption to verify | Behavior if absent |
|---|---|---|
| Phase, clock, pause, session identifier, mode | Candidate GSI fields. Measure cadence and semantics across pregame, disconnect and game end. | Ask for mode when needed. Disable precise timers without a reliable clock. Keep standalone tools available. |
| Own hero, level, gold, inventory, abilities, kills, deaths, assists, last hits, denies | Check each field individually and distinguish missing, zero and unchanged. Confirm equipment, stash and item-combination semantics. | Offer a guide, manual progression or hide a metric. Avoid inferred purchases from missing slots. |
| Revealed draft portraits | Use screen recognition to identify visible locked heroes and team slots. Reconcile with verified GSI observations. | Leave uncertain slots unknown. Offer correction, manual bans, role selection and lane assignment. Never use an observer feed for a player session. |
| Player's ability bar | Recognize visible ability icons and slot positions. Use GSI for skill progression where available. | Show the guide by ability name without a slot or inferred point prompt. |
| Objective events, neutral options, talent choices, buyback cost, own coordinates | Mode- and build-specific. Use only reviewed observations. | Use a player mark, selectable options, reserve slider or no feature. No invented heatmap. |
| Enemy cooldowns, private profiles, unrevealed choices, hidden locations | Outside the allowed input set. | Do not acquire, derive or display. |

[Valve's anti-cheat statement](https://www.dota2.com/newsentry/3677788723152833273) addresses information ordinarily hidden from players. [Steam's agreement, section 4](https://store.steampowered.com/subscriber_agreement/), also addresses unfair advantages, tampering and automation. Using a phone, GSI or visible-screen recognition does not establish Valve endorsement. Allow transient Dota-window processing only for the two icon regions. Exclude text OCR, saved screenshots, full-display capture, injection, process memory, packet inspection, client hooks, automated accepts, chat, purchases, casts and key presses. Revisit only on new authoritative guidance. Review rules separately for tournaments and exclude them from supported play by default.

## Data options

| Source | Appropriate use | Limits and decision |
|---|---|---|
| Dota player GSI | Current local session, supported fields only | Primary source for clock and player state. No third-party lookup of the current game. |
| Dota game window | Automatic recognition of visible draft portraits and the player's ability icons | Local processing only. Keep screen pixels off the network. WiseDraft's description establishes feature scope, not approval from Valve. |
| [OpenDota documentation](https://docs.opendota.com/) and [implementation](https://github.com/odota/core/blob/master/svc/api/spec.ts) | Sampled lineups and outcomes, hero metadata, parsed examples with item, skill and lane signals | Preferred free research starting point. Enforce quality checks, API limits and permitted reuse. Exact checks below. |
| [STRATZ GraphQL](https://stratz.com/api) | Evaluate aggregated hero matchups and higher-detail item and position data if OpenDota coverage is weak | [Token requirements](https://github.com/STRATZ-Esports/knowledge-base/issues/31) and [rate limits](https://github.com/STRATZ-Esports/knowledge-base/issues/37) vary. Historical guidance mentions attribution and referral requirements. Verify current schema, authentication, costs and redistribution in writing before adoption. No token tested. |
| [Dota2ProTracker](https://dota2protracker.com/meta) and [pro analysis](https://dota2protracker.com/pro) | Compare lane trends and high-MMR or professional builds during editorial review | Valuable expert reference. Elite samples can mislead in average pubs. Could not verify a supported public feed with reusable distribution rights. Pursue permission or a partnership if needed. |
| [Dotabuff](https://www.dotabuff.com/pages/about) and [FAQ](https://www.dotabuff.com/pages/faq) | Reference for matchup, guide and historical-stat presentation | Could not verify a documented integration and redistribution agreement for this use. No scraping, copying guides or reliance on internal endpoints. A subscription is not a data license. |
| [Steam Web API](https://partner.steamgames.com/doc/webapi_overview) | Evaluate permitted match history and detail access for an aggregate data job if needed | Check actual endpoint access and [Steam Web API terms](https://steamcommunity.com/dev/apiterms) first, including key handling, disclosure, end-user data and call limits. Avoid any dependency on a personal Steam account. |
| [OpenDota dotaconstants](https://github.com/odota/dotaconstants), [Valve patch notes](https://www.dota2.com/patches/7.42) and original community guides | IDs, aliases, item recipes, ability mapping, patch checks and reviewed situational advice | Pin a revision. Validate actual client behavior. Major patch dates may miss letter patches. Track each gameplay rule and subpatch separately. |

## Direct OpenDota checks

The following calls returned HTTP 200 during testing. The first anonymous response reported 2,999 remaining that day and 59 that minute. This is an observed allowance for that request. Read headers on every run and verify [the current provider plan](https://www.opendota.com/api-keys) before deployment.

| Check | Observed result | Why it matters |
|---|---|---|
| [Public samples](https://api.opendota.com/api/publicMatches) | Up to 100 rows with team arrays, result, mode, lobby, average rank tier, number of ranked players, start time and duration | No purchase path or explicit position. Reject incomplete teams and treat match rank as approximate. |
| [Parsed IDs](https://api.opendota.com/api/parsedMatches) then [match details schema](https://docs.opendota.com/) | One inspected ten-player game had minute stats, purchase logs, ability progressions and lane roles for ten players, but rank tier for only four. A separate six-game check found five Turbo and one ranked All Draft game. | Parsed coverage is selective. Lane role alone cannot separate positions 1 and 5. Avoid pooling Turbo with standard play. Strip player identifiers immediately. |
| [Hero matchups example](https://api.opendota.com/api/heroes/1/matchups) | 127 rows with hero, games, wins and an advantage field. The [checked query](https://github.com/odota/core/blob/master/svc/api/spec.ts#L1841-L1888) uses a rolling 365-day cutoff and a Wilson calculation. | Do not market this as patch-specific counter strength or treat advantage as a causal effect. Compute statistics from filtered matches. |
| [Live list](https://api.opendota.com/api/live) | 100 entries including delay and spectator-related fields. The [source](https://github.com/odota/core/blob/master/svc/api/spec.ts#L2425-L2440) describes top live games. | Offers no guarantee of finding a particular player's pub. Exclude this endpoint from in-match coaching. |
| [Hero stats](https://api.opendota.com/api/heroStats), [heroes](https://api.opendota.com/api/constants/heroes), [items](https://api.opendota.com/api/constants/items) | 128 hero entries and 522 item records with image paths in the catalogs. Two sample PNG paths responded to HEAD requests. | Item records include non-shop and legacy entries. A resolvable image URL does not grant permission to ship it. |
| [Patch index](https://api.opendota.com/api/constants/patch) | 62 entries with the latest named 7.42 at check time. | Resolve rules against the actual build. Never hard-code the last catalog entry as the active ruleset. |

### Sampling experiment

On 27 December around 08:24 UTC, fetched ten consecutive pages starting at the newest results and continuing with `less_than_match_id` set to the last ID of the preceding page. All 1,000 IDs were unique, spanning 9172268911 through 9172239971. Of these, 976 were [event mode 19](https://api.opendota.com/api/constants/game_mode), only nine had two complete teams of unique positive hero IDs, and **three** passed the whole filter.

The preliminary filter used mode 1 or 22, [lobby 0 or 7](https://api.opendota.com/api/constants/lobby_type), positive duration, two teams of five and ten distinct positive hero IDs. It does not establish a fully valid match, patch or outcome. Verify mode/lobby combinations before production.

| Additional independent 100-row probes | Passing rows, in order |
|---|---|
| Upper ID bounds 9172200000, 9172100000, 9172000000, 9171800000, 9171000000, 9170000000 | 16, 24, 23, 26, 28, 30 |
| Upper ID bounds 9160000000, 9150000000, 9140000000 | 21, 24, 15 |
| Newest pages with minimum rank 70, rank 50–69, maximum rank 49 | 0, 0, 0 |

Reproduce an older page with [this read-only query](https://api.opendota.com/api/publicMatches?less_than_match_id=9172100000). Results can change as the provider fills in matches. The checks describe a short observation window, not a population estimate. Completion time, events and ingestion lag may all skew the newest rows. Do not assume constant time per match ID.

**Operational decision.** Sample across settled time windows and revisit recent windows later. Measure the proportion of acceptable rows, replay availability, rank coverage, delay and duplicates over a week. Compare 1-hour, 6-hour and 24-hour delays before choosing a watermark. Generate a daily pack at first. Use more frequent updates only if the data improves enough to change advice. Keep role-specific purchase and skill guidance editorial until there are sufficient parsed matches. Do not promise a complete real-time public feed.

## Art and content rights

Build a versioned manifest covering all active heroes, purchasable items, neutral choices, abilities and talents. Include entity type, stable ID, aliases, patch, source, permitted use, attribution, hash, size and fallback text. Validate renamed entities, recipes, removed heroes/items and missing translations. Check visual coverage against a current playable roster rather than a raw record count.

The [dotaconstants code license](https://github.com/odota/dotaconstants/blob/master/LICENSE) is MIT. Review [Valve's terms](https://www.valvesoftware.com/en/legal), applicable asset permissions and [App Store intellectual property requirements](https://developer.apple.com/app-store/review/guidelines/#intellectual-property) separately. Confirm permission for downloading, caching, resizing, redistribution and store screenshots. Avoid a Valve logo as the product icon. Use original branding and an independent-project notice.

For approved assets, generate appropriately sized thumbnails, cache locally by content hash and test offline cold starts. Supply a complete text and original-symbol fallback. Do not commit an unlicensed archive, hotlink on every render or substitute a CDN URL for a license. Maintain an asset and data permissions ledger alongside release artifacts. Verify permission for recognition templates separately. Track portrait and ability icon variants by game build.
