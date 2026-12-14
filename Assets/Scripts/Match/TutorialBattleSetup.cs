using System;
using System.Collections.Generic;
using Overlink.Core;
using UnityEngine;

namespace Overlink.Match
{
    /// <summary>
    /// Builds the practice board the tutorial teaches on. Every card is placed directly into the socket the
    /// lesson needs: a real opening lineup can only field five Units onto the five Active sockets, so it can
    /// never show a Relay on a Node, a Protocol in the Protocol slot, an empty Node and a contested Node at
    /// the same time.
    /// <para>
    /// The state is a real <see cref="MatchState"/>. Nothing here is a special rule: the board, combat,
    /// Node control and NP all run through the same engine a match uses. It is only the arrangement that is
    /// scripted.
    /// </para>
    /// </summary>
    public static class TutorialBattleSetup
    {
        // Example cards. Ids are the shipped pool's; a missing id falls back to the first card of the same
        // type so a pool reshuffle degrades the example instead of breaking the lesson.
        public const string UnitId = "card_fsti_005";       // Network Technician   3 NP   2/3
        public const string DeployUnitId = "card_fsti_001"; // Lab Intern           1 NP   1/2
        public const string AbilityId = "card_fsti_016";    // Quick Analysis       1 NP
        public const string RelayId = "card_fsti_022";      // Signal Repeater      2 NP
        public const string ProtocolId = "card_fsti_024";   // Batch Download       3 NP
        public const string ShieldUnitId = "card_fpb_004";  // Layout Planner       2 NP   1/3  Shield 1

        public const string BoardCoreId = "card_fsti_002";   // Relay Operator       2 NP   2/2
        public const string BoardBenchId = "card_fsti_003";  // Data Clerk           1 NP   1/1
        public const string BoardNode3Id = "card_fsti_004";  // Frequency Scanner    2 NP   1/3
        public const string BoardProtocolId = "card_fsti_025"; // Network Handshake 2 NP

        public const string EnemyCoreId = "card_frti_003";   // Frame Hauler         2 NP   2/3
        public const string EnemyNode2Id = "card_frti_005";  // Piston Driver        3 NP   4/2
        public const string EnemyNode3Id = "card_frti_006";  // Conveyor Operator    3 NP   3/3

        public const int StartingNP = PlayerState.StartingNP;
        public const int PlayerCoreDurability = PlayerState.StartingCoreDurability;

        /// <summary>
        /// Deliberately low. A direct Core hit is exactly 1 durability, so a full 20-point bar would barely
        /// move and the player would have to take the number on faith.
        /// </summary>
        public const int EnemyCoreDurability = 3;

        public const int NodeOne = 0;
        public const int NodeTwo = 1;
        public const int NodeThree = 2;
        public const int NodeFour = 3;

        public static MatchState Build(IReadOnlyList<CardDefinition> pool)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            var state = new MatchState(seed: 1);
            PlayerState player = state.Players[0];
            PlayerState opponent = state.Players[1];

            // The hand is read before the first play, so the lesson opens in Draw: a tap on a card in Main
            // arms a deployment (or plays an Ability outright), which is not what "read this card" means.
            state.CurrentPhase = TurnPhase.Draw;
            player.CurrentNP = StartingNP;
            opponent.CurrentNP = StartingNP;
            player.CoreDurability = PlayerCoreDurability;
            opponent.CoreDurability = EnemyCoreDurability;

            CardDefinition coreUnit = Find(pool, BoardCoreId, CardType.Unit, "Relay Operator");
            CardDefinition benchUnit = Find(pool, BoardBenchId, CardType.Unit, "Data Clerk");
            CardDefinition nodeThreeUnit = Find(pool, BoardNode3Id, CardType.Unit, "Frequency Scanner");
            CardDefinition boardProtocol = Find(pool, BoardProtocolId, CardType.Protocol, "Network Handshake");
            CardDefinition enemyCore = Find(pool, EnemyCoreId, CardType.Unit, "Frame Hauler");
            CardDefinition enemyNodeTwo = Find(pool, EnemyNode2Id, CardType.Unit, "Piston Driver");
            CardDefinition enemyNodeThree = Find(pool, EnemyNode3Id, CardType.Unit, "Conveyor Operator");

            Place(player, player.Board.CoreActive[0], coreUnit);
            Place(player, player.Board.CoreBench[0], benchUnit);
            // Node 1 stays empty on purpose: the player takes it during the Nodes lesson.
            Place(player, player.Board.NodeActive[NodeThree][0], nodeThreeUnit);
            player.Board.Protocol = new CardInstance(boardProtocol, PlayerIndex.Player);

            Place(opponent, opponent.Board.CoreActive[0], enemyCore);
            Place(opponent, opponent.Board.NodeActive[NodeTwo][0], enemyNodeTwo);
            // The same Node as the player's Node 3 body: contested, so it belongs to neither.
            Place(opponent, opponent.Board.NodeActive[NodeThree][0], enemyNodeThree);

            AddToHand(player, Find(pool, UnitId, CardType.Unit, "Network Technician"));
            AddToHand(player, Find(pool, AbilityId, CardType.Ability, "Quick Analysis"));
            AddToHand(player, Find(pool, RelayId, CardType.Relay, "Signal Repeater"));
            AddToHand(player, Find(pool, ProtocolId, CardType.Protocol, "Batch Download"));
            AddToHand(player, Find(pool, ShieldUnitId, CardType.Unit, "Layout Planner"));
            AddToHand(player, Find(pool, DeployUnitId, CardType.Unit, "Lab Intern"));

            // Filler stacks. Nothing in the lesson draws, but a stray Draw (a phase press, a future step)
            // must not turn the practice board into a Deck-Out.
            CardDefinition playerFiller = Find(pool, DeployUnitId, CardType.Unit, "Lab Intern");
            CardDefinition enemyFiller = Find(pool, EnemyCoreId, CardType.Unit, "Frame Hauler");
            for (int i = 0; i < 10; i++)
            {
                player.Deck.Add(new CardInstance(playerFiller, PlayerIndex.Player));
                opponent.Deck.Add(new CardInstance(enemyFiller, PlayerIndex.Opponent));
            }

            state.RefreshNodeMultipliers();
            return state;
        }

        /// <summary>The live card instance in a player's hand, or null when it is not there.</summary>
        public static CardInstance HandCard(MatchState state, PlayerIndex who, string definitionId)
        {
            if (state == null || string.IsNullOrEmpty(definitionId))
            {
                return null;
            }

            PlayerState player = state.GetPlayer(who);
            for (int i = 0; i < player.Hand.Count; i++)
            {
                if (player.Hand[i].DefinitionId == definitionId)
                {
                    return player.Hand[i];
                }
            }

            return null;
        }

        /// <summary>True when the player's own Active holds a Node and the opponent's does not.</summary>
        public static bool PlayerControlsNode(MatchState state, int nodeIndex)
        {
            return state != null && state.ControlsNode(PlayerIndex.Player, nodeIndex);
        }

        static void Place(PlayerState owner, BoardSlot slot, CardDefinition definition)
        {
            var card = new CardInstance(definition, owner.Index);
            card.SetReady();
            slot.Card = card;
        }

        static void AddToHand(PlayerState player, CardDefinition definition)
        {
            player.Hand.Add(new CardInstance(definition, player.Index));
        }

        static CardDefinition Find(IReadOnlyList<CardDefinition> pool, string id, CardType type, string label)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                CardDefinition card = pool[i];
                if (card != null && card.Id == id)
                {
                    return card;
                }
            }

            for (int i = 0; i < pool.Count; i++)
            {
                CardDefinition card = pool[i];
                if (card != null && card.Type == type)
                {
                    Debug.LogWarning($"[Tutorial] {id} is not in the card pool; using {card.Id} as the {label} example.");
                    return card;
                }
            }

            Debug.LogError($"[Tutorial] No {type} card is available for the {label} example ({id}).");
            return new CardDefinition
            {
                Id = id,
                Name = label,
                Type = type,
                Cost = 1,
                Atk = type == CardType.Unit ? 1 : 0,
                Hp = type == CardType.Unit ? 1 : 0,
                Shield = 0,
            };
        }
    }
}
