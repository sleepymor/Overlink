using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OverlinkProgression;

// Pure account operations over a conditional repository. No external side effects
// are allowed inside mutation callbacks; retries rerun rules on current state.
public sealed class ProgressionOperations
{
    private const int CurrentSchema = 3;
    private const int PackSize = 5;
    private const int DailyXpCap = 300;
    private const int SinglePackCost = 100;
    private const int TenPackCost = 900;
    private const int StartingSignalCredits = 2400;
    private readonly ProtectedProgressionRepository repository;

    public ProgressionOperations(ProtectedProgressionRepository repository) =>
        this.repository = repository ?? throw new ArgumentNullException(nameof(repository));

    public Task<CloudStateResponse> GetState(string playerId)
    {
        return Mutate(playerId, state =>
        {
            BackfillStarterCredits(state);
            return Response(state);
        });
    }

    // Only returns the caller's own selected deck. The unranked Relay prototype may
    // forward this to its host; it is not proof that a modified client sent this result.
    public async Task<DeckDto> GetOwnBattleDeck(string playerId)
    {
        PlayerState state = (await repository.ReadAsync(playerId)).State;
        DeckDto? deck = state.BattleDeckSnapshot;
        if (deck == null || string.IsNullOrEmpty(state.BattleDeckId) || deck.Id != state.BattleDeckId)
            throw new InvalidOperationException("Select a valid battle deck before matchmaking.");
        ValidateDeck(state, deck);
        if (!IsLegalDeck(deck)) throw new InvalidOperationException("Battle deck must contain 30 to 40 cards.");
        return NormalizeDeck(deck);
    }

    public Task<CloudStateResponse> GrantStarter(string playerId, string faction)
    {
        // Roll once within this invocation; the resulting collection/deck stays stable
        // through conflicts. StarterGranted is rechecked on every attempt.
        PlayerState? starter = null;
        return Mutate(playerId, state =>
        {
            if (state.StarterGranted)
            {
                BackfillStarterCredits(state);
                return Response(state);
            }

            FactionValue selected = ParseFaction(faction);
            if (starter == null)
            {
                starter = new PlayerState();
                AddStarterCollection(starter, selected);
            }
            foreach (var card in starter.Owned) AddCard(state, card.Key, card.Value);
            state.Decks.AddRange(starter.Decks.Select(NormalizeDeck));
            state.NextDeckSequence = starter.NextDeckSequence;
            state.ActiveDeckId = starter.ActiveDeckId;
            state.BattleDeckId = starter.BattleDeckId;
            state.BattleDeckSnapshot = NormalizeDeck(starter.BattleDeckSnapshot!);
            state.StarterGranted = true;
            state.StarterFaction = selected.Token;
            state.SignalCredits = Math.Max(state.SignalCredits, StartingSignalCredits);
            return Response(state);
        });
    }

    public Task<CloudStateResponse> SaveDeck(string playerId, DeckDto deck)
    {
        return Mutate(playerId, state =>
        {
            if (!state.StarterGranted) throw new InvalidOperationException("Starter collection is not granted.");
            ValidateDeck(state, deck);

            DeckDto normalized = NormalizeDeck(deck);
            int index = state.Decks.FindIndex(d => d.Id == normalized.Id);
            if (index < 0) state.Decks.Add(normalized);
            else state.Decks[index] = normalized;
            if (string.IsNullOrWhiteSpace(state.ActiveDeckId)) state.ActiveDeckId = normalized.Id;
            if (string.IsNullOrWhiteSpace(state.BattleDeckId) && IsLegalDeck(normalized))
                state.BattleDeckId = normalized.Id;
            if (state.BattleDeckId == normalized.Id && IsLegalDeck(normalized))
                state.BattleDeckSnapshot = NormalizeDeck(normalized);

            return Response(state);
        });
    }

    public Task<CloudStateResponse> SetDeckSelection(string playerId, string activeDeckId, string battleDeckId)
    {
        return Mutate(playerId, state =>
        {
            if (!string.IsNullOrEmpty(activeDeckId) && state.Decks.All(d => d.Id != activeDeckId))
                throw new InvalidOperationException("Unknown active deck.");
            if (!string.IsNullOrEmpty(battleDeckId) && state.Decks.All(d => d.Id != battleDeckId))
                throw new InvalidOperationException("Unknown battle deck.");

            DeckDto? selectedBattleDeck = state.Decks.FirstOrDefault(d => d.Id == battleDeckId);
            // Changing only the active editor deck must not erase a snapshot when the battle
            // deck's editable record is currently an incomplete draft.
            if (selectedBattleDeck != null && battleDeckId != state.BattleDeckId)
            {
                ValidateDeck(state, selectedBattleDeck);
                if (!IsLegalDeck(selectedBattleDeck)) throw new InvalidOperationException("Battle deck must be legal.");
                state.BattleDeckSnapshot = NormalizeDeck(selectedBattleDeck);
            }
            else if (string.IsNullOrEmpty(battleDeckId)) state.BattleDeckSnapshot = null;

            state.ActiveDeckId = activeDeckId ?? "";
            state.BattleDeckId = battleDeckId ?? "";
            return Response(state);
        });
    }

    public Task<CloudStateResponse> DeleteDeck(string playerId, string deckId)
    {
        return Mutate(playerId, state =>
        {
            if (string.IsNullOrWhiteSpace(deckId)) throw new InvalidOperationException("Deck id is required.");
            int removed = state.Decks.RemoveAll(deck => deck.Id == deckId);
            if (removed == 0) throw new InvalidOperationException("Unknown deck.");
            if (state.ActiveDeckId == deckId)
                state.ActiveDeckId = state.Decks.FirstOrDefault()?.Id ?? "";
            if (state.BattleDeckId == deckId)
            {
                DeckDto? replacement = state.Decks.FirstOrDefault(deck => IsLegalDeck(deck));
                state.BattleDeckId = replacement?.Id ?? "";
                state.BattleDeckSnapshot = replacement == null ? null : NormalizeDeck(replacement);
            }
            return Response(state);
        });
    }

    public Task<CloudStateResponse> DeleteAllDecks(string playerId)
    {
        return Mutate(playerId, state =>
        {
            state.Decks.Clear();
            state.ActiveDeckId = "";
            state.BattleDeckId = "";
            state.BattleDeckSnapshot = null;
            return Response(state);
        });
    }

    public Task<CloudStateResponse> OpenPack(string playerId, int packCount = 1, string requestId = "")
    {
        string operationId = NormalizeRequestId(requestId, "Pack opening");
        int count = packCount == 10 ? 10 : packCount == 1 ? 1 : 0;
        if (count == 0) throw new InvalidOperationException("Pack opening must be for one or ten packs.");
        PackCardDto[]? rolled = null;
        return Mutate(playerId, state =>
        {
            if (state.PackOpenReceipts.TryGetValue(operationId, out PackOpenReceiptDto? previous))
            {
                if (previous.PackCount != count)
                    throw new InvalidOperationException("Pack opening request id was reused for a different pack size.");
                return Response(state, previous.Pack, previous.LoyaltyPack, previous.FragmentsAwarded);
            }

            if (state.StandardPacks < count) throw new InvalidOperationException("No standard pack reward is available.");

            state.StandardPacks -= count;
            rolled ??= Enumerable.Range(0, count * PackSize).Select(_ => RollCard()).ToArray();
            var cards = new List<PackCardDto>(count * PackSize);
            int fragments = 0;
            for (int i = 0; i < count * PackSize; i++)
            {
                PackCardDto card = rolled[i];
                cards.Add(card);
                fragments += AddCard(state, card.Id, 1);
            }
            state.Fragments += fragments;
            state.LastPack = cards.ToArray();
            state.LastLoyaltyPack = Array.Empty<PackCardDto>();
            state.PackOpenReceipts[operationId] = new PackOpenReceiptDto
            {
                PackCount = count,
                Pack = cards.ToArray(),
                LoyaltyPack = Array.Empty<PackCardDto>(),
                FragmentsAwarded = fragments
            };
            TrimReceipts(state.PackOpenReceipts);
            return Response(state, cards.ToArray(), Array.Empty<PackCardDto>(), fragments);
        });
    }

    public Task<CloudStateResponse> OpenLoyaltyPack(string playerId, string requestId = "")
    {
        string operationId = NormalizeRequestId(requestId, "Loyalty pack opening");
        PackCardDto[]? rolled = null;
        return Mutate(playerId, state =>
        {
            if (state.PackOpenReceipts.TryGetValue(operationId, out PackOpenReceiptDto? previous))
                return Response(state, previous.Pack, previous.LoyaltyPack, previous.FragmentsAwarded);

            if (state.LoyaltyPacks < 1) throw new InvalidOperationException("No loyalty pack reward is available.");
            state.LoyaltyPacks--;
            rolled ??= Enumerable.Range(0, PackSize).Select(_ => RollCard()).ToArray();
            var cards = new List<PackCardDto>(PackSize);
            int fragments = 0;
            for (int i = 0; i < PackSize; i++)
            {
                PackCardDto card = rolled[i];
                cards.Add(card);
                fragments += AddCard(state, card.Id, 1);
            }

            state.Fragments += fragments;
            state.LastPack = Array.Empty<PackCardDto>();
            state.LastLoyaltyPack = cards.ToArray();
            state.PackOpenReceipts[operationId] = new PackOpenReceiptDto
            {
                PackCount = 0,
                Pack = Array.Empty<PackCardDto>(),
                LoyaltyPack = cards.ToArray(),
                FragmentsAwarded = fragments
            };
            TrimReceipts(state.PackOpenReceipts);
            return Response(state, Array.Empty<PackCardDto>(), cards.ToArray(), fragments);
        });
    }

    public Task<CloudStateResponse> PurchasePack(string playerId, int packCount = 1, string requestId = "")
    {
        int count = packCount == 10 ? 10 : packCount == 1 ? 1 : 0;
        if (count == 0) throw new InvalidOperationException("Pack purchase must be for one or ten packs.");

        string purchaseId = NormalizeRequestId(requestId, "Pack purchase");
        return Mutate(playerId, state =>
        {
            if (state.PurchaseReceipts.TryGetValue(purchaseId, out PurchaseReceiptDto? previous))
            {
                if (previous.PackCount != count)
                    throw new InvalidOperationException("Pack purchase request id was reused for a different pack size.");
                return Response(state);
            }

            int cost = count == 10 ? TenPackCost : SinglePackCost;
            if (state.SignalCredits < cost)
                throw new InvalidOperationException("Not enough Signal Credits for this pack purchase.");

            int purchasedBefore = state.PurchasedPacks;
            state.SignalCredits -= cost;
            state.PurchasedPacks += count;
            state.StandardPacks += count;

            // Purchased packs advance loyalty; free packs do not. Keep threshold rewards as a separate
            // loyalty entitlement so they cannot be lost if the client closes during opening.
            int loyaltyRewards = state.PurchasedPacks / 100 - purchasedBefore / 100;
            if (loyaltyRewards > 0)
            {
                state.LoyaltyGranted += loyaltyRewards;
                state.LoyaltyPacks += loyaltyRewards;
            }

            state.PurchaseReceipts[purchaseId] = new PurchaseReceiptDto
            {
                PackCount = count,
                Cost = cost,
                LoyaltyRewards = loyaltyRewards
            };
            TrimReceipts(state.PurchaseReceipts);

            return Response(state);
        });
    }

    public async Task<CloudStateResponse> ReportMatch(string playerId,
        string matchId, string result, bool versusAi, string opponentPlayerId = "")
    {
        if (string.IsNullOrWhiteSpace(matchId)) throw new InvalidOperationException("Match id is required.");
        string normalized = NormalizeResult(result);
        long timestamp = UnixNow();
        if (versusAi)
        {
            return await Mutate(playerId, state =>
            {
                if (state.MatchHistory.All(m => m.MatchId != matchId))
                {
                    int xp = ApplyResult(state, normalized);
                    state.MatchHistory.Add(new MatchRecordDto
                    {
                        MatchId = matchId,
                        Result = normalized,
                        Xp = xp,
                        Timestamp = timestamp
                    });
                }
                return Response(state);
            });
        }
        if (string.IsNullOrWhiteSpace(opponentPlayerId) || opponentPlayerId == playerId)
            throw new InvalidOperationException("PvP results require the opponent player id.");
        // Persist the caller's claim before touching either outcome. An already
        // completed reciprocal record can repair interruption between the two commits.
        CloudStateResponse current = await Mutate(playerId, state =>
        {
            if (state.MatchHistory.All(m => m.MatchId != matchId) && state.PendingMatchId != matchId)
            {
                state.PendingMatchId = matchId;
                state.PendingResult = normalized;
                state.PendingOpponentId = opponentPlayerId;
            }
            return Response(state);
        });
        if (current.State.MatchHistory.Any(m => m.MatchId == matchId)) return current;
        if (current.State.PendingMatchId != matchId || current.State.PendingOpponentId != opponentPlayerId)
            return current;
        string claimed = current.State.PendingResult;
        bool opponentAgreed = await Mutate(opponentPlayerId, state =>
        {
            var existing = state.MatchHistory.FirstOrDefault(m => m.MatchId == matchId);
            if (existing != null)
                return existing.OpponentPlayerId == playerId && ResultsAgree(claimed, existing.Result);
            if (state.PendingMatchId != matchId || state.PendingOpponentId != playerId
                || !ResultsAgree(claimed, state.PendingResult)) return false;
            CompleteMatch(state, matchId, state.PendingResult, playerId, timestamp);
            return true;
        });
        if (!opponentAgreed) return current;
        return await Mutate(playerId, state =>
        {
            if (state.MatchHistory.All(m => m.MatchId != matchId))
                CompleteMatch(state, matchId, claimed, opponentPlayerId, timestamp);
            return Response(state);
        });
    }

    private static void CompleteMatch(PlayerState state, string matchId, string result, string opponent, long timestamp)
    {
        int xp = ApplyResult(state, result);
        state.MatchHistory.Add(new MatchRecordDto
        {
            MatchId = matchId,
            Result = result,
            OpponentPlayerId = opponent,
            Xp = xp,
            Timestamp = timestamp
        });
        if (state.PendingMatchId == matchId) ClearPending(state);
    }

    private Task<TResult> Mutate<TResult>(string playerId, Func<PlayerState, TResult> operation) =>
        repository.MutateAsync(playerId, state =>
        {
            NormalizeState(state);
            TResult result = operation(state);
            state.SchemaVersion = CurrentSchema;
            return result;
        });

    internal static void NormalizeState(PlayerState state)
    {
        state.Normalize();
        // Existing accounts may predate snapshots. Backfill only a fully valid selected deck;
        // an already-invalid draft cannot be reconstructed as a previous legal deck.
        if (state.BattleDeckSnapshot == null && !string.IsNullOrEmpty(state.BattleDeckId))
        {
            DeckDto? selected = state.Decks.FirstOrDefault(d => d.Id == state.BattleDeckId);
            if (selected != null && IsLegalDeck(selected))
            {
                try
                {
                    ValidateDeck(state, selected);
                    state.BattleDeckSnapshot = NormalizeDeck(selected);
                }
                catch (InvalidOperationException) { /* Leave invalid legacy data untouched. */ }
            }
        }
    }

    private static bool BackfillStarterCredits(PlayerState state)
    {
        // Signal Credits did not exist in schema 2. A completely untouched starter account is
        // therefore migrated once; accounts that have bought packs, earned packs, or progressed
        // XP are never silently granted currency again.
        if (!state.StarterGranted || state.SignalCredits != 0 || state.PurchasedPacks != 0
            || state.StandardPacks != 0 || state.LoyaltyGranted != 0 || state.Xp != 0
            || state.Level != 1 || state.Wins != 0 || state.Losses != 0 || state.Draws != 0)
            return false;
        state.SignalCredits = StartingSignalCredits;
        return true;
    }

    private static string NormalizeRequestId(string requestId, string operation)
    {
        string value = (requestId ?? "").Trim();
        if (value.Length < 8 || value.Length > 128)
            throw new InvalidOperationException(operation + " request id is required.");
        return value;
    }

    private static void TrimReceipts<T>(Dictionary<string, T> receipts)
    {
        const int maxReceipts = 128;
        while (receipts.Count > maxReceipts)
        {
            string oldest = receipts.Keys.First();
            receipts.Remove(oldest);
        }
    }

    private static CloudStateResponse Response(PlayerState state, PackCardDto[]? pack = null,
        PackCardDto[]? loyaltyPack = null, int fragmentsAwarded = 0)
    {
        return new CloudStateResponse
        {
            State = state,
            Pack = pack ?? Array.Empty<PackCardDto>(),
            LoyaltyPack = loyaltyPack ?? Array.Empty<PackCardDto>(),
            FragmentsAwarded = fragmentsAwarded
        };
    }

    private static void AddStarterCollection(PlayerState state, FactionValue faction)
    {
        List<string> commons = Enumerable.Range(1, 25).Select(i => CardId(faction, i)).ToList();
        foreach (string id in commons) AddCard(state, id, 1);

        List<string> extras = commons.OrderBy(_ => Random.Shared.Next()).Take(3).ToList();
        foreach (string id in extras) AddCard(state, id, 1);

        List<string> rares = Enumerable.Range(26, 15)
            .Select(i => CardId(faction, i)).OrderBy(_ => Random.Shared.Next()).Take(5).ToList();
        foreach (string id in rares) AddCard(state, id, 1);
        foreach (string id in EpicIds(faction).OrderBy(_ => Random.Shared.Next()).Take(2)) AddCard(state, id, 1);

        var starter = new DeckDto
        {
            Id = "deck_001",
            Name = "Starter Deck",
            Faction = faction.Token,
            Cards = commons.ToDictionary(id => id, _ => 1)
        };
        foreach (string id in extras) starter.Cards[id]++;
        foreach (string id in rares.Take(2)) starter.Cards[id] = 1;
        state.Decks.Add(starter);
        state.NextDeckSequence = 1;
        state.ActiveDeckId = starter.Id;
        state.BattleDeckId = starter.Id;
        state.BattleDeckSnapshot = NormalizeDeck(starter);
    }

    private static int AddCard(PlayerState state, string id, int amount)
    {
        int old = state.Owned.TryGetValue(id, out int count) ? count : 0;
        state.Owned[id] = old + amount;
        return old > 0 ? RarityValue(id) * amount : 0;
    }

    private static void ValidateDeck(PlayerState state, DeckDto deck)
    {
        if (deck == null || string.IsNullOrWhiteSpace(deck.Id)) throw new InvalidOperationException("Deck is required.");
        FactionValue faction = ParseFaction(deck.Faction);
        deck.Cards ??= new Dictionary<string, int>();
        int total = 0;
        foreach (var entry in deck.Cards)
        {
            if (!IsCardInFaction(entry.Key, faction)) throw new InvalidOperationException("Deck contains an unknown or off-faction card.");
            if (entry.Value < 1 || entry.Value > 3) throw new InvalidOperationException("A card may have at most three copies.");
            if (!state.Owned.TryGetValue(entry.Key, out int owned) || entry.Value > owned)
                throw new InvalidOperationException("Deck contains a card the player does not own.");
            total += entry.Value;
        }
        if (total > 40) throw new InvalidOperationException("Decks may contain at most 40 cards.");
        // An empty deck is a valid draft (including immediately after creating a new slot).
    }

    private static DeckDto NormalizeDeck(DeckDto deck) => new()
    {
        Id = deck.Id,
        Name = string.IsNullOrWhiteSpace(deck.Name) ? deck.Id : deck.Name.Trim(),
        Faction = ParseFaction(deck.Faction).Token,
        Cards = new Dictionary<string, int>(deck.Cards ?? new Dictionary<string, int>())
    };

    private static bool IsLegalDeck(DeckDto deck)
    {
        int count = deck.Cards?.Values.Sum() ?? 0;
        return count is >= 30 and <= 40;
    }

    private static int ApplyResult(PlayerState state, string result)
    {
        int baseXp = result == "win" ? 30 : result == "loss" ? 10 : 15;
        string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (state.DailyXpDate != today) { state.DailyXpDate = today; state.DailyXp = 0; }
        int awarded = Math.Max(0, Math.Min(baseXp, DailyXpCap - state.DailyXp));
        state.DailyXp += awarded;
        state.Xp += awarded;
        while (state.Xp >= state.Level * 100)
        {
            state.Xp -= state.Level * 100;
            state.Level++;
            state.StandardPacks++;
        }
        if (result == "win") state.Wins++;
        else if (result == "loss") state.Losses++;
        else state.Draws++;
        return awarded;
    }

    private static string NormalizeResult(string result)
    {
        string value = (result ?? "").Trim().ToLowerInvariant();
        if (value is "win" or "loss" or "draw") return value;
        throw new InvalidOperationException("Unknown match result.");
    }

    private static bool ResultsAgree(string a, string b) =>
        (a == "draw" && b == "draw") || (a == "win" && b == "loss") || (a == "loss" && b == "win");

    private static void ClearPending(PlayerState state)
    {
        state.PendingMatchId = "";
        state.PendingResult = "";
        state.PendingOpponentId = "";
    }

    private static PackCardDto RollCard()
    {
        int roll = Random.Shared.Next(150);
        FactionValue faction = new(new[] { "fsti", "frti", "fpb" }[Random.Shared.Next(3)]);
        int number = roll < 75 ? Random.Shared.Next(1, 26)
            : roll < 120 ? Random.Shared.Next(26, 41)
            : roll < 142 ? Random.Shared.Next(41, EpicEndExclusive(faction))
            : Random.Shared.Next(EpicEndExclusive(faction), 51);
        return new PackCardDto { Id = CardId(faction, number), Rarity = RarityFor(faction, number) };
    }

    private static int EpicEndExclusive(FactionValue faction) => faction.Token == "fsti" ? 49 : 48;

    private static FactionValue ParseFaction(string token) => (token ?? "").Trim().ToLowerInvariant() switch
    {
        "fsti" => new FactionValue("fsti"),
        "frti" => new FactionValue("frti"),
        "fpb" => new FactionValue("fpb"),
        _ => throw new InvalidOperationException("Unknown faction.")
    };

    private static string CardId(FactionValue faction, int number) => $"card_{faction.Token}_{number:000}";
    private static IEnumerable<string> EpicIds(FactionValue faction) =>
        Enumerable.Range(41, faction.Token == "fsti" ? 8 : 7).Select(i => CardId(faction, i));
    private static bool IsCardInFaction(string id, FactionValue faction) =>
        id?.StartsWith($"card_{faction.Token}_", StringComparison.Ordinal) == true
        && int.TryParse(id[^3..], out int number) && number is >= 1 and <= 50;
    private static string RarityFor(FactionValue faction, int number) => number <= 25 ? "Common" : number <= 40 ? "Rare"
        : number < EpicEndExclusive(faction) ? "Epic" : "Legendary";
    private static int RarityValue(string id)
    {
        id ??= "";
        string[] parts = id.Split('_');
        FactionValue faction = ParseFaction(parts.Length > 1 ? parts[1] : "");
        return RarityFor(faction, int.Parse(id[^3..])) switch
        {
            "Rare" => 12,
            "Epic" => 30,
            "Legendary" => 60,
            _ => 5
        };
    }
    private static long UnixNow() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}

public static class ClientVersionPolicy
{
    public static bool IsSupported(string? clientVersion, string? minimumVersion)
    {
        return TryParse(clientVersion, out Version? client)
            && TryParse(minimumVersion, out Version? minimum)
            && client!.CompareTo(minimum) >= 0;
    }

    private static bool TryParse(string? value, out Version? version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(value)) return false;
        string normalized = value.Trim();
        if (normalized.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            normalized = normalized.Substring(1);
        string[] parts = normalized.Split('.');
        if (parts.Length != 3 || parts.Any(part => part.Length == 0 || part.Any(c => c < '0' || c > '9')))
            return false;
        return Version.TryParse(normalized, out version);
    }
}

public sealed class ClientVersionResponse
{
    public bool Supported { get; set; }
    public string MinimumVersion { get; set; } = "";
    public string UpdateUrl { get; set; } = "";
    public string Message { get; set; } = "";
}

public readonly record struct FactionValue(string Token);

public sealed class PlayerState
{
    public int SchemaVersion { get; set; } = 3;
    public bool StarterGranted { get; set; }
    public string StarterFaction { get; set; } = "";
    public Dictionary<string, int> Owned { get; set; } = new();
    public List<DeckDto> Decks { get; set; } = new();
    public string ActiveDeckId { get; set; } = "";
    public string BattleDeckId { get; set; } = "";
    public DeckDto? BattleDeckSnapshot { get; set; }
    public int NextDeckSequence { get; set; }
    public int Fragments { get; set; }
    public int PurchasedPacks { get; set; }
    public int LoyaltyGranted { get; set; }
    public int Xp { get; set; }
    public int Level { get; set; } = 1;
    public int StandardPacks { get; set; }
    public int LoyaltyPacks { get; set; }
    public int SignalCredits { get; set; } = 2400;
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public List<MatchRecordDto> MatchHistory { get; set; } = new();
    public string PendingMatchId { get; set; } = "";
    public string PendingResult { get; set; } = "";
    public string PendingOpponentId { get; set; } = "";
    public string DailyXpDate { get; set; } = "";
    public int DailyXp { get; set; }
    public PackCardDto[] LastPack { get; set; } = Array.Empty<PackCardDto>();
    public PackCardDto[] LastLoyaltyPack { get; set; } = Array.Empty<PackCardDto>();
    public Dictionary<string, PurchaseReceiptDto> PurchaseReceipts { get; set; } = new();
    public Dictionary<string, PackOpenReceiptDto> PackOpenReceipts { get; set; } = new();
    public Dictionary<string, PaymentReceipt> PaymentReceipts { get; set; } = new();

    public bool Normalize()
    {
        bool migrated = SchemaVersion < 3;
        if (migrated)
        {
            // Schema 2 mixed progression, purchased, and loyalty entitlements in StandardPacks.
            // Preserve that balance rather than guessing which packs were consumed. New threshold
            // rewards are tracked separately in LoyaltyPacks from schema 3 onward.
            SchemaVersion = 3;
        }
        Owned ??= new();
        Decks ??= new();
        MatchHistory ??= new();
        LastPack ??= Array.Empty<PackCardDto>();
        LastLoyaltyPack ??= Array.Empty<PackCardDto>();
        PurchaseReceipts ??= new();
        PackOpenReceipts ??= new();
        PaymentReceipts ??= new();
        foreach (DeckDto deck in Decks) deck.Cards ??= new();
        Level = Math.Max(1, Level);
        StandardPacks = Math.Max(0, StandardPacks);
        LoyaltyPacks = Math.Max(0, LoyaltyPacks);
        SignalCredits = Math.Max(0, SignalCredits);
        return migrated;
    }
}

public sealed class PurchaseReceiptDto
{
    public int PackCount { get; set; }
    public int Cost { get; set; }
    public int LoyaltyRewards { get; set; }
}

public sealed class PackOpenReceiptDto
{
    public int PackCount { get; set; }
    public PackCardDto[] Pack { get; set; } = Array.Empty<PackCardDto>();
    public PackCardDto[] LoyaltyPack { get; set; } = Array.Empty<PackCardDto>();
    public int FragmentsAwarded { get; set; }
}

public sealed class DeckDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Faction { get; set; } = "fsti";
    public Dictionary<string, int> Cards { get; set; } = new();
}

public sealed class MatchRecordDto
{
    public string MatchId { get; set; } = "";
    public string OpponentPlayerId { get; set; } = "";
    public string Result { get; set; } = "";
    public int Xp { get; set; }
    public long Timestamp { get; set; }
}

public sealed class PackCardDto
{
    public string Id { get; set; } = "";
    public string Rarity { get; set; } = "Common";
}

public sealed class CloudStateResponse
{
    public PlayerState State { get; set; } = new();
    public string Error { get; set; } = "";
    public PackCardDto[] Pack { get; set; } = Array.Empty<PackCardDto>();
    public PackCardDto[] LoyaltyPack { get; set; } = Array.Empty<PackCardDto>();
    public int FragmentsAwarded { get; set; }
}
