# Backfill the game as implemented

## Why

The project has no readable specification. The design document (GDD) is retired and drifted; the only description of the game is 35,233 lines of C# across 117 files, plus 685 test cases that assert behaviour nobody has summarised. Any agent or human who needs to answer "what does Overlink actually do?" must read the whole rules layer first, and any change risks contradicting a rule that is written down nowhere.

This change writes that description down once, derived from code, so it can be read and diffed instead of re-derived.

## What changes

Add twelve capability specs describing the game as it currently behaves. No application code, data, or test changes. Nothing is renamed, nothing is removed, no behaviour is altered.

The specs are a **snapshot, subordinate to code**. Where a spec and the implementation disagree, the implementation is correct and the spec is stale. Every capability spec carries the date it was derived.

## Capabilities

- `match-rules` — turn structure, phase order, NP economy, victory conditions, opening lineup, concede
- `combat` — attack and block legality, summoning delay, exhaustion, damage, destruction and promotion
- `board` — Active/Bench sockets, Core and Node slots, node control derivation
- `card-data` — card schema, rarity pool budgets, card id format, validation
- `effects` — effect resolution, Relay and Protocol behaviour, healing and Repair
- `deckbuilding` — deck constraints, save gate, deck library and partial drafts
- `card-presentation` — hand layout, card views, play and discard animation
- `gameplay-presentation` — board rendering, HUD readouts, input targeting, camera
- `accounts-and-auth` — account kinds, sign-in, email and password policy, platform limits
- `online-play` — lobby, seat handshake, match command transport, presence
- `collection-and-gacha` — collection binder, pack opening, reveal flow
- `audio-vfx` — music, UI effects, counters and tweens

## Out of scope

- Recording design intent, rationale, or balance goals. The code is the only authority; where it is ambiguous the spec says so rather than inventing an answer.
- Exhaustive line-level description. Requirements cover observable behaviour, not implementation.
- Replacing the test suite. Specs summarise; `Assets\Tests` asserts.
- Untested areas claiming certainty: anything under `Assets\Tests\Cards` has never executed in CI, and the specs for presentation must say so rather than imply verification.

## Impact

- Doc-only. No build, scene, asset, or test is touched, so the risk is a wrong sentence rather than a broken build.
- Ongoing cost: every future behaviour change must update its capability spec, or the spec silently rots. That cost is accepted because the alternative — no description at all — already proved worse.
