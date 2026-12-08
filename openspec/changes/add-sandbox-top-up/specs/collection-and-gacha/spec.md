# Collection and Gacha Delta (proposed 2026-12-07)

## MODIFIED Requirements

### Requirement: Planned but unimplemented features
The system SHALL keep premium currency, production real-money bundles, crafting, duplicate protection, pity, ten-pack Epic-or-better guarantee, signature variants, player-facing rarity rates, and loyalty inbox unavailable. Sandbox Signal Credit top-ups are the only new payment capability. Existing pack generation remains unchanged; client preview rolls are not authoritative payment evidence.

#### Scenario: Planned features not implemented
- **WHEN** the gacha catalog is examined
- **THEN** premium currency, crafting, pity, and other deferred features remain absent, while Signal Credit top-ups are available only through the configured Sandbox flow

## ADDED Requirements

### Requirement: Top-ups do not purchase packs or advance loyalty
Buying Signal Credits SHALL NOT grant cards, Data Fragments, standard packs, loyalty packs, or pack-purchase progress. Spending those credits later through existing pack purchases SHALL retain the existing prices, entitlements, and loyalty behavior.

#### Scenario: Top-up bonus is currency only
- **WHEN** an Rp1,500,000 top-up is fulfilled
- **THEN** 7,500 Signal Credits are added and collection, fragments, pack balances, purchased-pack count, and loyalty progress remain unchanged

#### Scenario: Spend topped-up credits
- **WHEN** the player subsequently purchases a pack using topped-up Signal Credits
- **THEN** the existing pack-purchase price and entitlement/loyalty logic applies without an additional top-up reward
