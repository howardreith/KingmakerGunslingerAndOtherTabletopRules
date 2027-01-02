using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Misfires;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>GS03: two addressable barrels on one item, saved as one token, beside the unchanged released tokens.</summary>
    internal static class DoubleBarrelStateTests
    {
        private static readonly AmmunitionId Ball = ReloadAmmunitionProfileCatalog.LooseBasic.LoadedAmmunition;
        private static readonly AmmunitionId Paper = ReloadAmmunitionProfileCatalog.PaperCartridge.LoadedAmmunition;
        private static readonly AmmunitionId Flare = ReloadAmmunitionProfileCatalog.FlareCartridge.LoadedAmmunition;
        private static readonly FirearmDefinition Pistol = FirearmDefinitions.CreateDoubleBarreledPistol();
        private static readonly FirearmDefinition Musket = FirearmDefinitions.CreateDoubleBarreledMusket();
        private static readonly FirearmStateRules Rules = FirearmStateRules.CreateForDefinition(Pistol);

        private static FirearmStateTokenCatalog Catalog()
        {
            return new FirearmStateTokenCatalog(FirearmStateTokenCatalog.CreateCapacityOneDiagnostic().Definitions.Concat(FirearmStateTokenCatalog.DoubleBarreled()));
        }

        private static FirearmState Loaded(params AmmunitionId[] rounds)
        {
            FirearmState state = FirearmState.CreateEmpty();
            foreach (AmmunitionId round in rounds) state = FirearmStateMachine.Load(state, Rules, round, 1);
            return state;
        }

        internal static void TokensRoundTripAndReleasedOnesStay()
        {
            FirearmStateTokenCatalog released = FirearmStateTokenCatalog.CreateCapacityOneDiagnostic(), catalog = Catalog();
            FirearmStateTokenDefinition[] added = FirearmStateTokenCatalog.DoubleBarreled();
            Assertions.Equal(48, added.Length, "The number of saved double-barrel states is bounded.");
            Assertions.Equal(10, released.Definitions.Count, "The released tokens changed.");
            foreach (FirearmStateTokenDefinition old in released.Definitions)
                Assertions.Equal(old.State, catalog.Decode(new[] { old.TokenId }), "A released token changed its meaning: " + old.TokenId);
            foreach (FirearmStateTokenDefinition token in added)
            {
                Assertions.Equal(token.TokenId, catalog.Encode(token.State), "A double-barrel state does not encode to its own token.");
                Assertions.Equal(token.State, catalog.Decode(new[] { token.TokenId }), "A double-barrel token does not decode to its own state.");
                Assertions.Throws<NotSupportedException>(() => released.Decode(new[] { token.TokenId }), "An older catalog must refuse, never guess.");
            }
            Assertions.Equal(FirearmState.CreateEmpty(), catalog.Decode(new string[0]), "No token is the empty Normal firearm of every kind.");
            // Every state that play can reach has a token.
            var reached = new HashSet<FirearmState> { FirearmState.CreateEmpty() };
            var open = new Queue<FirearmState>(reached);
            while (open.Count != 0)
            {
                FirearmState state = open.Dequeue();
                var next = new List<FirearmState>();
                if (state.Condition != FirearmCondition.Wrecked && state.LoadedRounds < 2)
                    next.AddRange(new[] { Ball, Paper, Flare }.Select(round => FirearmStateMachine.Load(state, Rules, round, 1)));
                if (!state.IsEmpty) next.Add(FirearmStateMachine.Fire(state));
                if (state.LoadedRounds == 2) next.Add(FirearmStateMachine.SelectBarrel(state, 1 - state.NextBarrel));
                next.Add(state.Condition == FirearmCondition.Wrecked ? FirearmStateMachine.Repair(state) : FirearmStateMachine.ApplyMisfireDamage(state));
                if (state.Condition == FirearmCondition.Broken) next.Add(FirearmStateMachine.Repair(state));
                foreach (FirearmState value in next)
                {
                    Assertions.Equal(value, catalog.Decode(value == FirearmState.CreateEmpty() ? new string[0] : new[] { catalog.Encode(value) }), "A reachable state is lost in a save.");
                    if (reached.Add(value)) open.Enqueue(value);
                }
            }
            Assertions.Equal(51, reached.Count, "Empty Normal, Broken and Wrecked plus every loaded state.");
        }

        internal static void OrderAndSelection()
        {
            FirearmState ballThenPaper = Loaded(Ball, Paper), paperThenBall = Loaded(Paper, Ball);
            Assertions.True(ballThenPaper != paperThenBall && ballThenPaper.LoadedRounds == 2, "The order of two rounds must be saved.");
            Assertions.Equal(Ball, ballThenPaper.LoadedAmmunition, "The oldest round fires first.");
            Assertions.Equal(Paper, paperThenBall.LoadedAmmunition, "The oldest round fires first.");
            FirearmState chosen = FirearmStateMachine.SelectBarrel(ballThenPaper, 1);
            Assertions.True(chosen.LoadedAmmunition == Paper && chosen.Barrels.First == Ball && chosen.Barrels.Second == Paper, "Choosing a barrel moved a round.");
            FirearmState fired = FirearmStateMachine.Fire(chosen);
            Assertions.True(fired.LoadedRounds == 1 && fired.LoadedAmmunition == Ball && fired.NextBarrel == 0 && fired.BarrelToLoad == 1, "The chosen barrel must fire and the other round stay.");
            FirearmState toppedUp = FirearmStateMachine.Load(fired, Rules, Flare, 1);
            Assertions.True(toppedUp.LoadedAmmunition == Ball && toppedUp.Barrels.Second == Flare, "A reload fills the empty barrel and the older round still fires first.");
            fired = FirearmStateMachine.Fire(ballThenPaper);
            Assertions.True(fired.NextBarrel == 1 && fired.BarrelToLoad == 0 && fired.LoadedAmmunition == Paper, "The second barrel remains after the first shot.");
            toppedUp = FirearmStateMachine.Load(fired, Rules, Ball, 1);
            Assertions.True(toppedUp.NextBarrel == 1 && toppedUp.Barrels.First == Ball, "The older round in barrel 2 still fires before a new one in barrel 1.");
            Assertions.Equal(FirearmState.CreateEmpty(), FirearmStateMachine.Fire(fired), "An emptied firearm has the ordinary empty state.");
            Assertions.Throws<InvalidOperationException>(() => FirearmStateMachine.SelectBarrel(fired, 0), "There is no choice with one round.");
            Assertions.Throws<FirearmStateTransitionException>(() => FirearmStateMachine.Load(ballThenPaper, Rules, Ball, 1), "A third round must be refused.");
            Assertions.Throws<FirearmStateTransitionException>(() => FirearmStateMachine.Load(FirearmState.CreateEmpty(), Rules,
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition, 1), "Dragon's Breath stays a blunderbuss load.");
            Assertions.True(FirearmBarrelPresentation.Line(chosen.Barrels, 1) == "Barrel 2: Paper Cartridge (fires next)" &&
                FirearmBarrelPresentation.Line(chosen.Barrels, 0) == "Barrel 1: Black Powder and Lead Ball" &&
                FirearmBarrelPresentation.Line(fired.Barrels, 0) == "Barrel 1: empty", "The item text must name each load and the next barrel.");
        }

        internal static void OneSharedCondition()
        {
            FirearmState state = Loaded(Ball, Paper);
            FirearmState left = new FirearmDischargeService().Evaluate(state).After;
            var misfire = new FirearmMisfireService().Evaluate(1, 2, false);
            FirearmMisfireConditionDecision first = new FirearmMisfireConditionService().Evaluate(Pistol, misfire, left);
            Assertions.True(first.After.Condition == FirearmCondition.Broken && first.After.LoadedAmmunition == Paper, "A misfire breaks the gun and leaves the other round.");
            FirearmMisfireConditionDecision kept = new FirearmMisfireConditionService().Evaluate(Pistol, new FirearmMisfireService().Evaluate(15, 2, true), left);
            Assertions.Equal(left, kept.After, "An ordinary shot changes nothing else.");
            FirearmState repaired = FirearmStateMachine.Repair(first.After);
            Assertions.Equal(left, repaired, "Repair keeps the loaded round.");
            FirearmMisfireConditionDecision second = new FirearmMisfireConditionService().Evaluate(Pistol, misfire, first.After);
            Assertions.True(second.After.Condition == FirearmCondition.Wrecked && second.After.IsEmpty, "An explosion loses the other round.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => state.WithCondition(FirearmCondition.Wrecked), "A wrecked gun cannot hold a round.");
        }

        internal static void OneRoundForOneReload()
        {
            var inventory = new Inventory(3, 3, 2, 0);
            var store = new Store(Loaded(Ball));
            FirearmReloadResult result = new FirearmReloadTransactionService().TryReloadRounds(store, inventory, Rules, ReloadAmmunitionProfileCatalog.PaperCartridge, 1);
            Assertions.True(result.Succeeded && result.RoundsLoaded == 1 && store.Read() == Loaded(Ball, Paper), "The reload must fill the one empty barrel.");
            Assertions.True(inventory.Is(3, 3, 1, 0), "One reload takes one load.");
            result = new FirearmReloadTransactionService().TryReloadRounds(store, inventory, Rules, ReloadAmmunitionProfileCatalog.LooseBasic, 1);
            Assertions.True(result.Status == FirearmReloadStatus.AlreadyLoaded && inventory.Is(3, 3, 1, 0), "A full gun takes nothing.");
            store = new Store(Loaded(Paper)) { ThrowAfterWrite = true };
            Assertions.Throws<FirearmReloadTransactionException>(() => new FirearmReloadTransactionService().TryReloadRounds(store, inventory, Rules,
                ReloadAmmunitionProfileCatalog.LooseBasic, 1), "A failed write must surface.");
            Assertions.True(store.Read() == Loaded(Paper) && inventory.Is(3, 3, 1, 0), "A failed write must restore the barrel and the supplies.");

            // Each barrel costs what a single-barreled gun of the same hand costs, whatever the other barrel holds.
            foreach (FirearmState state in new[] { FirearmState.CreateEmpty(), Loaded(Ball) })
                foreach (ReloadAmmunitionProfile profile in new[] { ReloadAmmunitionProfileCatalog.LooseBasic, ReloadAmmunitionProfileCatalog.PaperCartridge })
                    foreach (bool rapid in new[] { false, true })
                        foreach (bool fast in new[] { false, true })
                        {
                            Assertions.Equal(Plan(FirearmDefinitions.CreateEarlyPistol(), FirearmState.CreateEmpty(), profile, fast, rapid).Action,
                                Plan(Pistol, state, profile, fast, rapid).Action, "double pistol reload action");
                            Assertions.True(Plan(Pistol, state, profile, fast, rapid).RoundsLoadable == 1, "One action loads one barrel.");
                            if (!fast) Assertions.Equal(Plan(FirearmDefinitions.CreateEarlyMusket(), FirearmState.CreateEmpty(), profile, false, rapid).Action,
                                Plan(Musket, state, profile, false, rapid).Action, "double musket reload action");
                        }
            Assertions.Equal(FirearmReloadPlanStatus.IncompatibleAmmunition, Plan(Pistol, Loaded(Ball),
                ReloadAmmunitionProfileCatalog.DragonsBreathCartridge, false, false).Status, "Dragon's Breath must be refused.");
        }

        private static FirearmReloadPlan Plan(FirearmDefinition definition, FirearmState state, ReloadAmmunitionProfile profile, bool fast, bool rapid)
        {
            return FirearmReloadPlanner.Evaluate(new object(), new object(), definition, state, profile,
                new ReloadAmmunitionInventorySnapshot(5, 5, 5), fast, rapid, definition.Reload.RoundsPerAction);
        }

        internal static void UnreadableRecordsAreKept()
        {
            string both = Catalog().Encode(Loaded(Ball, Paper));
            foreach (var bad in new[] {
                Tuple.Create(Pistol, new[] { both, FirearmStateTokenCatalog.BrokenEmptyTokenId }),
                Tuple.Create(Pistol, new[] { "kmg.state.v9.from-the-future" }),
                Tuple.Create(Pistol, new[] { FirearmStateTokenCatalog.LoadedNormalTokenId }),
                Tuple.Create(FirearmDefinitions.CreateEarlyPistol(), new[] { both }) })
            {
                object suspect = new object(), other = new object();
                var tokens = new Tokens();
                tokens.Put(suspect, bad.Item2);
                tokens.Put(other, both);
                var service = new FirearmItemStateService(new Resolver(item => ReferenceEquals(item, suspect) ? bad.Item1 : Pistol),
                    new TokenBackedFirearmStateRepository(tokens, Catalog()));
                FirearmItemStateSnapshot snapshot;
                string reason;
                Assertions.True(!service.TryGetOrCreate(suspect, out snapshot, out reason) && snapshot == null &&
                    reason.Contains("neither fired nor reloaded") && service.UnreadableReason(suspect) == reason, "An unreadable record needs a specific reason.");
                Assertions.True(!service.TryGetExisting(suspect, out snapshot, out reason) && snapshot == null, "Every reader must refuse it.");
                foreach (Action write in new Action[] {
                    () => service.Set(suspect, FirearmState.CreateEmpty()), () => service.Transition(suspect, FirearmStateMachine.Fire) })
                {
                    Exception refused = null;
                    try { write(); } catch (Exception exception) { refused = exception; }
                    Assertions.True(refused != null, "An unreadable record must not be overwritten.");
                }
                Assertions.True(tokens.ReadTokenIds(suspect).SequenceEqual(bad.Item2), "The evidence must stay on the item.");
                Assertions.True(service.GetOrCreate(other).Repository.State == Loaded(Ball, Paper) && service.UnreadableReason(other) == null, "The other firearm must stay usable.");
                Assertions.Equal(Loaded(Ball, Paper).Barrels.Second, service.Transition(other, FirearmStateMachine.Fire).Repository.State.LoadedAmmunition, "The other firearm fires its own round.");
                Assertions.Throws<InvalidOperationException>(() => service.Set(other, new FirearmState(1, 1, Ball, FirearmCondition.Normal)), "A single-barrel state must not be written to a double-barreled gun.");
            }
        }

        internal static void OnlyTheEarlyDoublesHoldTwo()
        {
            Assertions.True(FirearmCapacityContainment.IsRepresentable(Pistol) && FirearmCapacityContainment.IsRepresentable(Musket), "Both early doubles are supported.");
            Assertions.True(!FirearmCapacityContainment.IsRepresentable(FirearmDefinitions.CreateAdvancedRevolver()), "The revolver stays contained.");
            foreach (int capacity in new[] { 1, 3, 6 })
                Assertions.Throws<ArgumentException>(() => new FirearmDefinition(FirearmEra.Early, FirearmKind.DoubleBarreledPistol, capacity, 20, 2, 5,
                    new ReloadProfile(ReloadActionType.Standard, true, 1), false), "A double-barreled pistol holds exactly two rounds.");
            Assertions.Throws<ArgumentException>(() => new FirearmDefinition(FirearmEra.Early, FirearmKind.DoubleBarreledPistol, 2, 20, 2, 5,
                new ReloadProfile(ReloadActionType.Standard, true, 2), false), "One reload action loads one barrel.");
            Assertions.True(!FirearmCapacityContainment.IsRepresentable(new FirearmDefinition(FirearmEra.Early, FirearmKind.Pistol, 2, 20, 1, 5,
                new ReloadProfile(ReloadActionType.Standard, true, 1), false)), "An ordinary pistol with two rounds stays unsupported.");
            Assertions.True((int)FirearmKind.Rifle == 4 && (int)FirearmKind.Revolver == 5 && (int)FirearmKind.DoubleBarreledPistol == 6 &&
                (int)FirearmKind.DoubleBarreledMusket == 7, "Saved kind numbers must never move.");
        }

        private sealed class Inventory : IReloadAmmunitionInventory
        {
            private readonly Dictionary<ReloadInventoryComponent, int> _counts = new Dictionary<ReloadInventoryComponent, int>();
            internal Inventory(int powder, int balls, int paper, int flare)
            {
                foreach (ReloadInventoryComponent component in Enum.GetValues(typeof(ReloadInventoryComponent))) _counts[component] = 0;
                _counts[ReloadInventoryComponent.BlackPowderCharge] = powder; _counts[ReloadInventoryComponent.LeadBall] = balls;
                _counts[ReloadInventoryComponent.PaperCartridge] = paper; _counts[ReloadInventoryComponent.FlareCartridge] = flare;
            }
            public int Count(ReloadInventoryComponent component) { return _counts[component]; }
            public void Add(ReloadInventoryComponent component, int amount) { _counts[component] += amount; }
            public void Remove(ReloadInventoryComponent component, int amount) { _counts[component] -= amount; }
            internal bool Is(int powder, int balls, int paper, int flare)
            {
                return Count(ReloadInventoryComponent.BlackPowderCharge) == powder && Count(ReloadInventoryComponent.LeadBall) == balls &&
                    Count(ReloadInventoryComponent.PaperCartridge) == paper && Count(ReloadInventoryComponent.FlareCartridge) == flare;
            }
        }

        private sealed class Store : IFirearmReloadStateStore
        {
            private FirearmState _state;
            internal Store(FirearmState state) { _state = state; }
            internal bool ThrowAfterWrite { get; set; }
            public FirearmState Read() { return _state; }
            public void Replace(FirearmState expectedCurrent, FirearmState replacement)
            {
                if (_state != expectedCurrent) throw new InvalidOperationException("stale state");
                _state = replacement;
                if (ThrowAfterWrite) { ThrowAfterWrite = false; throw new InvalidOperationException("synthetic"); }
            }
        }

        private sealed class Tokens : IFirearmStateTokenStore
        {
            private readonly Dictionary<object, string[]> _tokens = new Dictionary<object, string[]>();
            internal void Put(object item, params string[] tokens) { _tokens[item] = tokens; }
            public IReadOnlyList<string> ReadTokenIds(object itemInstance) { string[] value; return _tokens.TryGetValue(itemInstance, out value) ? value : new string[0]; }
            public void ReplaceToken(object itemInstance, string expectedCurrentTokenId, string targetTokenId)
            {
                if (ReadTokenIds(itemInstance).SingleOrDefault() != expectedCurrentTokenId) throw new InvalidOperationException("stale token");
                Put(itemInstance, targetTokenId == null ? new string[0] : new[] { targetTokenId });
            }
            public bool ClearTokens(object itemInstance) { return _tokens.Remove(itemInstance); }
        }

        private sealed class Resolver : IFirearmRuntimeItemResolver
        {
            private readonly Func<object, FirearmDefinition> _definition;
            internal Resolver(Func<object, FirearmDefinition> definition) { _definition = definition; }
            public bool TryResolve(object candidate, out ResolvedFirearmItem firearm, out string rejectionReason)
            {
                rejectionReason = null;
                firearm = new ResolvedFirearmItem(candidate, _definition(candidate), "gun", "id", "gun", "gun", "type", "type");
                return true;
            }
        }
    }
}
