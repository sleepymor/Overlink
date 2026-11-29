using System;
using System.Collections.Generic;
using System.IO;
using Overlink.Core;

namespace Overlink.Core.Tests
{
    /// <summary>
    /// Loads the MVP card pool from card_pool.json and registers it with
    /// <see cref="MvpCardLibrary"/> so that <see cref="MvpCardLibraryTests"/> and
    /// <see cref="DeckValidatorTests"/> can run under <c>dotnet test</c> (where Unity's
    /// <see cref="CardLibraryBootstrap"/> does not run).
    /// </summary>
    public static class CardPoolTestHelper
    {
        public static void RegisterMvpCardPool()
        {
            if (MvpCardLibrary.IsRegistered) return;

            var jsonPath = ResolveJsonPath();
            var json = File.ReadAllText(jsonPath);

            var root = JsonValue.Parse(json);
            var cardsArray = root["cards"].AsArray;

            var cards = new List<CardDefinition>();
            for (int i = 0; i < cardsArray.Count; i++)
            {
                cards.Add(ParseCard(cardsArray[i]));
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

            throw new FileNotFoundException("Cannot find card pool JSON at Tools/mneme-review/card_pool.json");
        }

        private static CardDefinition ParseCard(JsonValue el)
        {
            return new CardDefinition
            {
                Id = el["id"].AsString,
                Name = el["name"].AsString,
                Faction = ParseFaction(el["faction"].AsString),
                Rarity = ParseRarity(el["rarity"].AsString),
                Type = ParseCardType(el["type"].AsString),
                Cost = el["cost"].AsInt,
                Atk = el["atk"].AsInt,
                Hp = el["hp"].AsInt,
                Shield = el["shield"].AsInt,
                Keywords = ParseKeywords(el["keywords"]),
                AbilityText = el["abilityText"].AsString ?? string.Empty,
                DesignNote = el["designNote"].AsString ?? string.Empty,
                Effects = ParseEffects(el["effects"]),
                ArtPath = el["artPath"].AsString ?? string.Empty,
            };
        }

        private static List<EffectDescriptor> ParseEffects(JsonValue effectsEl)
        {
            var effects = new List<EffectDescriptor>();
            for (int i = 0; i < effectsEl.AsArray.Count; i++)
            {
                var ef = effectsEl.AsArray[i];
                var referenceIdVal = ef["referenceId"];
                effects.Add(new EffectDescriptor(
                    ParseEffectType(ef["type"].AsString),
                    ParseTargetKind(ef["target"].AsString),
                    ef["amount"].AsInt,
                    ef["amount2"].AsInt,
                    ef["duration"].AsInt,
                    referenceIdVal.IsNull ? null : referenceIdVal.AsString,
                    ef["fast"].AsBool
                ));
            }
            return effects;
        }

        private static List<Keyword> ParseKeywords(JsonValue keywordsEl)
        {
            var keywords = new List<Keyword>();
            for (int i = 0; i < keywordsEl.AsArray.Count; i++)
            {
                keywords.Add(ParseKeyword(keywordsEl.AsArray[i].AsString));
            }
            return keywords;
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

        // ------------------------------------------------------------------
        // Minimal JSON parser (subset sufficient for card_pool.json)
        // ------------------------------------------------------------------

        private sealed class JsonValue
        {
            public enum ValueType { Null, String, Number, Bool, Array, Object }

            public ValueType Type { get; }
            public string? AsString { get; }
            public int AsInt { get; }
            public bool AsBool { get; }
            public List<JsonValue> AsArray { get; }
            public Dictionary<string, JsonValue> AsObject { get; }
            public bool IsNull => Type == ValueType.Null;

            public JsonValue this[string key] => AsObject[key];

            private JsonValue(ValueType type, string? s = null, int n = 0, bool b = false,
                List<JsonValue>? a = null, Dictionary<string, JsonValue>? o = null)
            {
                Type = type;
                AsString = s;
                AsInt = n;
                AsBool = b;
                AsArray = a ?? new List<JsonValue>();
                AsObject = o ?? new Dictionary<string, JsonValue>();
            }

            public static JsonValue Null() => new(ValueType.Null);
            public static JsonValue Str(string s) => new(ValueType.String, s: s);
            public static JsonValue Num(int n) => new(ValueType.Number, n: n);
            public static JsonValue Bool(bool b) => new(ValueType.Bool, b: b);
            public static JsonValue Arr(List<JsonValue> a) => new(ValueType.Array, a: a);
            public static JsonValue Obj(Dictionary<string, JsonValue> o) => new(ValueType.Object, o: o);

            public static JsonValue Parse(string json)
            {
                var p = new Parser(json);
                return p.ParseValue();
            }

            private sealed class Parser
            {
                private readonly string _json;
                private int _pos;

                public Parser(string json) { _json = json; }

                public JsonValue ParseValue()
                {
                    SkipWhitespace();
                    var c = _json[_pos];
                    if (c == '{') return ParseObject();
                    if (c == '[') return ParseArray();
                    if (c == '"') return ParseString();
                    if (c == 't' || c == 'f') return ParseBool();
                    if (c == 'n') return ParseNull();
                    return ParseNumber();
                }

                private JsonValue ParseObject()
                {
                    var dict = new Dictionary<string, JsonValue>();
                    _pos++; // skip '{'
                    SkipWhitespace();
                    if (_json[_pos] == '}') { _pos++; return JsonValue.Obj(dict); }
                    while (true)
                    {
                        SkipWhitespace();
                        var key = ParseString().AsString!;
                        SkipWhitespace();
                        _pos++; // skip ':'
                        var value = ParseValue();
                        dict[key] = value;
                        SkipWhitespace();
                        if (_json[_pos] == ',') { _pos++; continue; }
                        _pos++; // skip '}'
                        return JsonValue.Obj(dict);
                    }
                }

                private JsonValue ParseArray()
                {
                    var list = new List<JsonValue>();
                    _pos++; // skip '['
                    SkipWhitespace();
                    if (_json[_pos] == ']') { _pos++; return JsonValue.Arr(list); }
                    while (true)
                    {
                        list.Add(ParseValue());
                        SkipWhitespace();
                        if (_json[_pos] == ',') { _pos++; continue; }
                        _pos++; // skip ']'
                        return JsonValue.Arr(list);
                    }
                }

                private JsonValue ParseString()
                {
                    _pos++; // skip opening quote
                    var start = _pos;
                    while (_pos < _json.Length && _json[_pos] != '"')
                    {
                        if (_json[_pos] == '\\') _pos++; // skip escaped char
                        _pos++;
                    }
                    var s = _json.Substring(start, _pos - start);
                    _pos++; // skip closing quote
                    return JsonValue.Str(s);
                }

                private JsonValue ParseBool()
                {
                    if (_json.Substring(_pos, 4) == "true") { _pos += 4; return JsonValue.Bool(true); }
                    _pos += 5; // "false"
                    return JsonValue.Bool(false);
                }

                private JsonValue ParseNull()
                {
                    _pos += 4; // "null"
                    return JsonValue.Null();
                }

                private JsonValue ParseNumber()
                {
                    var start = _pos;
                    if (_json[_pos] == '-') _pos++;
                    while (_pos < _json.Length && char.IsDigit(_json[_pos])) _pos++;
                    return JsonValue.Num(int.Parse(_json.Substring(start, _pos - start)));
                }

                private void SkipWhitespace()
                {
                    while (_pos < _json.Length && char.IsWhiteSpace(_json[_pos])) _pos++;
                }
            }
        }
    }
}
