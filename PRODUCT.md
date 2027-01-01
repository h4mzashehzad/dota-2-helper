# Dota 2 Helper

<!-- impeccable:product-schema 1 -->

## Platform

adaptive

## Stack

Expo and React Native on Android and iOS together. Windows hosts the background companion. The [Phase 0 Windows prototype](README.md) uses .NET 10 and Windows Graphics Capture. The mobile and tray interfaces are planned.

## Users

Dota 2 players in public matches across positions 1–5. Their attention and hands are occupied by the PC game. They can glance at a nearby phone, make an occasional correction, or review a finished match at their own pace.

## Product Purpose

Help a player decide what to pick, how to play a matchup, what to build and what to improve next game. The first playable release must connect draft, live guidance, personal stats and post-match coaching into one working match on both mobile platforms.

## Positioning

An open-source, phone-first companion. Windows handles setup and quiet capture. All match tools and suggestions live on the phone. Matching devices communicate over the local network, including when the PC uses Ethernet. There is no Windows overlay.

## Operating Context

Set up the PC once, pair a phone, then return to the same network for future games. After setup, routine play should require no PC interaction. Provide control over every category of advice, including turning all suggestions off.

## Capabilities and Constraints

- Combine Dota Game State Integration with local recognition of visible draft portraits and the player's own ability bar. After consent, populate the phone automatically. Provide correction and a GSI-only fallback. Never persist or transmit screen images.
- Use conservative, read-only inputs. Account safety takes priority over feature parity. Never promise immunity from enforcement.
- Keep personal history to games observed while the companion is running. No previous-game import. Population statistics for recommendations are a separate dataset.
- Make the core experience free. Paid data may supplement it later. No paid provider is required for play.
- Open decisions include distribution channels, code license, final name, permitted data and artwork distribution, and the supported game modes after testing.

## Product Principles

1. A glance should answer the current decision. More detail is available on demand.
2. A player can silence, override or correct the companion at any time.
3. Explain important suggestions and distinguish observations from estimates.
4. Protect the player's account and keep the local game session private.

## Evidence on Hand

The brief and product decisions are recorded in [the implementation plan](PLAN.md). The [Windows test report](docs/windows-phase0.md) distinguishes live practice observations from synthetic tests. Raw player sessions and game artwork are excluded from the repository. Public data agreements and phone tests remain open.
