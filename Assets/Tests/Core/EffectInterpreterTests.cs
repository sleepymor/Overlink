using NUnit.Framework;
using Overlink.Core;
using System.Collections.Generic;

namespace Overlink.Core.Tests
{
    [TestFixture]
    public sealed class EffectInterpreterTests
    {
        [Test]
        public void EffectInterpreter_Resolve_NullEffects_IsNoOp()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);

            interp.Resolve(null, PlayerIndex.Player, null, "[Effect]");

            Assert.AreEqual(0, state.EventLog.Count);
        }

        [Test]
        public void EffectInterpreter_DealDamage_ReducesTargetHp()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var source = new CardInstance(CreateTestCardDefinition("s", "Source", CardType.Unit), PlayerIndex.Player);
            var targetDef = CreateTestCardDefinition("t", "Target", CardType.Unit);
            targetDef.Hp = 5;
            var target = new CardInstance(targetDef, PlayerIndex.Opponent);

            state.Players[0].Board.CoreActive[0].Card = source;
            state.Players[1].Board.CoreActive[0].Card = target;

            interp.Resolve(source, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.DealDamage, TargetKind.EnemyActive, 3) },
                "Ability Test");

            Assert.AreEqual(2, target.CurrentHp);
            Assert.AreEqual(1, state.EventLog.Count);
        }

        [Test]
        public void EffectInterpreter_Heal_RestoresHp()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var targetDef = CreateTestCardDefinition("t", "Target", CardType.Unit);
            targetDef.Hp = 5;
            var target = new CardInstance(targetDef, PlayerIndex.Player);
            target.TakeDamage(3);

            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Heal, TargetKind.Self, 2) },
                "Heal");

            Assert.AreEqual(4, target.CurrentHp);
        }

        [Test]
        public void EffectInterpreter_Draw_AddsCardsToHand()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var player = state.Players[0];
            var definition = CreateTestCardDefinition("d", "Draw Card", CardType.Unit);
            player.Deck.Add(new CardInstance(definition, PlayerIndex.Player));
            player.Deck.Add(new CardInstance(definition, PlayerIndex.Player));
            player.Deck.Add(new CardInstance(definition, PlayerIndex.Player));

            interp.Resolve(null, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Draw, TargetKind.Commander, 2) },
                "Draw");

            Assert.AreEqual(2, player.Hand.Count);
        }

        [Test]
        public void EffectInterpreter_GainNP_IncreasesNPUpToCap()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var player = state.Players[0];
            player.CurrentNP = 29;

            interp.Resolve(null, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.GainNP, TargetKind.Self, 5) },
                "GainNP");

            Assert.AreEqual(PlayerState.MaxNP, player.CurrentNP);
        }

        [Test]
        public void EffectInterpreter_Buff_IncreasesAtkAndHp()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var targetDef = CreateTestCardDefinition("t", "Target", CardType.Unit);
            targetDef.Atk = 2;
            targetDef.Hp = 2;
            var target = new CardInstance(targetDef, PlayerIndex.Player);
            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Buff, TargetKind.AllAlliedActive, 1, 1) },
                "Buff");

            Assert.AreEqual(3, target.CurrentAtk);
            Assert.AreEqual(3, target.CurrentHp);
        }

        [Test]
        public void EffectInterpreter_Debuff_DecreasesAtkAndHp()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var targetDef = CreateTestCardDefinition("t", "Target", CardType.Unit);
            targetDef.Atk = 3;
            targetDef.Hp = 3;
            var target = new CardInstance(targetDef, PlayerIndex.Player);
            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Debuff, TargetKind.EnemyActive, 1, 1) },
                "Debuff");

            Assert.AreEqual(2, target.CurrentAtk);
            Assert.AreEqual(2, target.CurrentHp);
        }

        [Test]
        public void EffectInterpreter_GrantShield_AddsShield()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var target = new CardInstance(CreateTestCardDefinition("t", "Target", CardType.Unit), PlayerIndex.Player);
            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.GrantShield, TargetKind.Self, 3) },
                "Shield");

            Assert.AreEqual(3, target.CurrentShield);
        }

        [Test]
        public void EffectInterpreter_Destroy_KillsTarget()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var target = new CardInstance(CreateTestCardDefinition("t", "Target", CardType.Unit), PlayerIndex.Player);
            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Destroy, TargetKind.EnemyActive) },
                "Destroy");

            Assert.IsFalse(target.IsAlive());
        }

        [Test]
        public void EffectInterpreter_Exhaust_MarksTargetExhausted()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var target = new CardInstance(CreateTestCardDefinition("t", "Target", CardType.Unit), PlayerIndex.Player) { State = UnitState.Ready };
            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Exhaust, TargetKind.EnemyActive) },
                "Exhaust");

            Assert.AreEqual(UnitState.Exhausted, target.State);
        }

        [Test]
        public void EffectInterpreter_AddKeyword_LogsNotResolvable()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var source = new CardInstance(CreateTestCardDefinition("s", "Source", CardType.Unit), PlayerIndex.Player);
            state.Players[0].Board.CoreActive[0].Card = source;

            interp.Resolve(source, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.AddKeyword, TargetKind.AlliedActive) },
                "AddKeyword");

            Assert.AreEqual(1, state.EventLog.Count);
            Assert.IsTrue(state.EventLog[0].Contains("not resolvable"));
        }

        [Test]
        public void EffectInterpreter_PreventBlock_MarksCannotBeBlocked()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var target = new CardInstance(CreateTestCardDefinition("t", "Target", CardType.Unit), PlayerIndex.Player);
            state.Players[0].Board.CoreActive[0].Card = target;

            interp.Resolve(target, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.PreventBlock, TargetKind.EnemyActive) },
                "PreventBlock");

            Assert.IsTrue(target.CannotBeBlocked);
        }

        [Test]
        public void EffectInterpreter_Repair_RepairsCoreUpToMax()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var player = state.Players[0];
            player.TakeDamage(15);

            interp.Resolve(null, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Repair, TargetKind.Self, 100) },
                "Repair");

            Assert.AreEqual(PlayerState.StartingCoreDurability, player.CoreDurability);
        }

        [Test]
        public void EffectInterpreter_Summon_SkipsWhenNoResolver()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var player = state.Players[0];

            interp.Resolve(null, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Summon, TargetKind.AlliedActive, referenceId: "card_fsti_001") },
                "Summon");

            Assert.AreEqual(0, player.Board.GetAllUnits(PlayerIndex.Player).Count);
            Assert.AreEqual(1, state.EventLog.Count);
            Assert.IsTrue(state.EventLog[0].Contains("no definition"));
        }

        [Test]
        public void EffectInterpreter_Summon_PlacesUnitWhenResolverProvided()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var player = state.Players[0];
            interp.CardResolver = id => CreateTestCardDefinition(id, "Summoned", CardType.Unit);

            interp.Resolve(null, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Summon, TargetKind.AlliedActive, referenceId: "card_fsti_001") },
                "Summon");

            Assert.AreEqual(1, player.Board.GetAllUnits(PlayerIndex.Player).Count);
        }

        [Test]
        public void EffectInterpreter_Move_BenchToActive()
        {
            var state = new MatchState();
            var interp = new EffectInterpreter(state);
            var player = state.Players[0];
            var unit = new CardInstance(CreateTestCardDefinition("u", "Unit", CardType.Unit), PlayerIndex.Player) { State = UnitState.Ready };
            player.Board.CoreBench[0].Card = unit;

            interp.Resolve(unit, PlayerIndex.Player,
                new List<EffectDescriptor> { new EffectDescriptor(EffectType.Move, TargetKind.AlliedActive) },
                "Move");

            Assert.IsTrue(player.Board.CoreActive[0].IsOccupied());
            Assert.AreSame(unit, player.Board.CoreActive[0].Card);
            Assert.IsFalse(player.Board.CoreBench[0].IsOccupied());
        }

        private CardDefinition CreateTestCardDefinition(string id, string name, CardType type = CardType.Unit)
        {
            return new CardDefinition
            {
                Id = id,
                Name = name,
                Faction = Faction.Fsti,
                Rarity = Rarity.Common,
                Type = type,
                Cost = 1,
                Atk = 1,
                Hp = 1,
                Shield = 0
            };
        }
    }
}