<div class="cover">
  <img class="cover-logo" src="../../Assets/Branding/OverlinkLogoWordmarkWhite.png" alt="Overlink">
  <div class="cover-kicker">Tactical Network // Operator Manual</div>
  <h1>Player<br><span>Guidebook</span></h1>
  <div class="cover-rule"></div>
  <div class="cover-sub">
    The complete rules reference for Overlink: board geometry, the six-phase turn,
    combat and every keyword, the Node economy, victory conditions, and the full
    150-card catalogue.
  </div>
  <div class="cover-meta" style="margin-top:16mm">
    <div>Version<b>2026.12.2</b></div>
    <div>Language<b>English</b></div>
    <div>Cards<b>150</b></div>
    <div>Factions<b>3</b></div>
  </div>
  <div class="cover-foot">
    Derived from the shipping build. Where this book and the game disagree, the game is correct.
  </div>
</div>

<div class="toc">
<h1>Contents</h1>
<ol>
<li><span>What Is Overlink</span></li>
<li><span>The Three Factions</span></li>
<li><span>Card Types and Rarity</span></li>
<li><span>The Board</span></li>
<li><span>Setting Up: The Lineup</span></li>
<li><span>The Turn</span></li>
<li><span>The NP Economy</span></li>
<li><span>Combat</span></li>
<li><span>Damage</span></li>
<li><span>Keywords</span></li>
<li><span>Effects and Targets</span></li>
<li><span>Nodes</span></li>
<li><span>Victory and Defeat</span></li>
<li><span>Card Catalogue</span></li>
<li><span>Glossary</span></li>
</ol>
</div>


---

# 1. What Is Overlink

Overlink is a two-player card game fought across a **node network**. Each player commands a **Core** and a formation of Units spread over five battlefields: the Core itself and four contested **Nodes**. You win by breaking the enemy Core, by locking down three of the four Nodes, by forcing a deck-out, or by your opponent conceding.

A match is not a race to zero. It is a contest over **who is allowed to stand where**. Every Node you hold and your opponent does not is income, a stat bonus, and one third of a domination victory — which is why the board, not the hand, is where most games are decided.

<div class="panel signal">
<span class="label">The short version</span>
Play Units into Active sockets, take uncontested Nodes, spend NP to attack, and break the enemy Core. Control three Nodes at the start of your turn and you win outright.
</div>

## What you need

- A legal deck of **30–40 cards**, single faction, at most **3 copies** of any card.
- A Core at **20 durability**.
- A starting pool of **20 NP**.

Both players open with a five-card hand and a five-Unit lineup offer.

<figure>
<img src="img/main-menu.png" alt="The Overlink main menu">
<figcaption><b>Fig 1.1</b> — The main menu. Matchmaking, Versus AI, the Card Binder and the Gacha sit behind the sign-in.</figcaption>
</figure>

---

# 2. The Three Factions

Every card belongs to exactly one of three factions, and a legal deck is **single-faction only**. Each faction owns a distinct way of winning the board.

| Token | Faction | Identity |
|---|---|---|
| `fsti` | **Frontier Science and Technology Institute** | Signal and data control. Card draw, NP generation, Protocols, effect chaining. |
| `frti` | **Frontier Research and Technology Institute** | Industrial combat. High ATK, durable frames, Relays as structures. |
| `fpb` | **Frontier Planning Bureau** | Attrition and defence. Shield, HP, healing, Repair, Node holding. |

## FSTI — Frontier Science and Technology Institute

FSTI wins by **out-drawing** you. Its Units convert tempo into cards and NP, and its Protocols chain effects into a board that is already ahead by the time you stabilise. Where FRTI brings a hammer, FSTI brings a second turn's worth of resources inside the first.

- Strongest draw and NP engines.
- Protocol-heavy; Protocols occupy a dedicated slot and resolve on play.
- Rewards sequencing — each effect makes the next one cheaper to afford.

## FRTI — Frontier Research and Technology Institute

FRTI wins by **hitting harder first**. Its Units carry the highest printed ATK in the pool, and its Relays turn Nodes into fortifications. A FRTI board that is allowed to establish usually converts into a Core race the defender cannot win.

- Highest raw ATK and the most aggressive stat lines.
- Relays can occupy Node sockets, turning them into structures.
- Punishes slow openings.

## FPB — Frontier Planning Bureau

FPB wins by **not dying**. Shield, healing, Repair and high HP let it survive the exchange, and its Node-holding game is the most consistent path to a domination victory. FPB does not need to win the ATK race; it needs to still be standing when the opponent runs out.

- Shield and HP on the widest spread of cards.
- Repair effects restore Core durability, buying turns.
- Best at contesting and holding Nodes.

---

# 3. Card Types and Rarity

Overlink has four card types. Only Units take a combat socket; the rest resolve from hand.

| Type | Count | Board slot | Notes |
|---|---|---|---|
| **Unit** | 88 | Core Active / Bench, Node Active / Bench | The only card with ATK, HP and Shield. Attacks, blocks, holds Nodes. |
| **Ability** | 35 | None | Resolves on play, then goes to the discard pile. |
| **Relay** | 11 | Node Active / Bench only | No ATK/HP/Shield. Occupies a Node socket as a structure. |
| **Protocol** | 16 | The single Protocol slot | Resolves on play and stays in the Protocol slot. |

## Where each type can be played

A slot only accepts a card type it can host. This is the single most common source of a rejected play.

- **Core Active / Core Bench** — Units only.
- **Node Active / Node Bench** — Units **or** Relays.
- **Protocol slot** — Protocols only, and only one at a time. A second Protocol is refused while the first is alive.
- **Abilities** — no slot. They resolve and go to the discard pile immediately.

## Rarity

Rarity is a **collection** property, not a rules property. It does not change what a card does in a match. The pool is fixed at the following distribution:

<div class="rarity-legend">
<span class="r-common">Common 75</span>
<span class="r-rare">Rare 45</span>
<span class="r-epic">Epic 22</span>
<span class="r-legendary">Legendary 8</span>
</div>

That is **150 cards**, split **50 per faction**.

---

# 4. The Board

The battlefield is two mirrored halves. Each half has five battlefields: the **Core** and **Nodes 1–4**. Every battlefield has one **Active** socket in front and a **Bench** behind it.

## Sockets

A socket is either **Active** or **Bench**.

- **Active sockets** are the front line: Core Active plus one Node Active per Node — five per player. What stands there attacks, is attacked, holds a Node, and is the only place an [Activate] ability can fire from.
- **Bench sockets** are reserves: four under the Core, two under each Node. A benched card is alive and can be brought forward, but it is **not in any battlefield** — it cannot attack, be attacked, or block.

## The five battlefields

The Core and Nodes 1–4 are the five battlefields. A unit's battlefield is decided by where it stands:

- The **Core battlefield** is Core Active plus Core Bench.
- **Node N's battlefield** is Node N Active plus Node N Bench.

Attackers and blockers must share a battlefield. This is why a Unit parked at Node 2 cannot intercept an attack on Node 4.

<figure>
<img src="img/board.png" alt="A live Overlink battlefield">
<figcaption><b>Fig 4.1</b> — A live board at the start of Turn 1. Both Cores sit at 20, both sides hold Node Actives, and the left rail lists each Node's effect and control state.</figcaption>
</figure>

## Piles

| Pile | Visibility | Notes |
|---|---|---|
| **Hand** | Yours only | Cards you may play. |
| **Deck** | Hidden, ordered | Drawn from the top. When empty, the discard pile is reshuffled back in. |
| **Discard** | Public | Abilities land here after resolving, as do destroyed cards. |

<div class="panel warn">
<span class="label">Deck-out is real</span>
If you must draw and both your deck and discard are empty, you lose. See <em>Victory and Defeat</em>.
</div>

---

# 5. Setting Up: The Lineup

A match does not start with a hand. It starts with a **lineup**, and the lineup is the first decision of the game.

## The coin flip

One player wins the toss and takes the first turn. The other player is compensated with **+1 NP** at the start of the match, because going second is a real tempo cost.

## The offer

Both players are offered **five Units**, each costing **3 NP or less**, searched out of the deck rather than taken off the top. Everything the search skips stays in the deck in its original order, so the opening hand is the true top of a deck that has been disturbed as little as possible.

## Fielding

You field your offer into the five Active sockets — the Core Active, then Node 1 through Node 4. Each nominated Unit takes one socket.

- You may leave a socket **empty**. The offer can come up short, and an empty battlefield is a legal, if painful, decision.
- Confirm when ready. Once **both** players have confirmed, setup closes: the unchosen cards return to the deck, the deck is shuffled, both players draw a five-card hand, and the coin winner's first Upkeep runs.

## Rerolling the offer

You may buy a fresh offer for **2 NP**, and each reroll already taken adds **1 NP** to the next.

- A reroll throws the **whole** five back — it is all-or-nothing, so a player cannot keep the one body they liked and gamble on the other four indefinitely.
- Escalation is what makes it unprofitable: a second reroll costs 3 NP, a third 4 NP, and so on. The cap on rerolls is the economy, not a counter.

## Readiness

Every Unit fielded in the lineup is **Ready** the moment the match begins — for both seats. The lineup is not a deployment, so [Summoning Delay] has nothing to delay. This matters: if the second seat's lineup waited for its own Upkeep, the first player would swing five Ready bodies at an undefended Core.

<figure>
<img src="img/lineup.png" alt="The lineup setup screen">
<figcaption><b>Fig 5.1</b> — Lineup setup. Drag a Unit onto a lit Active socket, click a fielded card to send it back, then press Confirm. The reroll price is shown on the rail.</figcaption>
</figure>

---

# 6. The Turn

A turn runs through six phases in order. When Cleanup ends, control passes to the opponent and their Upkeep begins. Victory is checked after every phase advance.

<div class="diagram">
<svg viewBox="0 0 980 300" xmlns="http://www.w3.org/2000/svg" font-family="Chakra Petch, sans-serif">
  <defs>
    <marker id="arw" markerWidth="10" markerHeight="10" refX="7" refY="3.4" orient="auto">
      <path d="M0,0 L7,3.4 L0,6.8 z" fill="#2E7AD4"/>
    </marker>
    <marker id="arwSig" markerWidth="12" markerHeight="12" refX="8" refY="4" orient="auto">
      <path d="M0,0 L8,4 L0,8 z" fill="#6FE3D0"/>
    </marker>
  </defs>
  <rect x="0" y="0" width="980" height="300" fill="#0A0D12" rx="6"/>
  <rect x="8" y="8" width="964" height="284" fill="#0E1116" stroke="#243040" rx="5"/>

  <g>
    <!-- phase boxes -->
    <g>
      <rect x="34" y="58" width="134" height="64" rx="4" fill="#111823" stroke="#6FE3D0" stroke-width="1.6"/>
      <text x="101" y="84" fill="#6FE3D0" font-size="12" text-anchor="middle" letter-spacing="2">1 UPKEEP</text>
      <text x="101" y="104" fill="#8A97A6" font-size="8.5" text-anchor="middle">ready · +NP · dominate</text>
    </g>
    <g>
      <rect x="196" y="58" width="134" height="64" rx="4" fill="#111823" stroke="#3A4757" stroke-width="1.4"/>
      <text x="263" y="84" fill="#DDE6EF" font-size="12" text-anchor="middle" letter-spacing="2">2 DRAW</text>
      <text x="263" y="104" fill="#8A97A6" font-size="8.5" text-anchor="middle">draw 1 (skip turn 1)</text>
    </g>
    <g>
      <rect x="358" y="58" width="134" height="64" rx="4" fill="#111823" stroke="#2E7AD4" stroke-width="1.6"/>
      <text x="425" y="84" fill="#7AB4F8" font-size="12" text-anchor="middle" letter-spacing="2">3 MAIN</text>
      <text x="425" y="104" fill="#8A97A6" font-size="8.5" text-anchor="middle">play cards · switch</text>
    </g>
    <g>
      <rect x="520" y="58" width="134" height="64" rx="4" fill="#111823" stroke="#F25B67" stroke-width="1.6"/>
      <text x="587" y="84" fill="#F25B67" font-size="12" text-anchor="middle" letter-spacing="2">4 COMBAT</text>
      <text x="587" y="104" fill="#8A97A6" font-size="8.5" text-anchor="middle">attack · activate · retreat</text>
    </g>
    <g>
      <rect x="682" y="58" width="134" height="64" rx="4" fill="#111823" stroke="#3A4757" stroke-width="1.4"/>
      <text x="749" y="84" fill="#DDE6EF" font-size="12" text-anchor="middle" letter-spacing="2">5 END</text>
      <text x="749" y="104" fill="#8A97A6" font-size="8.5" text-anchor="middle">no state change</text>
    </g>
    <g>
      <rect x="844" y="58" width="102" height="64" rx="4" fill="#111823" stroke="#3A4757" stroke-width="1.4"/>
      <text x="895" y="84" fill="#DDE6EF" font-size="12" text-anchor="middle" letter-spacing="2">6 CLEANUP</text>
      <text x="895" y="104" fill="#8A97A6" font-size="8.5" text-anchor="middle">hand over</text>
    </g>

    <!-- arrows between -->
    <line x1="170" y1="90" x2="192" y2="90" stroke="#2E7AD4" stroke-width="2" marker-end="url(#arw)"/>
    <line x1="332" y1="90" x2="354" y2="90" stroke="#2E7AD4" stroke-width="2" marker-end="url(#arw)"/>
    <line x1="494" y1="90" x2="516" y2="90" stroke="#2E7AD4" stroke-width="2" marker-end="url(#arw)"/>
    <line x1="656" y1="90" x2="678" y2="90" stroke="#2E7AD4" stroke-width="2" marker-end="url(#arw)"/>
    <line x1="818" y1="90" x2="840" y2="90" stroke="#2E7AD4" stroke-width="2" marker-end="url(#arw)"/>

    <!-- loop back -->
    <path d="M 895 126 L 895 196 L 101 196 L 101 126" fill="none" stroke="#6FE3D0" stroke-width="2" stroke-dasharray="6 4" marker-end="url(#arwSig)"/>
    <rect x="392" y="180" width="196" height="34" rx="3" fill="#0B1119" stroke="#6FE3D0"/>
    <text x="490" y="202" fill="#6FE3D0" font-size="10.5" text-anchor="middle" letter-spacing="2">SWITCH ACTIVE PLAYER</text>
  </g>

  <text x="34" y="252" fill="#8A97A6" font-size="8.5" letter-spacing="1">Victory is checked after every phase advance. Turn 1 skips Draw and cannot win on Node Domination.</text>
</svg>
</div>

## 1. Upkeep

The active player's Units all become **Ready** and lose "cannot be blocked". Then the active player gains NP, and Node Domination is checked.

- Base income is **4 NP**.
- Each controlled Node adds **+1 NP**.
- The total is clamped to the NP cap (see *The NP Economy*).

## 2. Draw

Draw one card. **Turn 1 skips this phase** — the opening hand already covers the first round.

If you cannot draw because the deck is empty and the discard pile is empty too, and your hand is empty, you lose by **deck-out**.

## 3. Main

Play cards from hand, and switch a Unit's position into an empty socket. This is the only phase in which a card can be played.

## 4. Combat

Attack, activate a Unit's [Activate] ability, or retreat. Each of these three actions costs NP and most of them end with the acting Unit **Exhausted**, so a single Unit gets one combat action per turn.

## 5. End

No rules state changes. The phase exists so that "end phase" triggers and the log have a home.

## 6. Cleanup

Control passes to the opponent. If control returns to the first player, the turn counter increments.

---

# 7. The NP Economy

**NP** is the only resource. It buys every card you play and every combat action you take.

| Constant | Value |
|---|---|
| Starting NP | 20 |
| Base income per Upkeep | 4 |
| Income per controlled Node | +1 |
| NP cap at 0–2 Nodes | 30 + Nodes |
| NP cap at 3–4 Nodes | 40 |
| Attack cost | 1 |
| Retreat cost | 1 |
| Lineup reroll | 2, +1 per reroll taken |

## The cap

Income is clamped to a cap that scales with Node control:

- With **0, 1 or 2** Nodes controlled, the cap is **30 + Nodes**.
- With **3 or more** Nodes controlled, the cap is **40**.

Unspent NP carries over between turns, so banking is legal — the cap is what stops it from becoming a hoard.

<div class="panel">
<span class="label">Why Nodes are income</span>
A contested Node — one both players hold — is worth <b>no NP</b> and <b>no bonus</b>. That is the whole reason the four Nodes are worth fighting over: income arrives by <em>clearing the opponent's holder while keeping yours</em>, not by simply standing on a Node.
</div>

---

# 8. Combat

Combat has three actions, and a Unit may take one of them per turn.

## Attacking

Declaring an attack costs **1 NP**. The attacker must be a **Unit** in an **Active** socket, it must be **Ready**, and it must not be under [Summoning Delay].

- **With a declared defender:** the target must be alive and share the attacker's battlefield.
- **With no defender:** the attacker must stand in **Core Active**. This is a direct Core attack.

Relays and Protocols have no ATK and can never declare an attack, even when Ready.

## Blocking

The **defender** — the player who is not active — may assign a blocker against a specific attacker. A block is a **pre-commitment**: it is recorded against that attacker and consumed the next time that attacker swings.

- Only the defender may block.
- The blocker must be a **Unit** in an **Active** socket and must not have [CannotBlock].
- A **Core attack** may only be answered by a **Core Active**.
- A **unit attack** may only be answered by an Active **in the same battlefield** as the target.
- An otherwise-valid block in the wrong place is **ignored** rather than aborting the attack.
- [Summoning Delay] does **not** prevent blocking — a fresh deployment may still be assigned as a blocker.

## Retreating

In Combat, an **Active** Unit and one of its owner's **Bench** Units in the same battlefield trade places for **1 NP**.

- **Both** Units end the exchange **Exhausted**.
- That is the entire rule. A retreat that left the incoming Unit Ready would buy its controller a fresh attacker on top of the escape; one that left the outgoing Unit Ready would let it swing from the Bench. Exhausting both makes retreat the cost it must be, and it is self-limiting — a Unit that has retreated cannot retreat again until Upkeep readies it.

## Activating

A Unit with the [Activate] keyword may fire its printed ability during **Combat** instead of attacking.

- It must be a **Unit** in an **Active** socket and must be **Ready**.
- Resolving the ability **Exhausts** it, so the same Unit cannot both attack and activate in one combat step.
- A **benched** [Activate] Unit cannot fire — the command is refused.

## Switching position

Outside combat, in the **Main** phase, a Unit may move into an **empty** socket it can host. This is free and does not Exhaust anything, but it cannot displace a card and it cannot be used while the Unit is under [Summoning Delay].

---

# 9. Damage

Damage reaches a Unit by exactly three routes, and each behaves differently.

## Combat damage

Combat damage equals the source's **current ATK** — printed ATK plus any modifiers currently folded in.

1. If the source has **[Piercing]**, the damage reduces **HP directly**, skipping Shield entirely.
2. Otherwise the damage hits **Shield first**, then HP.
3. A Unit whose HP reaches **0** is **destroyed**.

## Piercing

[Piercing] is the answer to Shield. It does not "reduce" Shield — it **ignores** it. A 3 ATK Piercing attacker deals 3 to HP even against a Unit sitting on 5 Shield.

## Area-of-effect damage

[AoE] damage hits **every** enemy Active at once. It is resolved by the same interpreter as every other effect, so it obeys Shield and Piercing normally.

## Core damage transfer

When a **Core Active Unit** with **no Shield standing** takes damage, a fraction of it transfers to its controller's Core:

<div class="panel signal">
<span class="label">The 10% rule</span>
A Core Active that had <b>0 Shield</b> when the damage landed transfers <b>ceil(damage / 10)</b> durability to its owner's Core. A Core Active that still had Shield does <b>not</b> transfer. Node Actives never transfer.
</div>

This is why Shield on a Core Active is worth more than its number: Shield both absorbs the hit **and** switches off the transfer.

## Core durability

Your **Core starts at 20 durability**. It is lost by:

- **Direct Core attacks** — an unblocked attack from a Core Active deals exactly **1** durability, regardless of the attacker's ATK.
- **Core damage transfer** — see above.
- **Core Active destroyed** — every Core Active Unit destroyed, whether by combat or by an effect, costs its owner exactly **1** durability.

<div class="panel danger">
<span class="label">Reading a trade</span>
Killing the opponent's Node Active does <b>not</b> take the Node unless their Bench for that Node is empty too. A Bench Unit is promoted into the emptied Active socket, so the Node changes hands only when the socket ends the batch unoccupied. That is what makes clearing a Node's Bench worth doing before the Active.
</div>

---

# 10. Keywords

Keywords are the vocabulary a card face uses. Sixteen are defined; thirteen appear in the current pool. Each is listed with its full behaviour.

| Keyword | In pool | Effect |
|---|---|---|
| **Piercing** | yes | Damage from this Unit bypasses Shield and reduces HP directly. |
| **FirstStrike** | yes | This Unit deals its damage before the opposing Unit in an exchange. |
| **Lifesteal** | — | When this Unit deals damage, its controller heals it for that amount. |
| **Draw** | yes | The card draws. Paired with a Draw effect. |
| **AoE** | yes | Damage hits every enemy Active at once. |
| **CannotBlock** | yes | This Unit cannot be assigned as a blocker. |
| **Activate** | yes | The Unit has an activated ability usable in Combat, Exhausting it. |
| **Deploy** | yes | The card's effects resolve the moment it enters the field. |
| **Fast** | yes | The effect may be used outside the Main phase. |
| **Shield** | yes | The Unit enters with N Shield points that absorb damage. |
| **Heal** | yes | Restores HP to a Unit up to its printed maximum. |
| **SummoningDelay** | — | Cannot attack or switch the turn it is played; becomes Ready at Upkeep. |
| **Persistent** | yes | The effect is meant to trigger at the start of each turn. |
| **Exhaust** | yes | Exhausts the target Unit. |
| **Repair** | yes | Restores Core durability, capped at 3 per effect. |
| **Counter** | — | The defender retaliates in an exchange. |

## The exchange, step by step

Combat between two Units resolves like this:

1. **First Strike** is computed for **both** sides **before any damage** — from the keyword, plus the Node 3 grant to Core Actives.
2. **Without [Counter] on the defender, only the attacker deals damage.** The defender does not hit back.
3. **With [Counter]**, order depends on First Strike:
    - Attacker only strikes first → attacker hits; defender retaliates only if alive.
    - Defender only strikes first → defender hits; attacker retaliates only if alive.
    - Neither, or both → **simultaneous**.
4. **Draw-on-kill** (Node 4) runs for each side after the exchange, for the killer's owner. A killer that died in the same exchange still draws.

<div class="panel warn">
<span class="label">Counter is the whole exchange</span>
Without the [Counter] keyword on the defender, a defender takes damage and deals none. A block is therefore not a trade unless the blocker carries Counter — it is a <em>sacrifice</em> that spares the declared target.
</div>

---

# 11. Effects and Targets

Every card's ability is made of **effects** aimed at **targets**. Sixteen effect types and twelve target kinds exist.

## Effect types

| Effect | Magnitude | Behaviour |
|---|---|---|
| **DealDamage** | amount | Damage to one unit target. |
| **DealAoEDamage** | amount | Damage to every enemy Active. |
| **Heal** | amount | Restore HP, capped at printed maximum. |
| **Draw** | amount | Draw cards. |
| **GainNP** | amount | Gain NP, clamped to the Node cap. |
| **Buff** | amount / amount2 | Raise ATK and/or HP permanently. |
| **Debuff** | amount / amount2 | Lower ATK and/or HP, floored at 0. |
| **GrantShield** | amount | Add Shield points. |
| **Destroy** | — | Destroy a unit, bypassing Shield. |
| **Summon** | amount | Place a referenced card into a free socket. |
| **Move** | — | Relocate a Unit between Active and Bench. |
| **Exhaust** | amount | Exhaust a unit. |
| **AddKeyword** | amount | Declared, but carries no keyword payload and is logged rather than resolved. |
| **SwitchPosition** | — | Resolve the Move behaviour. |
| **PreventBlock** | amount | The target cannot be blocked for the current combat. |
| **Repair** | amount | Restore Core durability, capped at 3. |

## Target kinds

| Target | Resolves to |
|---|---|
| **Self** | The resolving card. |
| **Commander** | Your Core (repair and player effects). |
| **EnemyCommander** | The enemy Core. |
| **AlliedActive** | Your Core Actives. |
| **EnemyActive** | Enemy Core Actives. |
| **AllAlliedActive** | Your Core Actives. |
| **AllEnemyActive** | Enemy Core Actives. |
| **Node** | Your Units at Nodes. |
| **EnemyNode** | Enemy Units at Nodes. |
| **Deck** | Your deck (draw and zone effects). |
| **Discard** | The discard pile. |
| **Hand** | Your hand. |

<div class="panel">
<span class="label">Important</span>
"Active" and "Core Active" resolve to the <b>Core</b> socket only — not the Node Actives. A card that says "all allied active units" heals the Units in your Core Active line, not your Node holders.
</div>

---

# 12. Nodes

The four Nodes are the heart of the game. Each one grants a permanent effect to the Units in your **Core Active** socket while you control it.

| Node | Effect | Applies to |
|---|---|---|
| **Node 1** | **+1 ATK** | Your Core Active Units |
| **Node 2** | **+1 HP** | Your Core Active Units |
| **Node 3** | **First Strike** | Your Core Active Units |
| **Node 4** | **Draw on kill** | Your Core Active Units |

## Control

A Node is **controlled** by a player only when that player holds it **and the opponent does not**.

- Holding is standing in that Node's Active socket.
- A Node both players hold is **contested**, and it is worth **nothing** to either — no NP, no bonus.
- Because both sides can field a Node Active for every Node, a full opening lineup starts with all four Nodes **contested**.

## Why the contest rule exists

It is what makes the opening survivable. Under a "held means controlled" reading, both players would sit at four Nodes the instant setup closed, and Node Domination would award the match at the first Upkeep to whoever won the coin. Contested-equals-held fixes that: the first domination can be reached only after someone has been made to lose a Node holder while the other kept theirs.

## Applying and removing the bonus

The Node 1 and Node 2 bonuses are folded into the Unit's stats and recomputed whenever control could have changed — after an attack resolves, after a switch, after a promotion, and at the end of every effect batch. **Losing a Node removes its bonus immediately.** Node 3 and Node 4 are query-time bonuses and need no bookkeeping.

---

# 13. Victory and Defeat

A match ends the moment **any** of four conditions is met.

## 1. Core destruction

You win when the **opponent's Core reaches 0 durability**. That is the primary win condition and the one most games are decided by.

## 2. Node Domination

At the start of **your Upkeep**, if you control **three or more** of the four Nodes, you win immediately.

- "Controlling" means uncontested — a Node the opponent also holds does not count.
- **Turn 1 is exempt.** A partial lineup could otherwise hand the match to a player before anything has happened. The first check that can fire is the first player's second Upkeep.

## 3. Concession

A player may **concede** at any time, in any phase. The conceding player loses immediately.

## 4. Deck-out

If you must draw and cannot — the deck and the discard pile are both empty — **and your hand is empty**, you lose by deck-out.

## The tiebreak

If **both Cores are destroyed in the same atomic batch**, the **active player wins**. There is no draw.

<div class="panel signal">
<span class="label">Summary</span>
Break the Core · hold three Nodes · force a deck-out · or accept a concession. Nothing else ends a match.
</div>

---

# 14. Card Catalogue

Every card in the shipping catalogue, grouped by faction. Ability text is shown in **English** with its **Indonesian** translation beneath.

<div class="rarity-legend">
<span class="r-common">Common</span>
<span class="r-rare">Rare</span>
<span class="r-epic">Epic</span>
<span class="r-legendary">Legendary</span>
</div>

<h2 class="faction-head fsti">FSTI — Frontier Science and Technology Institute</h2>
<p class="small">50 cards · Frontier Science and Technology Institute</p>
<table class="card-table">
<thead><tr><th style='width:4%'>#</th><th style='width:27%'>Card</th><th style='width:7%'>Cost</th><th style='width:11%'>A / H / S</th><th style='width:51%'>Ability</th></tr></thead><tbody>
<tr><td class="small">018</td><td><span class="name">System Ping</span><br><span class="small">Ability · Common</span></td><td class="cost">0</td><td class="stats">—</td><td>Gain 1 NP.<div class="id">Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">013</td><td><span class="name">Calibration Probe</span><br><span class="small">Unit · Common</span></td><td class="cost">0</td><td class="stats">1 / 1 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">016</td><td><span class="name">Quick Analysis</span><br><span class="small">Ability · Common</span><div class="kw">Draw</div></td><td class="cost">1</td><td class="stats">—</td><td>Draw 1 card.<div class="id">Ambil 1 kartu.</div></td></tr>
<tr><td class="small">017</td><td><span class="name">Signal Boost</span><br><span class="small">Ability · Common</span></td><td class="cost">1</td><td class="stats">—</td><td>Give an allied active unit +2 ATK this turn.<div class="id">Beri satu unit aktif sekutu +2 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">020</td><td><span class="name">Rapid Scan</span><br><span class="small">Ability · Common</span><div class="kw">Fast · Draw</div></td><td class="cost">1</td><td class="stats">—</td><td>Fast: Draw 1 card.<div class="id">Cepat: Ambil 1 kartu.</div></td></tr>
<tr><td class="small">023</td><td><span class="name">Micro Transmitter</span><br><span class="small">Relay · Common</span><div class="kw">Activate</div></td><td class="cost">1</td><td class="stats">—</td><td>Activate: Gain 1 NP.<div class="id">Aktifkan: Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">001</td><td><span class="name">Lab Intern</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">1</td><td class="stats">1 / 2 / 0</td><td>Deploy: Draw 1 card.<div class="id">Deploy: Ambil 1 kartu.</div></td></tr>
<tr><td class="small">003</td><td><span class="name">Data Clerk</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">1</td><td class="stats">1 / 1 / 0</td><td>Deploy: Gain 1 NP.<div class="id">Deploy: Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">008</td><td><span class="name">Survey Drone</span><br><span class="small">Unit · Common</span><div class="kw">Piercing</div></td><td class="cost">1</td><td class="stats">1 / 1 / 0</td><td>Piercing.<div class="id">Tusuk.</div></td></tr>
<tr><td class="small">019</td><td><span class="name">Firmware Update</span><br><span class="small">Ability · Common</span></td><td class="cost">2</td><td class="stats">—</td><td>Give an allied active unit +1 ATK permanently.<div class="id">Beri satu unit aktif sekutu +1 ATK secara permanen.</div></td></tr>
<tr><td class="small">021</td><td><span class="name">Diagnostic Sweep</span><br><span class="small">Ability · Common</span><div class="kw">Draw</div></td><td class="cost">2</td><td class="stats">—</td><td>Draw 2 cards.<div class="id">Ambil 2 kartu.</div></td></tr>
<tr><td class="small">022</td><td><span class="name">Signal Repeater</span><br><span class="small">Relay · Common</span><div class="kw">Activate · Draw</div></td><td class="cost">2</td><td class="stats">—</td><td>Activate: Draw 1 card.<div class="id">Aktifkan: Ambil 1 kartu.</div></td></tr>
<tr><td class="small">025</td><td><span class="name">Network Handshake</span><br><span class="small">Protocol · Common</span><div class="kw">Persistent</div></td><td class="cost">2</td><td class="stats">—</td><td>Persistent: Gain 1 NP at the start of each turn.<div class="id">Persisten: Dapatkan 1 NP pada awal setiap giliran.</div></td></tr>
<tr><td class="small">004</td><td><span class="name">Frequency Scanner</span><br><span class="small">Unit · Common</span></td><td class="cost">2</td><td class="stats">1 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">002</td><td><span class="name">Relay Operator</span><br><span class="small">Unit · Common</span></td><td class="cost">2</td><td class="stats">2 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">007</td><td><span class="name">Patch Compiler</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">2</td><td class="stats">2 / 1 / 0</td><td>Deploy: Gain 1 NP.<div class="id">Deploy: Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">011</td><td><span class="name">Campus Courier</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">2</td><td class="stats">2 / 2 / 0</td><td>Deploy: Buff an allied active unit +1 ATK this turn.<div class="id">Deploy: Perkuat satu unit aktif sekutu +1 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">024</td><td><span class="name">Batch Download</span><br><span class="small">Protocol · Common</span><div class="kw">Persistent · Draw</div></td><td class="cost">3</td><td class="stats">—</td><td>Persistent: Draw 1 card at the start of each turn.<div class="id">Persisten: Ambil 1 kartu pada awal setiap giliran.</div></td></tr>
<tr><td class="small">005</td><td><span class="name">Network Technician</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">3</td><td class="stats">2 / 3 / 0</td><td>Deploy: Draw 1 card.<div class="id">Deploy: Ambil 1 kartu.</div></td></tr>
<tr><td class="small">010</td><td><span class="name">Bandwidth Monitor</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">3</td><td class="stats">2 / 2 / 0</td><td>Deploy: Gain 2 NP.<div class="id">Deploy: Dapatkan 2 NP.</div></td></tr>
<tr><td class="small">006</td><td><span class="name">Optics Researcher</span><br><span class="small">Unit · Common</span></td><td class="cost">3</td><td class="stats">3 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">009</td><td><span class="name">Lab Workstation</span><br><span class="small">Unit · Common</span><div class="kw">Activate · Draw</div></td><td class="cost">4</td><td class="stats">2 / 4 / 0</td><td>Activate: Draw 1 card.<div class="id">Aktifkan: Ambil 1 kartu.</div></td></tr>
<tr><td class="small">015</td><td><span class="name">Telemetry Receiver</span><br><span class="small">Unit · Common</span></td><td class="cost">4</td><td class="stats">2 / 5 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">012</td><td><span class="name">Waveform Analyst</span><br><span class="small">Unit · Common</span></td><td class="cost">4</td><td class="stats">3 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">014</td><td><span class="name">Spectrum Mapper</span><br><span class="small">Unit · Common</span><div class="kw">Deploy · Draw</div></td><td class="cost">5</td><td class="stats">3 / 4 / 0</td><td>Deploy: Draw 2 cards.<div class="id">Deploy: Ambil 2 kartu.</div></td></tr>
<tr><td class="small">036</td><td><span class="name">Phase Shift</span><br><span class="small">Ability · Rare</span><div class="kw">Fast</div></td><td class="cost">2</td><td class="stats">—</td><td>Fast: Give an allied active unit +3 ATK this turn.<div class="id">Cepat: Beri satu unit aktif sekutu +3 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">034</td><td><span class="name">Thermal Imager</span><br><span class="small">Unit · Rare</span><div class="kw">FirstStrike</div></td><td class="cost">2</td><td class="stats">2 / 2 / 0</td><td>FirstStrike.<div class="id">SeranganPertama.</div></td></tr>
<tr><td class="small">035</td><td><span class="name">Overclocked Sequence</span><br><span class="small">Ability · Rare</span><div class="kw">Draw</div></td><td class="cost">3</td><td class="stats">—</td><td>Draw 3 cards.<div class="id">Ambil 3 kartu.</div></td></tr>
<tr><td class="small">037</td><td><span class="name">Exploit Vulnerability</span><br><span class="small">Ability · Rare</span></td><td class="cost">3</td><td class="stats">—</td><td>Debuff all enemy active units -1 ATK this turn.<div class="id">Lemahkan semua unit aktif musuh -1 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">038</td><td><span class="name">Data Cache</span><br><span class="small">Relay · Rare</span><div class="kw">Activate · Draw</div></td><td class="cost">3</td><td class="stats">—</td><td>Activate: Draw 1 card and gain 1 NP.<div class="id">Aktifkan: Ambil 1 kartu dan dapatkan 1 NP.</div></td></tr>
<tr><td class="small">040</td><td><span class="name">Feedback Protocol</span><br><span class="small">Protocol · Rare</span><div class="kw">Persistent</div></td><td class="cost">3</td><td class="stats">—</td><td>Persistent: Give all allied active units +1 ATK at the start of each turn.<div class="id">Persisten: Beri semua unit aktif sekutu +1 ATK pada awal setiap giliran.</div></td></tr>
<tr><td class="small">026</td><td><span class="name">Photonics Engineer</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy · Draw</div></td><td class="cost">3</td><td class="stats">2 / 3 / 0</td><td>Deploy: Draw 1 card. Gain 1 NP.<div class="id">Deploy: Ambil 1 kartu. Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">033</td><td><span class="name">Interference Jammer</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">3</td><td class="stats">2 / 3 / 0</td><td>Deploy: Prevent an enemy active unit from blocking this turn.<div class="id">Deploy: Cegah satu unit aktif musuh untuk menahan pada giliran ini.</div></td></tr>
<tr><td class="small">030</td><td><span class="name">Field Calibrator</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">3</td><td class="stats">3 / 2 / 0</td><td>Deploy: Debuff an enemy active unit -2 ATK this turn.<div class="id">Deploy: Lemahkan satu unit aktif musuh -2 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">039</td><td><span class="name">Recursive Loop</span><br><span class="small">Protocol · Rare</span><div class="kw">Persistent · Draw</div></td><td class="cost">4</td><td class="stats">—</td><td>Persistent: Draw 2 cards at the start of each turn.<div class="id">Persisten: Ambil 2 kartu pada awal setiap giliran.</div></td></tr>
<tr><td class="small">029</td><td><span class="name">Quantum Statistician</span><br><span class="small">Unit · Rare</span><div class="kw">Activate · Draw</div></td><td class="cost">4</td><td class="stats">2 / 4 / 0</td><td>Activate: Draw 1 card. Gain 1 NP.<div class="id">Aktifkan: Ambil 1 kartu. Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">027</td><td><span class="name">Algorithm Tuner</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">4</td><td class="stats">3 / 3 / 0</td><td>Deploy: Give all allied active units +1 ATK this turn.<div class="id">Deploy: Beri semua unit aktif sekutu +1 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">031</td><td><span class="name">Cryogenics Specialist</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy · Exhaust</div></td><td class="cost">5</td><td class="stats">3 / 4 / 0</td><td>Deploy: Exhaust an enemy active unit.<div class="id">Deploy: Buat satu unit aktif musuh Kelelahan.</div></td></tr>
<tr><td class="small">028</td><td><span class="name">Accelerator Tech</span><br><span class="small">Unit · Rare</span><div class="kw">Piercing</div></td><td class="cost">5</td><td class="stats">4 / 3 / 0</td><td>Piercing.<div class="id">Tusuk.</div></td></tr>
<tr><td class="small">032</td><td><span class="name">Simulation Operator</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy · Draw</div></td><td class="cost">6</td><td class="stats">4 / 5 / 0</td><td>Deploy: Draw 2 cards.<div class="id">Deploy: Ambil 2 kartu.</div></td></tr>
<tr><td class="small">046</td><td><span class="name">Learning Cycle</span><br><span class="small">Ability · Epic</span><div class="kw">Draw</div></td><td class="cost">4</td><td class="stats">—</td><td>Draw 4 cards. Gain 2 NP.<div class="id">Ambil 4 kartu. Dapatkan 2 NP.</div></td></tr>
<tr><td class="small">047</td><td><span class="name">System Override</span><br><span class="small">Ability · Epic</span><div class="kw">Exhaust</div></td><td class="cost">5</td><td class="stats">—</td><td>Exhaust all enemy active units and prevent them from blocking this turn.<div class="id">Buat semua unit aktif musuh Kelelahan dan cegah mereka untuk menahan pada giliran ini.</div></td></tr>
<tr><td class="small">048</td><td><span class="name">Infinite Regression</span><br><span class="small">Protocol · Epic</span><div class="kw">Persistent · Draw</div></td><td class="cost">5</td><td class="stats">—</td><td>Persistent: Draw 2 cards and gain 2 NP at the start of each turn.<div class="id">Persisten: Ambil 2 kartu dan dapatkan 2 NP pada awal setiap giliran.</div></td></tr>
<tr><td class="small">043</td><td><span class="name">Parallel Processor</span><br><span class="small">Unit · Epic</span><div class="kw">Activate · Draw</div></td><td class="cost">5</td><td class="stats">3 / 4 / 0</td><td>Activate: Draw 2 cards.<div class="id">Aktifkan: Ambil 2 kartu.</div></td></tr>
<tr><td class="small">044</td><td><span class="name">Senior Researcher</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy</div></td><td class="cost">5</td><td class="stats">3 / 5 / 0</td><td>Deploy: Give all allied active units +2 ATK permanently.<div class="id">Deploy: Beri semua unit aktif sekutu +2 ATK secara permanen.</div></td></tr>
<tr><td class="small">041</td><td><span class="name">Entanglement Specialist</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy · Draw</div></td><td class="cost">6</td><td class="stats">4 / 5 / 0</td><td>Deploy: Draw 3 cards and gain 2 NP.<div class="id">Deploy: Ambil 3 kartu dan dapatkan 2 NP.</div></td></tr>
<tr><td class="small">045</td><td><span class="name">Wavelength Disruptor</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy · Exhaust</div></td><td class="cost">6</td><td class="stats">4 / 4 / 0</td><td>Deploy: Exhaust all enemy active units.<div class="id">Deploy: Buat semua unit aktif musuh Kelelahan.</div></td></tr>
<tr><td class="small">042</td><td><span class="name">Mainframe Guardian</span><br><span class="small">Unit · Epic</span><div class="kw">Piercing · Deploy</div></td><td class="cost">7</td><td class="stats">5 / 6 / 0</td><td>Piercing. Deploy: Debuff all enemy active units -2 ATK this turn.<div class="id">Tusuk. Deploy: Lemahkan semua unit aktif musuh -2 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">049</td><td><span class="name">Dr. Lumen</span><br><span class="small">Unit · Legendary</span><div class="kw">Deploy · Activate · Draw</div></td><td class="cost">8</td><td class="stats">5 / 7 / 0</td><td>Deploy: Draw 3 cards and gain 3 NP. Activate: Draw 1 card.<div class="id">Deploy: Ambil 3 kartu dan dapatkan 3 NP. Aktifkan: Ambil 1 kartu.</div></td></tr>
<tr><td class="small">050</td><td><span class="name">Nexus Core</span><br><span class="small">Protocol · Legendary</span><div class="kw">Persistent · Draw</div></td><td class="cost">9</td><td class="stats">—</td><td>Persistent: Draw 3 cards, gain 3 NP, and give all allied active units +1 ATK at the start of each turn.<div class="id">Persisten: Ambil 3 kartu, dapatkan 3 NP, dan beri semua unit aktif sekutu +1 ATK pada awal setiap giliran.</div></td></tr>
</tbody></table>
<h2 class="faction-head frti">FRTI — Frontier Research and Technology Institute</h2>
<p class="small">50 cards · Frontier Research and Technology Institute</p>
<table class="card-table">
<thead><tr><th style='width:4%'>#</th><th style='width:27%'>Card</th><th style='width:7%'>Cost</th><th style='width:11%'>A / H / S</th><th style='width:51%'>Ability</th></tr></thead><tbody>
<tr><td class="small">015</td><td><span class="name">Junction Welder</span><br><span class="small">Unit · Common</span></td><td class="cost">0</td><td class="stats">1 / 1 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">016</td><td><span class="name">Overclock Engine</span><br><span class="small">Ability · Common</span></td><td class="cost">1</td><td class="stats">—</td><td>Give an allied active unit +2 ATK this turn.<div class="id">Beri satu unit aktif sekutu +2 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">017</td><td><span class="name">Reinforced Plating</span><br><span class="small">Ability · Common</span></td><td class="cost">1</td><td class="stats">—</td><td>Grant an allied active unit 2 Shield.<div class="id">Berikan 2 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">020</td><td><span class="name">Quick Weld</span><br><span class="small">Ability · Common</span><div class="kw">Fast</div></td><td class="cost">1</td><td class="stats">—</td><td>Fast: Give an allied active unit +2 ATK this turn.<div class="id">Cepat: Beri satu unit aktif sekutu +2 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">004</td><td><span class="name">Welding Apprentice</span><br><span class="small">Unit · Common</span></td><td class="cost">1</td><td class="stats">1 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">013</td><td><span class="name">Scrap Collector</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">1</td><td class="stats">1 / 1 / 0</td><td>Deploy: Gain 1 NP.<div class="id">Deploy: Dapatkan 1 NP.</div></td></tr>
<tr><td class="small">001</td><td><span class="name">Assembly Worker</span><br><span class="small">Unit · Common</span></td><td class="cost">1</td><td class="stats">2 / 1 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">018</td><td><span class="name">Heavy Swing</span><br><span class="small">Ability · Common</span></td><td class="cost">2</td><td class="stats">—</td><td>Deal 3 damage to an enemy active unit.<div class="id">Berikan 3 kerusakan kepada satu unit aktif musuh.</div></td></tr>
<tr><td class="small">019</td><td><span class="name">Industrial Surge</span><br><span class="small">Ability · Common</span></td><td class="cost">2</td><td class="stats">—</td><td>Give an allied active unit +3 ATK this turn.<div class="id">Beri satu unit aktif sekutu +3 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">022</td><td><span class="name">Supply Depot</span><br><span class="small">Relay · Common</span><div class="kw">Activate</div></td><td class="cost">2</td><td class="stats">—</td><td>Activate: Give an allied active unit +1 ATK permanently.<div class="id">Aktifkan: Beri satu unit aktif sekutu +1 ATK secara permanen.</div></td></tr>
<tr><td class="small">023</td><td><span class="name">Ore Processor</span><br><span class="small">Relay · Common</span><div class="kw">Activate</div></td><td class="cost">2</td><td class="stats">—</td><td>Activate: Gain 2 NP.<div class="id">Aktifkan: Dapatkan 2 NP.</div></td></tr>
<tr><td class="small">025</td><td><span class="name">Shift Change</span><br><span class="small">Protocol · Common</span><div class="kw">Persistent</div></td><td class="cost">2</td><td class="stats">—</td><td>Persistent: Gain 1 NP at the start of each turn.<div class="id">Persisten: Dapatkan 1 NP pada awal setiap giliran.</div></td></tr>
<tr><td class="small">003</td><td><span class="name">Frame Hauler</span><br><span class="small">Unit · Common</span></td><td class="cost">2</td><td class="stats">2 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">010</td><td><span class="name">Drill Sergeant</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">2</td><td class="stats">2 / 2 / 0</td><td>Deploy: Give an allied active unit +1 ATK this turn.<div class="id">Deploy: Beri satu unit aktif sekutu +1 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">002</td><td><span class="name">Rivet Gunner</span><br><span class="small">Unit · Common</span></td><td class="cost">2</td><td class="stats">3 / 1 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">021</td><td><span class="name">Controlled Demolition</span><br><span class="small">Ability · Common</span></td><td class="cost">3</td><td class="stats">—</td><td>Deal 2 damage to all enemy active units.<div class="id">Berikan 2 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">024</td><td><span class="name">Production Line</span><br><span class="small">Protocol · Common</span><div class="kw">Persistent</div></td><td class="cost">3</td><td class="stats">—</td><td>Persistent: Give all allied active units +1 ATK at the start of each turn.<div class="id">Persisten: Beri semua unit aktif sekutu +1 ATK pada awal setiap giliran.</div></td></tr>
<tr><td class="small">006</td><td><span class="name">Conveyor Operator</span><br><span class="small">Unit · Common</span></td><td class="cost">3</td><td class="stats">3 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">009</td><td><span class="name">Impact Hammer</span><br><span class="small">Unit · Common</span><div class="kw">FirstStrike</div></td><td class="cost">3</td><td class="stats">3 / 2 / 0</td><td>FirstStrike.<div class="id">SeranganPertama.</div></td></tr>
<tr><td class="small">005</td><td><span class="name">Piston Driver</span><br><span class="small">Unit · Common</span></td><td class="cost">3</td><td class="stats">4 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">008</td><td><span class="name">Foundry Stoker</span><br><span class="small">Unit · Common</span></td><td class="cost">4</td><td class="stats">3 / 4 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">007</td><td><span class="name">Crane Rigger</span><br><span class="small">Unit · Common</span></td><td class="cost">4</td><td class="stats">4 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">012</td><td><span class="name">Turbine Mechanic</span><br><span class="small">Unit · Common</span></td><td class="cost">4</td><td class="stats">5 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">011</td><td><span class="name">Load Bearer</span><br><span class="small">Unit · Common</span></td><td class="cost">5</td><td class="stats">4 / 4 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">014</td><td><span class="name">Boiler Guard</span><br><span class="small">Unit · Common</span></td><td class="cost">5</td><td class="stats">5 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">036</td><td><span class="name">Tempered Steel</span><br><span class="small">Ability · Rare</span><div class="kw">Fast</div></td><td class="cost">2</td><td class="stats">—</td><td>Fast: Give an allied active unit +3 ATK this turn and grant it 2 Shield.<div class="id">Cepat: Beri satu unit aktif sekutu +3 ATK pada giliran ini dan berikan 2 Perisai padanya.</div></td></tr>
<tr><td class="small">035</td><td><span class="name">Precision Strike</span><br><span class="small">Ability · Rare</span></td><td class="cost">3</td><td class="stats">—</td><td>Deal 5 damage to an enemy active unit.<div class="id">Berikan 5 kerusakan kepada satu unit aktif musuh.</div></td></tr>
<tr><td class="small">032</td><td><span class="name">Girder Layer</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">3</td><td class="stats">2 / 4 / 0</td><td>Deploy: Deal 2 damage to an enemy active unit.<div class="id">Deploy: Berikan 2 kerusakan kepada satu unit aktif musuh.</div></td></tr>
<tr><td class="small">031</td><td><span class="name">Slag Breaker</span><br><span class="small">Unit · Rare</span><div class="kw">Piercing</div></td><td class="cost">3</td><td class="stats">4 / 2 / 0</td><td>Piercing.<div class="id">Tusuk.</div></td></tr>
<tr><td class="small">037</td><td><span class="name">Shrapnel Burst</span><br><span class="small">Ability · Rare</span><div class="kw">AoE</div></td><td class="cost">4</td><td class="stats">—</td><td>Deal 3 damage to all enemy active units.<div class="id">Berikan 3 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">038</td><td><span class="name">Munitions Factory</span><br><span class="small">Relay · Rare</span><div class="kw">Activate</div></td><td class="cost">4</td><td class="stats">—</td><td>Activate: Give all allied active units +2 ATK this turn.<div class="id">Aktifkan: Beri semua unit aktif sekutu +2 ATK pada giliran ini.</div></td></tr>
<tr><td class="small">039</td><td><span class="name">Arms Race</span><br><span class="small">Protocol · Rare</span><div class="kw">Persistent</div></td><td class="cost">4</td><td class="stats">—</td><td>Persistent: Give all allied active units +1 ATK permanently at the start of each turn.<div class="id">Persisten: Beri semua unit aktif sekutu +1 ATK secara permanen pada awal setiap giliran.</div></td></tr>
<tr><td class="small">040</td><td><span class="name">Thermal Runaway</span><br><span class="small">Protocol · Rare</span><div class="kw">Persistent · AoE</div></td><td class="cost">4</td><td class="stats">—</td><td>Persistent: Deal 1 damage to all enemy active units at the start of each turn.<div class="id">Persisten: Berikan 1 kerusakan kepada semua unit aktif musuh pada awal setiap giliran.</div></td></tr>
<tr><td class="small">029</td><td><span class="name">Demolition Expert</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy · AoE</div></td><td class="cost">4</td><td class="stats">3 / 3 / 0</td><td>Deploy: Deal 2 damage to all enemy active units.<div class="id">Deploy: Berikan 2 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">026</td><td><span class="name">Forge Master</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">4</td><td class="stats">4 / 4 / 0</td><td>Deploy: Give an allied active unit +2 ATK permanently.<div class="id">Deploy: Beri satu unit aktif sekutu +2 ATK secara permanen.</div></td></tr>
<tr><td class="small">034</td><td><span class="name">Railgun Prototype</span><br><span class="small">Unit · Rare</span><div class="kw">CannotBlock</div></td><td class="cost">4</td><td class="stats">5 / 2 / 0</td><td>CannotBlock. High ATK but cannot defend.<div class="id">TidakBisaMenahan. ATK tinggi tetapi tidak bisa bertahan.</div></td></tr>
<tr><td class="small">030</td><td><span class="name">Alloy Smelter</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">5</td><td class="stats">4 / 5 / 0</td><td>Deploy: Grant an allied active unit 3 Shield.<div class="id">Deploy: Berikan 3 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">027</td><td><span class="name">Press Operator</span><br><span class="small">Unit · Rare</span><div class="kw">FirstStrike</div></td><td class="cost">5</td><td class="stats">5 / 4 / 0</td><td>FirstStrike.<div class="id">SeranganPertama.</div></td></tr>
<tr><td class="small">033</td><td><span class="name">Engine Guardian</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">6</td><td class="stats">5 / 5 / 0</td><td>Deploy: Deal 3 damage to an enemy active unit.<div class="id">Deploy: Berikan 3 kerusakan kepada satu unit aktif musuh.</div></td></tr>
<tr><td class="small">028</td><td><span class="name">Furnace Tender</span><br><span class="small">Unit · Rare</span></td><td class="cost">6</td><td class="stats">6 / 4 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">045</td><td><span class="name">Factory Reset</span><br><span class="small">Ability · Epic</span><div class="kw">AoE</div></td><td class="cost">5</td><td class="stats">—</td><td>Deal 4 damage to all enemy active units.<div class="id">Berikan 4 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">047</td><td><span class="name">War Foundry</span><br><span class="small">Relay · Epic</span><div class="kw">Activate</div></td><td class="cost">5</td><td class="stats">—</td><td>Activate: Give all allied active units +2 ATK permanently.<div class="id">Aktifkan: Beri semua unit aktif sekutu +2 ATK secara permanen.</div></td></tr>
<tr><td class="small">044</td><td><span class="name">Crushing Press</span><br><span class="small">Unit · Epic</span><div class="kw">FirstStrike · CannotBlock</div></td><td class="cost">5</td><td class="stats">6 / 3 / 0</td><td>FirstStrike. CannotBlock.<div class="id">SeranganPertama. TidakBisaMenahan.</div></td></tr>
<tr><td class="small">046</td><td><span class="name">Meltdown Protocol</span><br><span class="small">Ability · Epic</span></td><td class="cost">6</td><td class="stats">—</td><td>Destroy an enemy active unit.<div class="id">Hancurkan satu unit aktif musuh.</div></td></tr>
<tr><td class="small">042</td><td><span class="name">Lifter Mech</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy · AoE</div></td><td class="cost">6</td><td class="stats">5 / 6 / 0</td><td>Deploy: Deal 3 damage to all enemy active units.<div class="id">Deploy: Berikan 3 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">043</td><td><span class="name">Chief Machinist</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy</div></td><td class="cost">6</td><td class="stats">5 / 5 / 0</td><td>Deploy: Give all allied active units +2 ATK permanently.<div class="id">Deploy: Beri semua unit aktif sekutu +2 ATK secara permanen.</div></td></tr>
<tr><td class="small">041</td><td><span class="name">Siege Engine</span><br><span class="small">Unit · Epic</span><div class="kw">Piercing</div></td><td class="cost">7</td><td class="stats">7 / 5 / 0</td><td>Piercing.<div class="id">Tusuk.</div></td></tr>
<tr><td class="small">049</td><td><span class="name">Grand Forge</span><br><span class="small">Relay · Legendary</span><div class="kw">Activate · AoE</div></td><td class="cost">8</td><td class="stats">—</td><td>Activate: Give all allied active units +3 ATK permanently and deal 2 damage to all enemy active units.<div class="id">Aktifkan: Beri semua unit aktif sekutu +3 ATK secara permanen dan berikan 2 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">048</td><td><span class="name">Director Kaelin</span><br><span class="small">Unit · Legendary</span><div class="kw">Piercing · FirstStrike · Deploy · AoE</div></td><td class="cost">8</td><td class="stats">7 / 7 / 0</td><td>Piercing. FirstStrike. Deploy: Deal 3 damage to all enemy active units.<div class="id">Tusuk. SeranganPertama. Deploy: Berikan 3 kerusakan kepada semua unit aktif musuh.</div></td></tr>
<tr><td class="small">050</td><td><span class="name">Total Collapse</span><br><span class="small">Ability · Legendary</span><div class="kw">AoE</div></td><td class="cost">10</td><td class="stats">—</td><td>Deal 6 damage to all enemy active units.<div class="id">Berikan 6 kerusakan kepada semua unit aktif musuh.</div></td></tr>
</tbody></table>
<h2 class="faction-head fpb">FPB — Frontier Planning Bureau</h2>
<p class="small">50 cards · Frontier Planning Bureau</p>
<table class="card-table">
<thead><tr><th style='width:4%'>#</th><th style='width:27%'>Card</th><th style='width:7%'>Cost</th><th style='width:11%'>A / H / S</th><th style='width:51%'>Ability</th></tr></thead><tbody>
<tr><td class="small">013</td><td><span class="name">Eraser</span><br><span class="small">Unit · Common</span></td><td class="cost">0</td><td class="stats">0 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">020</td><td><span class="name">Foundation Check</span><br><span class="small">Ability · Common</span><div class="kw">Heal</div></td><td class="cost">0</td><td class="stats">—</td><td>Heal an allied active unit for 1 HP.<div class="id">Pulihkan 1 HP kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">016</td><td><span class="name">Quick Sketch</span><br><span class="small">Ability · Common</span></td><td class="cost">1</td><td class="stats">—</td><td>Grant an allied active unit 2 Shield.<div class="id">Berikan 2 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">017</td><td><span class="name">Patch Work</span><br><span class="small">Ability · Common</span><div class="kw">Heal</div></td><td class="cost">1</td><td class="stats">—</td><td>Heal an allied active unit for 3 HP.<div class="id">Pulihkan 3 HP kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">001</td><td><span class="name">Junior Drafter</span><br><span class="small">Unit · Common</span></td><td class="cost">1</td><td class="stats">1 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">003</td><td><span class="name">Sketch Apprentice</span><br><span class="small">Unit · Common</span><div class="kw">Shield</div></td><td class="cost">1</td><td class="stats">1 / 1 / 1</td><td>Shield 1.<div class="id">Perisai 1.</div></td></tr>
<tr><td class="small">018</td><td><span class="name">Revised Draft</span><br><span class="small">Ability · Common</span><div class="kw">Heal</div></td><td class="cost">2</td><td class="stats">—</td><td>Heal all allied active units for 2 HP.<div class="id">Pulihkan 2 HP kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">019</td><td><span class="name">Protective Coating</span><br><span class="small">Ability · Common</span><div class="kw">Fast</div></td><td class="cost">2</td><td class="stats">—</td><td>Fast: Grant an allied active unit 3 Shield.<div class="id">Cepat: Berikan 3 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">021</td><td><span class="name">Clear Coat</span><br><span class="small">Ability · Common</span></td><td class="cost">2</td><td class="stats">—</td><td>Grant all allied active units 1 Shield.<div class="id">Berikan 1 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">022</td><td><span class="name">Restoration Studio</span><br><span class="small">Relay · Common</span><div class="kw">Activate · Heal</div></td><td class="cost">2</td><td class="stats">—</td><td>Activate: Heal an allied active unit for 2 HP.<div class="id">Aktifkan: Pulihkan 2 HP kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">023</td><td><span class="name">Material Stockpile</span><br><span class="small">Relay · Common</span><div class="kw">Activate</div></td><td class="cost">2</td><td class="stats">—</td><td>Activate: Grant an allied active unit 1 Shield.<div class="id">Aktifkan: Berikan 1 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">002</td><td><span class="name">Blueprint Archivist</span><br><span class="small">Unit · Common</span></td><td class="cost">2</td><td class="stats">1 / 3 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">004</td><td><span class="name">Layout Planner</span><br><span class="small">Unit · Common</span><div class="kw">Shield</div></td><td class="cost">2</td><td class="stats">1 / 3 / 1</td><td>Shield 1.<div class="id">Perisai 1.</div></td></tr>
<tr><td class="small">005</td><td><span class="name">Site Surveyor</span><br><span class="small">Unit · Common</span><div class="kw">Deploy · Heal</div></td><td class="cost">2</td><td class="stats">2 / 2 / 0</td><td>Deploy: Heal an allied active unit for 2 HP.<div class="id">Deploy: Pulihkan 2 HP kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">024</td><td><span class="name">Maintenance Schedule</span><br><span class="small">Protocol · Common</span><div class="kw">Persistent · Heal</div></td><td class="cost">3</td><td class="stats">—</td><td>Persistent: Heal all allied active units for 1 HP at the start of each turn.<div class="id">Persisten: Pulihkan 1 HP kepada semua unit aktif sekutu pada awal setiap giliran.</div></td></tr>
<tr><td class="small">025</td><td><span class="name">Iterative Design</span><br><span class="small">Protocol · Common</span><div class="kw">Persistent</div></td><td class="cost">3</td><td class="stats">—</td><td>Persistent: Grant all allied active units 1 Shield at the start of each turn.<div class="id">Persisten: Berikan 1 Perisai kepada semua unit aktif sekutu pada awal setiap giliran.</div></td></tr>
<tr><td class="small">006</td><td><span class="name">Zoning Inspector</span><br><span class="small">Unit · Common</span></td><td class="cost">3</td><td class="stats">2 / 4 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">007</td><td><span class="name">Perspective Artist</span><br><span class="small">Unit · Common</span><div class="kw">Shield</div></td><td class="cost">3</td><td class="stats">2 / 3 / 1</td><td>Shield 1.<div class="id">Perisai 1.</div></td></tr>
<tr><td class="small">009</td><td><span class="name">Model Maker</span><br><span class="small">Unit · Common</span><div class="kw">Deploy · Repair</div></td><td class="cost">3</td><td class="stats">2 / 3 / 0</td><td>Deploy: Repair self for 2 Shield.<div class="id">Deploy: Perbaiki diri sendiri sebesar 2 Perisai.</div></td></tr>
<tr><td class="small">015</td><td><span class="name">Scale Modeller</span><br><span class="small">Unit · Common</span></td><td class="cost">3</td><td class="stats">3 / 2 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">008</td><td><span class="name">Foundation Layer</span><br><span class="small">Unit · Common</span></td><td class="cost">4</td><td class="stats">2 / 5 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">011</td><td><span class="name">Render Technician</span><br><span class="small">Unit · Common</span><div class="kw">Shield</div></td><td class="cost">4</td><td class="stats">2 / 4 / 1</td><td>Shield 1.<div class="id">Perisai 1.</div></td></tr>
<tr><td class="small">010</td><td><span class="name">Color Theorist</span><br><span class="small">Unit · Common</span><div class="kw">Deploy</div></td><td class="cost">4</td><td class="stats">3 / 3 / 0</td><td>Deploy: Grant an allied active unit 2 Shield.<div class="id">Deploy: Berikan 2 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">014</td><td><span class="name">Detail Renderer</span><br><span class="small">Unit · Common</span><div class="kw">Activate · Heal</div></td><td class="cost">5</td><td class="stats">2 / 6 / 0</td><td>Activate: Heal an allied active unit for 2 HP.<div class="id">Aktifkan: Pulihkan 2 HP kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">012</td><td><span class="name">Structural Engineer</span><br><span class="small">Unit · Common</span></td><td class="cost">5</td><td class="stats">3 / 5 / 0</td><td><span class='small'>—</span></td></tr>
<tr><td class="small">035</td><td><span class="name">Layered Varnish</span><br><span class="small">Ability · Rare</span></td><td class="cost">3</td><td class="stats">—</td><td>Grant all allied active units 3 Shield.<div class="id">Berikan 3 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">036</td><td><span class="name">Full Restoration</span><br><span class="small">Ability · Rare</span><div class="kw">Heal</div></td><td class="cost">3</td><td class="stats">—</td><td>Heal all allied active units for 4 HP.<div class="id">Pulihkan 4 HP kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">037</td><td><span class="name">Structural Critique</span><br><span class="small">Ability · Rare</span></td><td class="cost">3</td><td class="stats">—</td><td>Deal 4 damage to an enemy active unit.<div class="id">Berikan 4 kerusakan kepada satu unit aktif musuh.</div></td></tr>
<tr><td class="small">038</td><td><span class="name">Gilding Workshop</span><br><span class="small">Relay · Rare</span><div class="kw">Activate</div></td><td class="cost">3</td><td class="stats">—</td><td>Activate: Grant all allied active units 2 Shield.<div class="id">Aktifkan: Berikan 2 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">026</td><td><span class="name">Gallery Curator</span><br><span class="small">Unit · Rare</span><div class="kw">Shield · Deploy · Heal</div></td><td class="cost">3</td><td class="stats">2 / 4 / 1</td><td>Shield 1. Deploy: Heal an allied active unit for 2 HP.<div class="id">Perisai 1. Deploy: Pulihkan 2 HP kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">032</td><td><span class="name">Framing Specialist</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">3</td><td class="stats">2 / 3 / 0</td><td>Deploy: Deal 2 damage to an enemy active unit.<div class="id">Deploy: Berikan 2 kerusakan kepada satu unit aktif musuh.</div></td></tr>
<tr><td class="small">039</td><td><span class="name">Preservation Order</span><br><span class="small">Protocol · Rare</span><div class="kw">Persistent · Heal</div></td><td class="cost">4</td><td class="stats">—</td><td>Persistent: Heal all allied active units for 2 HP at the start of each turn.<div class="id">Persisten: Pulihkan 2 HP kepada semua unit aktif sekutu pada awal setiap giliran.</div></td></tr>
<tr><td class="small">040</td><td><span class="name">Hardening Process</span><br><span class="small">Protocol · Rare</span><div class="kw">Persistent</div></td><td class="cost">4</td><td class="stats">—</td><td>Persistent: Grant all allied active units 2 Shield at the start of each turn.<div class="id">Persisten: Berikan 2 Perisai kepada semua unit aktif sekutu pada awal setiap giliran.</div></td></tr>
<tr><td class="small">028</td><td><span class="name">Conservation Specialist</span><br><span class="small">Unit · Rare</span><div class="kw">Activate · Heal</div></td><td class="cost">4</td><td class="stats">2 / 4 / 0</td><td>Activate: Heal all allied active units for 2 HP.<div class="id">Aktifkan: Pulihkan 2 HP kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">029</td><td><span class="name">City Planner</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy</div></td><td class="cost">4</td><td class="stats">2 / 5 / 0</td><td>Deploy: Grant all allied active units 2 Shield.<div class="id">Deploy: Berikan 2 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">034</td><td><span class="name">Design Reviewer</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy · Draw</div></td><td class="cost">4</td><td class="stats">3 / 4 / 0</td><td>Deploy: Draw 1 card and grant an allied active unit 1 Shield.<div class="id">Deploy: Ambil 1 kartu dan berikan 1 Perisai kepada satu unit aktif sekutu.</div></td></tr>
<tr><td class="small">033</td><td><span class="name">Master Calligrapher</span><br><span class="small">Unit · Rare</span><div class="kw">Activate · Repair</div></td><td class="cost">5</td><td class="stats">2 / 5 / 0</td><td>Activate: Repair self for 2 Shield.<div class="id">Aktifkan: Perbaiki diri sendiri sebesar 2 Perisai.</div></td></tr>
<tr><td class="small">027</td><td><span class="name">Lead Architect</span><br><span class="small">Unit · Rare</span><div class="kw">Shield</div></td><td class="cost">5</td><td class="stats">3 / 5 / 2</td><td>Shield 2.<div class="id">Perisai 2.</div></td></tr>
<tr><td class="small">030</td><td><span class="name">Composition Instructor</span><br><span class="small">Unit · Rare</span><div class="kw">Deploy · Repair</div></td><td class="cost">5</td><td class="stats">3 / 6 / 0</td><td>Deploy: Repair self for 3 Shield.<div class="id">Deploy: Perbaiki diri sendiri sebesar 3 Perisai.</div></td></tr>
<tr><td class="small">031</td><td><span class="name">Mural Painter</span><br><span class="small">Unit · Rare</span><div class="kw">Shield · Deploy · Heal</div></td><td class="cost">6</td><td class="stats">3 / 6 / 2</td><td>Shield 2. Deploy: Heal all allied active units for 3 HP.<div class="id">Perisai 2. Deploy: Pulihkan 3 HP kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">045</td><td><span class="name">Master Restoration</span><br><span class="small">Ability · Epic</span><div class="kw">Heal</div></td><td class="cost">5</td><td class="stats">—</td><td>Heal all allied active units for 5 HP. Grant all allied active units 2 Shield.<div class="id">Pulihkan 5 HP kepada semua unit aktif sekutu. Berikan 2 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">046</td><td><span class="name">Decommission Order</span><br><span class="small">Ability · Epic</span></td><td class="cost">5</td><td class="stats">—</td><td>Destroy an enemy active unit. Grant all allied active units 1 Shield.<div class="id">Hancurkan satu unit aktif musuh. Berikan 1 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">047</td><td><span class="name">Eternal Gallery</span><br><span class="small">Protocol · Epic</span><div class="kw">Persistent · Heal</div></td><td class="cost">5</td><td class="stats">—</td><td>Persistent: Heal all allied active units for 3 HP and grant them 2 Shield at the start of each turn.<div class="id">Persisten: Pulihkan 3 HP kepada semua unit aktif sekutu dan berikan 2 Perisai pada awal setiap giliran.</div></td></tr>
<tr><td class="small">042</td><td><span class="name">Conceptual Designer</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy</div></td><td class="cost">5</td><td class="stats">3 / 5 / 0</td><td>Deploy: Grant all allied active units 3 Shield.<div class="id">Deploy: Berikan 3 Perisai kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">041</td><td><span class="name">Exhibition Guard</span><br><span class="small">Unit · Epic</span><div class="kw">Shield · Deploy · Heal</div></td><td class="cost">6</td><td class="stats">3 / 7 / 3</td><td>Shield 3. Deploy: Heal all allied active units for 3 HP.<div class="id">Perisai 3. Deploy: Pulihkan 3 HP kepada semua unit aktif sekutu.</div></td></tr>
<tr><td class="small">044</td><td><span class="name">Chief Inspector</span><br><span class="small">Unit · Epic</span><div class="kw">Deploy</div></td><td class="cost">6</td><td class="stats">4 / 6 / 0</td><td>Deploy: Destroy an enemy active unit.<div class="id">Deploy: Hancurkan satu unit aktif musuh.</div></td></tr>
<tr><td class="small">043</td><td><span class="name">Restoration Director</span><br><span class="small">Unit · Epic</span><div class="kw">Activate · Heal · Repair</div></td><td class="cost">7</td><td class="stats">3 / 7 / 0</td><td>Activate: Heal all allied active units for 3 HP. Repair self for 3 Shield.<div class="id">Aktifkan: Pulihkan 3 HP kepada semua unit aktif sekutu. Perbaiki diri sendiri sebesar 3 Perisai.</div></td></tr>
<tr><td class="small">050</td><td><span class="name">Magnum Opus</span><br><span class="small">Ability · Legendary</span><div class="kw">Heal</div></td><td class="cost">8</td><td class="stats">—</td><td>Heal all allied active units for 6 HP. Grant all allied active units 4 Shield. Draw 2 cards.<div class="id">Pulihkan 6 HP kepada semua unit aktif sekutu. Berikan 4 Perisai kepada semua unit aktif sekutu. Ambil 2 kartu.</div></td></tr>
<tr><td class="small">049</td><td><span class="name">Living Masterpiece</span><br><span class="small">Protocol · Legendary</span><div class="kw">Persistent · Heal</div></td><td class="cost">9</td><td class="stats">—</td><td>Persistent: Heal all allied active units for 4 HP and grant them 3 Shield at the start of each turn.<div class="id">Persisten: Pulihkan 4 HP kepada semua unit aktif sekutu dan berikan 3 Perisai pada awal setiap giliran.</div></td></tr>
<tr><td class="small">048</td><td><span class="name">Director Vasari</span><br><span class="small">Unit · Legendary</span><div class="kw">Shield · Deploy · Activate · Heal · Repair</div></td><td class="cost">9</td><td class="stats">4 / 9 / 3</td><td>Shield 3. Deploy: Heal all allied active units for 4 HP. Activate: Repair self for 3 Shield.<div class="id">Perisai 3. Deploy: Pulihkan 4 HP kepada semua unit aktif sekutu. Aktifkan: Perbaiki diri sendiri sebesar 3 Perisai.</div></td></tr>
</tbody></table>

---

# 15. Glossary

| Term | Meaning |
|---|---|
| **Active** | A front-line socket. Core Active or a Node Active. |
| **Bench** | A reserve socket. Core Bench or a Node Bench. |
| **Battlefield** | The Core, or one Node. Blockers must share it with their target. |
| **Core** | Your life total, 20 durability. |
| **Contested** | A Node both players hold. Worth nothing to either. |
| **Controlled** | A Node you hold and the opponent does not. |
| **Exhausted** | A Unit that has acted. It readies at Upkeep. |
| **NP** | The resource. Starting 20, income 4 + Nodes. |
| **Ready** | A Unit that may act. |
| **Summoning Delay** | A Unit that cannot attack or switch until its next Upkeep. |
| **Socket** | A single board position. |
| **Turn** | Six phases, then the opponent's turn. |

<div class="panel">
<span class="label">A note on the build</span>
This book describes version <b>2026.12.2</b>. If a card's behaviour in your build differs from this page, the card is correct.
</div>
