using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Overlink.Core;

namespace Overlink.Core.Tests
{
    /// <summary>
    /// Loads the MVP card pool from <see cref="CardPoolJsonPath"/> and registers it with
    /// <see cref="MvpCardLibrary"/> so that <see cref="MvpCardLibraryTests"/> and
    /// <see cref="DeckValidatorTests"/> can run under <c>dotnet test</c> (where Unity's
    /// <see cref="CardLibraryBootstrap"/> does not run).
    /// </summary>
    public static class CardPoolTestHelper
    {
        private const string RelativeJsonPath = "../../../../Tools/mneme-review/card_pool.json";

        public static void RegisterMvpCardPool()
        {
            if (MvpCardLibrary.IsRegistered) return;

            var jsonPath = ResolveJsonPath();
            var json = File.ReadAllText(jsonPath);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var cards = new List<CardDefinition>();
            foreach (var cardEl in root.GetProperty("cards").EnumerateArray())
            {
                cards.Add(ParseCard(cardEl));
            }

            MvpCardLibrary.Register(cards);
        }

        private static string ResolveJsonPath()
        {
            // Running from Assets/Tests/Core/ (dotnet test working directory): 3 levels up to repo root.
            var fromWorkDir = Path.Combine(Directory.GetCurrentDirectory(), "../../../Tools/mneme-review/card_pool.json");
            if (File.Exists(fromWorkDir)) return fromWorkDir;

            // Running from output dir (Assets/Tests/Core/bin/Debug/net6.0/): 6 levels up to repo root.
            var fromOutputDir = Path.Combine(AppContext.BaseDirectory, "../../../../../../Tools/mneme-review/card_pool.json");
            if (File.Exists(fromOutputDir)) return fromOutputDir;

            throw new FileNotFoundException($"Cannot find card pool JSON. Tried {fromWorkDir} and {fromOutputDir}");
        }

        private static CardDefinition ParseCard(JsonElement el)
        {
            var effects = ParseEffects(el.GetProperty("effects"));
            return new CardDefinition
            {
                Id = el.GetProperty("id").GetString()!,
                Name = el.GetProperty("name").GetString()!,
                Faction = ParseFaction(el.GetProperty("faction").GetString()!),
                Rarity = ParseRarity(el.GetProperty("rarity").GetString()!),
                Type = ParseCardType(el.GetProperty("type").GetString()!),
                Cost = el.GetProperty("cost").GetInt32(),
                Atk = el.GetProperty("atk").GetInt32(),
                Hp = el.GetProperty("hp").GetInt32(),
                Shield = el.GetProperty("shield").GetInt32(),
                Keywords = ParseKeywords(el.GetProperty("keywords")),
                AbilityText = el.GetProperty("abilityText").GetString() ?? string.Empty,
                DesignNote = el.GetProperty("designNote").GetString() ?? string.Empty,
                Effects = effects,
                ArtPath = el.GetProperty("artPath").GetString() ?? string.Empty,
            };
        }

        private static List<EffectDescriptor> ParseEffects(JsonElement effectsEl)
        {
            var effects = new List<EffectDescriptor>();
            foreach (var ef in effectsEl.EnumerateArray())
            {
                effects.Add(new EffectDescriptor(
                    ParseEffectType(ef.GetProperty("type").GetString()!),
                    ParseTargetKind(ef.GetProperty("target").GetString()!),
                    ef.GetProperty("amount").GetInt32(),
                    ef.GetProperty("amount2").GetInt32(),
                    ef.GetProperty("duration").GetInt32(),
                    ef.GetProperty("referenceId").ValueKind == JsonValueKind.Null ? null : ef.GetProperty("referenceId").GetString(),
                    ef.GetProperty("fast").GetBoolean()
                ));
            }
            return effects;
        }

        private static EffectType ParseEffectType(string token) => token switch
        {
            "DealDamage" => EffectType.DealDamage,
            "DealAoEDamage" => EffectType.DealAoEDamage,
            "Heal" => EffectType.Heal,
            "Draw" => EffectType.Draw,
            "GainNP" => EffectType.GainNP,
            "Buff" => EffectType.Buff,
            "Debuff" => EffectType.Debuff,
            "GrantShield" => EffectType.GrantShield,
            "Destroy" => EffectType.Destroy,
            "Summon" => EffectType.Summon,
            "Move" => EffectType.Move,
            "Exhaust" => EffectType.Exhaust,
            "AddKeyword" => EffectType.AddKeyword,
            "SwitchPosition" => EffectType.SwitchPosition,
            "PreventBlock" => EffectType.PreventBlock,
            "Repair" => EffectType.Repair,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, "Unknown effect type")
        };

        private static TargetKind ParseTargetKind(string token) => token switch
        {
            "Self" => TargetKind.Self,
            "Commander" => TargetKind.Commander,
            "EnemyCommander" => TargetKind.EnemyCommander,
            "AlliedActive" => TargetKind.AlliedActive,
            "EnemyActive" => TargetKind.EnemyActive,
            "AllAlliedActive" => TargetKind.AllAlliedActive,
            "AllEnemyActive" => TargetKind.AllEnemyActive,
            "Node" => TargetKind.Node,
            "EnemyNode" => TargetKind.EnemyNode,
            "Deck" => TargetKind.Deck,
            "Discard" => TargetKind.Discard,
            "Hand" => TargetKind.Hand,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, "Unknown target kind")
        };

        private static Faction ParseFaction(string token) => token switch
        {
            "fsti" => Faction.Fsti,
            "frti" => Faction.Frti,
            "fpb" => Faction.Fpb,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, "Unknown faction token")
        };

        private static Rarity ParseRarity(string token) => token switch
        {
            "Common" => Rarity.Common,
            "Rare" => Rarity.Rare,
            "Epic" => Rarity.Epic,
            "Legendary" => Rarity.Legendary,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, "Unknown rarity")
        };

        private static CardType ParseCardType(string token) => token switch
        {
            "Unit" => CardType.Unit,
            "Ability" => CardType.Ability,
            "Relay" => CardType.Relay,
            "Protocol" => CardType.Protocol,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, "Unknown card type")
        };

        private static IReadOnlyList<Keyword> ParseKeywords(JsonElement keywordsEl)
        {
            var keywords = new List<Keyword>();
            foreach (var kw in keywordsEl.EnumerateArray())
            {
                keywords.Add(ParseKeyword(kw.GetString()!));
            }
            return keywords;
        }

        private static Keyword ParseKeyword(string token) => token switch
        {
            "Piercing" => Keyword.Piercing,
            "FirstStrike" => Keyword.FirstStrike,
            "Lifesteal" => Keyword.Lifesteal,
            "Draw" => Keyword.Draw,
            "AoE" => Keyword.AoE,
            "CannotBlock" => Keyword.CannotBlock,
            "Activate" => Keyword.Activate,
            "Deploy" => Keyword.Deploy,
            "Fast" => Keyword.Fast,
            "Shield" => Keyword.Shield,
            "Heal" => Keyword.Heal,
            "SummoningDelay" => Keyword.SummoningDelay,
            "Persistent" => Keyword.Persistent,
            "Exhaust" => Keyword.Exhaust,
            "Repair" => Keyword.Repair,
            "Counter" => Keyword.Counter,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token, "Unknown keyword")
        };
    }
}
