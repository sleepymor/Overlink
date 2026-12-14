using System.Collections.Generic;
using NUnit.Framework;
using Overlink.Core;

namespace Overlink.Match.Tests
{
    /// <summary>
    /// The practice board is the lesson's evidence: every page assumes a specific socket, a specific hand
    /// and a specific Core number. These assert the shape the director's page preparation relies on, and
    /// that the two actions the lesson asks for actually work through the real engine.
    /// </summary>
    public class TutorialBattleTests
    {
        [Test]
        public void PracticeBoard_HasTheLessonShape()
        {
            MatchState state = TutorialBattleSetup.Build(Pool());
            PlayerState player = state.Players[0];
            PlayerState opponent = state.Players[1];

            Assert.AreEqual(TurnPhase.Draw, state.CurrentPhase, "the card pages read before anything is playable");
            Assert.AreEqual(PlayerIndex.Player, state.ActivePlayer);
            Assert.AreEqual(TutorialBattleSetup.StartingNP, player.CurrentNP);
            Assert.AreEqual(TutorialBattleSetup.PlayerCoreDurability, player.CoreDurability);
            Assert.AreEqual(TutorialBattleSetup.EnemyCoreDurability, opponent.CoreDurability);

            Assert.AreEqual(TutorialBattleSetup.BoardCoreId, player.Board.CoreActive[0].Card.DefinitionId);
            Assert.AreEqual(TutorialBattleSetup.BoardBenchId, player.Board.CoreBench[0].Card.DefinitionId);
            Assert.AreEqual(TutorialBattleSetup.BoardNode3Id, player.Board.NodeActive[TutorialBattleSetup.NodeThree][0].Card.DefinitionId);
            Assert.AreEqual(TutorialBattleSetup.BoardProtocolId, player.Board.Protocol.DefinitionId);

            // Node 1 is the socket the player fills; Node 2 is the opponent's; Node 3 is contested.
            Assert.IsTrue(player.Board.NodeActive[TutorialBattleSetup.NodeOne][0].IsFree(),
                "Node 1 must start empty or the take-the-node page has nothing to do");
            Assert.AreEqual(TutorialBattleSetup.EnemyNode2Id,
                opponent.Board.NodeActive[TutorialBattleSetup.NodeTwo][0].Card.DefinitionId);
            Assert.AreEqual(TutorialBattleSetup.EnemyNode3Id,
                opponent.Board.NodeActive[TutorialBattleSetup.NodeThree][0].Card.DefinitionId);

            Assert.IsFalse(state.ControlsNode(PlayerIndex.Player, TutorialBattleSetup.NodeOne));
            Assert.IsTrue(state.ControlsNode(PlayerIndex.Opponent, TutorialBattleSetup.NodeTwo));
            Assert.IsFalse(state.ControlsNode(PlayerIndex.Player, TutorialBattleSetup.NodeThree),
                "both sides stand there, so Node 3 is contested");
            Assert.IsFalse(state.ControlsNode(PlayerIndex.Opponent, TutorialBattleSetup.NodeThree));

            string[] hand =
            {
                TutorialBattleSetup.UnitId,
                TutorialBattleSetup.AbilityId,
                TutorialBattleSetup.RelayId,
                TutorialBattleSetup.ProtocolId,
                TutorialBattleSetup.ShieldUnitId,
                TutorialBattleSetup.DeployUnitId,
            };
            for (int i = 0; i < hand.Length; i++)
            {
                Assert.IsNotNull(TutorialBattleSetup.HandCard(state, PlayerIndex.Player, hand[i]),
                    "the hand is missing " + hand[i] + ", which a page points at");
            }

            Assert.GreaterOrEqual(player.Deck.Count, 10, "a stray draw must not deck the practice player out");
            Assert.GreaterOrEqual(opponent.Deck.Count, 10);
        }

        [Test]
        public void PracticeBoard_PutsEveryCardInALegalSocket()
        {
            MatchState state = TutorialBattleSetup.Build(Pool());
            for (int side = 0; side < 2; side++)
            {
                Board board = state.Players[side].Board;
                AssertHosts(board.CoreActive[0]);
                AssertHosts(board.CoreBench[0]);
                for (int node = 0; node < Board.NodeCount; node++)
                {
                    AssertHosts(board.NodeActive[node][0]);
                }
                if (board.Protocol != null)
                {
                    Assert.AreEqual(CardType.Protocol, board.Protocol.Definition.Type);
                }
            }

            Assert.IsNotNull(state.Players[0].Board.Protocol, "the player's Protocol slot is the one the battle page reads");
        }

        [Test]
        public void DeployingTheExampleUnit_TakesNodeOne()
        {
            IReadOnlyList<CardDefinition> pool = Pool();
            MatchState state = TutorialBattleSetup.Build(pool);
            var engine = new MatchEngine(state, pool);
            state.CurrentPhase = TurnPhase.Main;

            CardInstance deploy = TutorialBattleSetup.HandCard(state, PlayerIndex.Player, TutorialBattleSetup.DeployUnitId);
            Assert.IsNotNull(deploy);
            int npBefore = state.Players[0].CurrentNP;

            CommandResult result = engine.ExecuteCommand(new PlayCardCommand(
                PlayerIndex.Player, deploy.InstanceId, SlotType.NodeActive, 0, TutorialBattleSetup.NodeOne));

            Assert.AreEqual(CommandResult.Success, result);
            Assert.IsTrue(state.ControlsNode(PlayerIndex.Player, TutorialBattleSetup.NodeOne),
                "an Active body with no enemy Active is what control means");
            Assert.AreEqual(npBefore - deploy.Definition.Cost, state.Players[0].CurrentNP);
        }

        [Test]
        public void TheExampleAbility_IsAffordableAndSpendsNP()
        {
            IReadOnlyList<CardDefinition> pool = Pool();
            MatchState state = TutorialBattleSetup.Build(pool);
            var engine = new MatchEngine(state, pool);
            state.CurrentPhase = TurnPhase.Main;

            CardInstance ability = TutorialBattleSetup.HandCard(state, PlayerIndex.Player, TutorialBattleSetup.AbilityId);
            Assert.IsNotNull(ability);
            int npBefore = state.Players[0].CurrentNP;

            CommandResult result = engine.ExecuteCommand(new PlayCardCommand(
                PlayerIndex.Player, ability.InstanceId, SlotType.CoreActive, 0));

            Assert.AreEqual(CommandResult.Success, result);
            Assert.Less(state.Players[0].CurrentNP, npBefore);
        }

        [Test]
        public void ThePracticeCombatStep_StrikesTheEnemyCoreForExactlyOne()
        {
            IReadOnlyList<CardDefinition> pool = Pool();
            MatchState state = TutorialBattleSetup.Build(pool);
            var engine = new MatchEngine(state, pool);

            int guard = 0;
            while (state.CurrentPhase != TurnPhase.Combat && guard++ < 8)
            {
                Assert.AreEqual(CommandResult.Success,
                    engine.ExecuteCommand(new PassPhaseCommand(PlayerIndex.Player)));
            }
            Assert.AreEqual(TurnPhase.Combat, state.CurrentPhase);

            CardInstance attacker = state.Players[0].Board.CoreActive[0].Card;
            Assert.IsNotNull(attacker);
            attacker.SetReady();
            int durabilityBefore = state.Players[1].CoreDurability;

            CommandResult result = engine.ExecuteCommand(new DeclareAttackCommand(
                PlayerIndex.Player, attacker.InstanceId, -1));

            Assert.AreEqual(CommandResult.Success, result);
            Assert.AreEqual(durabilityBefore - 1, state.Players[1].CoreDurability,
                "an unblocked direct Core hit removes exactly one durability");
            Assert.AreEqual(UnitState.Exhausted, attacker.State);
        }

        [Test]
        public void TheLesson_CoversTheRequestedPagesInOrder()
        {
            TutorialBattleStep[] steps = TutorialBattleContent.Steps;
            Assert.AreEqual(12, steps.Length);
            Assert.AreEqual(TutorialGate.Continue, steps[0].Gate);
            Assert.AreEqual(TutorialGate.ReadCards, steps[1].Gate);
            Assert.AreEqual(TutorialGate.TapCallouts, steps[2].Gate);
            Assert.AreEqual(TutorialGate.TapCallouts, steps[3].Gate);
            Assert.AreEqual(TutorialGate.BoardHits, steps[4].Gate);
            Assert.AreEqual(TutorialGate.BoardHits, steps[5].Gate);
            Assert.AreEqual(TutorialGate.BoardHits, steps[6].Gate);
            Assert.AreEqual(TutorialGate.NodeTaken, steps[7].Gate);
            Assert.AreEqual(TutorialGate.AbilityPlayed, steps[8].Gate);
            Assert.AreEqual(TutorialGate.PhasesSeen, steps[9].Gate);
            Assert.IsTrue(steps[9].ShowsPhaseTrack);
            Assert.AreEqual(TutorialGate.CoreStruck, steps[10].Gate);
            Assert.AreEqual(TutorialGate.Continue, steps[11].Gate);

            for (int i = 0; i < steps.Length; i++)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(steps[i].Title), "step " + i + " has no title");
                Assert.IsFalse(string.IsNullOrWhiteSpace(steps[i].Body), "step " + i + " has no body");
            }

            Assert.AreEqual(6, TutorialBattleContent.PhaseStepCount);
        }

        [Test]
        public void EveryPhase_HasAWalkthroughLine()
        {
            foreach (TurnPhase phase in System.Enum.GetValues(typeof(TurnPhase)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(TutorialBattleContent.PhaseBlurb(phase)),
                    "the phase track has no explanation for " + phase);
            }
        }

        static void AssertHosts(BoardSlot slot)
        {
            if (slot == null || slot.IsFree()) return;
            Assert.IsTrue(slot.CanHost(slot.Card.Definition.Type),
                slot.Card.Definition.Id + " cannot be hosted by " + slot.Type);
        }

        /// <summary>A pool with exactly the ids the practice board names, so a missing id is a test failure.</summary>
        static IReadOnlyList<CardDefinition> Pool()
        {
            return new List<CardDefinition>
            {
                Card(TutorialBattleSetup.UnitId, CardType.Unit, 3, 2, 3, 0),
                Card(TutorialBattleSetup.DeployUnitId, CardType.Unit, 1, 1, 2, 0),
                Card(TutorialBattleSetup.AbilityId, CardType.Ability, 1, 0, 0, 0),
                Card(TutorialBattleSetup.RelayId, CardType.Relay, 2, 0, 0, 0),
                Card(TutorialBattleSetup.ProtocolId, CardType.Protocol, 3, 0, 0, 0),
                Card(TutorialBattleSetup.ShieldUnitId, CardType.Unit, 2, 1, 3, 1),
                Card(TutorialBattleSetup.BoardCoreId, CardType.Unit, 2, 2, 2, 0),
                Card(TutorialBattleSetup.BoardBenchId, CardType.Unit, 1, 1, 1, 0),
                Card(TutorialBattleSetup.BoardNode3Id, CardType.Unit, 2, 1, 3, 0),
                Card(TutorialBattleSetup.BoardProtocolId, CardType.Protocol, 2, 0, 0, 0),
                Card(TutorialBattleSetup.EnemyCoreId, CardType.Unit, 2, 2, 3, 0),
                Card(TutorialBattleSetup.EnemyNode2Id, CardType.Unit, 3, 4, 2, 0),
                Card(TutorialBattleSetup.EnemyNode3Id, CardType.Unit, 3, 3, 3, 0),
            };
        }

        static CardDefinition Card(string id, CardType type, int cost, int atk, int hp, int shield)
        {
            return new CardDefinition
            {
                Id = id,
                Name = id,
                Type = type,
                Cost = cost,
                Atk = atk,
                Hp = hp,
                Shield = shield,
                Rarity = Rarity.Common,
                Faction = Faction.Fsti,
            };
        }
    }
}
