using System;

namespace Overlink.Match
{
    /// <summary>
    /// What has to happen on the board before the step's NEXT button unlocks. The tutorial is deliberately
    /// gated: a player who only clicked through would learn the words, not the table.
    /// </summary>
    public enum TutorialGate
    {
        /// <summary>Nothing to do but read and continue.</summary>
        Continue,

        /// <summary>Tap each of the example cards in hand.</summary>
        ReadCards,

        /// <summary>Tap each numbered callout drawn over the inspected card.</summary>
        TapCallouts,

        /// <summary>Click each named object on the battlefield.</summary>
        BoardHits,

        /// <summary>Put a card into Node 1's Active socket, so the Node becomes the player's.</summary>
        NodeTaken,

        /// <summary>Play the example Ability from hand.</summary>
        AbilityPlayed,

        /// <summary>Walk all six turn phases with the NEXT PHASE button.</summary>
        PhasesSeen,

        /// <summary>Strike the enemy Core and watch its durability fall.</summary>
        CoreStruck,
    }

    /// <summary>Which screen edge the coach panel occupies for a step.</summary>
    public enum TutorialDock
    {
        Left,
        Right,
        Top,
        Bottom,
        Center,
    }

    /// <summary>One page of the battle walkthrough.</summary>
    public sealed class TutorialBattleStep
    {
        public readonly string Title;
        public readonly string Body;
        public readonly TutorialGate Gate;
        public readonly TutorialDock Dock;

        /// <summary>
        /// Gate payload. Card ids for <see cref="TutorialGate.ReadCards"/>, callout keys for
        /// <see cref="TutorialGate.TapCallouts"/>, and <see cref="BoardHit.Describe"/> strings for
        /// <see cref="TutorialGate.BoardHits"/>.
        /// </summary>
        public readonly string[] Required;

        /// <summary>The card held up in the reader while a callout step runs, or null.</summary>
        public readonly string FocusCardId;

        /// <summary>True only for the phase walk, which shows the six-phase track.</summary>
        public readonly bool ShowsPhaseTrack;

        public TutorialBattleStep(string title, string body, TutorialGate gate,
            TutorialDock dock = TutorialDock.Left, string[] required = null,
            string focusCardId = null, bool showsPhaseTrack = false)
        {
            Title = title;
            Body = body;
            Gate = gate;
            Dock = dock;
            Required = required ?? Array.Empty<string>();
            FocusCardId = focusCardId;
            ShowsPhaseTrack = showsPhaseTrack;
        }
    }

    /// <summary>
    /// The lesson, written from the code rather than from a design document: the four card types in
    /// <c>CardType</c>, the slot contract in <c>BoardSlot.CanHost</c>, the NP figures in
    /// <c>PlayerState</c> and <c>MatchState</c>, the six phases in <c>TurnPhase</c>, and the Core strike in
    /// <c>MatchEngine</c>. Card ability text is not taught here; the cards print it themselves.
    /// </summary>
    public static class TutorialBattleContent
    {
        public const int PhaseStepCount = 6;

        public static readonly TutorialBattleStep[] Steps =
        {
            new TutorialBattleStep(
                "WELCOME TO OVERLINK",
                "Overlink is a card battle over a shared battlefield. Each player has a Core, four Nodes are " +
                "contested between them, and each side has one Protocol slot.\n\n" +
                "You win by destroying the enemy Core, by holding three Nodes at the start of your turn, by " +
                "making the opponent run out of cards, or when they concede.\n\n" +
                "This is a practice board. Tap, drag and click where the lesson asks; nothing here touches " +
                "your account or your collection.",
                TutorialGate.Continue, TutorialDock.Center),

            new TutorialBattleStep(
                "YOUR CARDS",
                "Your hand holds four kinds of card.\n\n" +
                "<b>UNIT</b> — takes a Core or Node socket and fights. Only Units have ATK, HP and Shield.\n" +
                "<b>RELAY</b> — takes a Node socket only. It holds ground but never attacks.\n" +
                "<b>PROTOCOL</b> — takes your single Protocol slot and resolves its effect.\n" +
                "<b>ABILITY</b> — resolves once and takes no socket at all.\n\n" +
                "Tap each of the four example cards to read it.",
                TutorialGate.ReadCards, TutorialDock.Left,
                new[]
                {
                    TutorialBattleSetup.UnitId,
                    TutorialBattleSetup.AbilityId,
                    TutorialBattleSetup.RelayId,
                    TutorialBattleSetup.ProtocolId,
                }),

            new TutorialBattleStep(
                "COST, ATK AND HP",
                "A Unit prints the numbers it fights with.\n\n" +
                "<b>COST</b> (the gem in the top-left corner) — the NP you pay to play it.\n" +
                "<b>ATK</b> (the bar at the bottom of the frame) — the damage it deals.\n" +
                "<b>HP</b> (the plate on the left of the name) — the damage it can take before it dies.\n\n" +
                "Only Units print these. Relays, Protocols and Abilities have no combat numbers.\n\n" +
                "Tap each number on the card to continue.",
                TutorialGate.TapCallouts, TutorialDock.Left,
                new[] { "Cost", "Atk", "Hp" },
                TutorialBattleSetup.UnitId),

            new TutorialBattleStep(
                "SHIELD",
                "<b>SHIELD</b> (the plate on the right of the name) is the last combat number. Damage takes " +
                "Shield before it takes HP, so a 1-Shield Unit survives one more hit than its HP alone " +
                "suggests.\n\n" +
                "This example is a Frontier Planning Bureau Unit. Their identity is built around Shield, " +
                "HP and Repair, but any faction can print it.\n\n" +
                "Tap the shield on the card.",
                TutorialGate.TapCallouts, TutorialDock.Left,
                new[] { "Shield" },
                TutorialBattleSetup.ShieldUnitId),

            new TutorialBattleStep(
                "THE BATTLEFIELD",
                "Each side has a Core: one <b>Core Active</b> in front and four <b>Core Bench</b> slots behind " +
                "it. Only Units may stand in either.\n" +
                "The battlefield also has four Nodes. A Node has one Active and two Bench sockets per player, " +
                "and can hold Units or Relays.\n" +
                "Your single <b>Protocol</b> slot stands beside the Core. Abilities take no socket at all.\n\n" +
                "Click your Core, then Node 1, then your Protocol slot.",
                TutorialGate.BoardHits, TutorialDock.Left,
                new[] { "YOUR CORE", "NODE 1", "YOUR PROTOCOL" }),

            new TutorialBattleStep(
                "ACTIVE AND BENCH",
                "An <b>Active</b> socket is the front line: only what stands there attacks, is attacked, " +
                "blocks, holds a Node and can use an Activate skill.\n\n" +
                "A <b>Bench</b> socket is reserve. Benched cards cannot attack, be attacked or block. When " +
                "an Active dies, a Bench card behind it is promoted into the empty socket.\n\n" +
                "During Combat you may Retreat: swap your Active with one of its Bench units for 1 NP. Both " +
                "end Exhausted.\n\n" +
                "Click your Core Active unit, then the unit on your Core Bench.",
                TutorialGate.BoardHits, TutorialDock.Left,
                new[] { "YOUR CORE ACTIVE", "YOUR CORE BENCH 1" }),

            new TutorialBattleStep(
                "NODES",
                "A Node is yours only while your card stands in its Active socket and the opponent has none " +
                "there. If both sides stand there, the Node is contested and belongs to neither.\n\n" +
                "On this board Node 2 is the opponent's, Node 3 is contested and Node 1 is empty. Each Node " +
                "also carries its own bonus; clicking one reads it.\n\n" +
                "Click Node 1, then Node 2.",
                TutorialGate.BoardHits, TutorialDock.Left,
                new[] { "NODE 1", "NODE 2" }),

            new TutorialBattleStep(
                "TAKE NODE 1",
                "Drop a Unit from your hand onto Node 1's Active socket.\n\n" +
                "That is what control means: a card in the Node's Active socket with no enemy Active beside " +
                "it. The moment it lands, Node 1 turns to your colour and will pay you NP at your next " +
                "Upkeep.\n\n" +
                "While you hold it, Node 1 also gives your Core Active +1 ATK. Node 2 gives +1 HP, Node 3 " +
                "grants First Strike, and Node 4 draws a card on a kill.",
                TutorialGate.NodeTaken, TutorialDock.Left),

            new TutorialBattleStep(
                "NP",
                "NP is the currency. You start with 20. At each of your Upkeeps you gain 4, plus 1 for every " +
                "Node you control, up to a cap of 30 — or 40 while you hold three Nodes. Losing the coin flip " +
                "adds 1 to your opening NP.\n\n" +
                "Cards cost their printed Cost. An attack and a Retreat each cost 1 NP.\n\n" +
                "Tap the Ability in your hand. It costs 1 NP, and the meter in the corner will drop.",
                TutorialGate.AbilityPlayed, TutorialDock.Left,
                new[] { TutorialBattleSetup.AbilityId }),

            new TutorialBattleStep(
                "THE TURN",
                "Every turn runs through six phases in order:\n\n" +
                "<b>UPKEEP</b> — your units ready, you gain NP, and Node Domination is checked.\n" +
                "<b>DRAW</b> — you draw one card. The opening turn skips it.\n" +
                "<b>MAIN</b> — you play cards. Cards may only be played here.\n" +
                "<b>COMBAT</b> — your Actives attack or Retreat, 1 NP each.\n" +
                "<b>END</b> — nothing automatic; leaving Main or Combat ends the phase.\n" +
                "<b>CLEANUP</b> — the turn passes to the opponent.\n\n" +
                "Press NEXT PHASE to walk all six.",
                TutorialGate.PhasesSeen, TutorialDock.Left,
                showsPhaseTrack: true),

            new TutorialBattleStep(
                "COMBAT AND THE CORE",
                "Only a Unit in the Core Active may strike the enemy Core directly, and an unblocked Core " +
                "hit always removes exactly 1 durability, whatever the attacker's ATK.\n\n" +
                "Both Cores start at 20. At 0, that player loses. This practice Core starts lower so you can " +
                "see the number move.\n\n" +
                "Click your Core Active unit, then the enemy Core plate.",
                TutorialGate.CoreStruck, TutorialDock.Left),

            new TutorialBattleStep(
                "THAT IS THE BATTLE",
                "Remember the four wins: the enemy Core at 0, three Nodes at your Upkeep, the opponent with " +
                "no cards left to draw, or their concession.\n\n" +
                "A legal deck is 30 to 40 cards, at most 3 copies of any card, and one faction. Build it in " +
                "the Binder, then take it to a match.\n\n" +
                "Tap FINISH or SKIP TUTORIAL. Either one records the tutorial as complete.",
                TutorialGate.Continue, TutorialDock.Center),
        };

        /// <summary>The one-line explanation shown beside the phase track as the player walks it.</summary>
        public static string PhaseBlurb(Overlink.Core.TurnPhase phase)
        {
            switch (phase)
            {
                case Overlink.Core.TurnPhase.Upkeep:
                    return "Your units ready and you gain NP.";
                case Overlink.Core.TurnPhase.Draw:
                    return "You draw one card. The opening turn skips it.";
                case Overlink.Core.TurnPhase.Main:
                    return "Play cards. Cards may only be played here.";
                case Overlink.Core.TurnPhase.Combat:
                    return "Attack or Retreat with your Actives, 1 NP each.";
                case Overlink.Core.TurnPhase.End:
                    return "Nothing automatic; the phase is leaving your control.";
                case Overlink.Core.TurnPhase.Cleanup:
                    return "The turn passes to the opponent.";
                default:
                    return string.Empty;
            }
        }
    }
}
