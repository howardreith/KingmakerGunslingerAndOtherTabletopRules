using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Stolen Lands Fixes makes the native Daze spell give its target a one-minute immunity marker, as the Lillend's own
    /// Daze does with a private one. With both, each spell also honours the other's marker, so one target has one window.
    /// What the other mod really did is read once from the finished blueprints, on the first mod manager update after
    /// both have loaded; nothing of it is linked, patched or edited, and no marker is copied into the other.
    /// </summary>
    internal static class StolenLandsDaze
    {
        internal const string ModId = "StolenLandsFixes";
        internal const string NativeDazeGuid = "55f14bc84d7c85446b07a1b5dd6b2b4c";
        internal const string NativeBuffGuid = "9934fedff1b14994ea90205d189c8759";
        internal const string MarkerGuid = "a7f3c81e4b2d49a18e5c6f0d12349b71";

        internal const string Failed = "failed";

        private static ModContext _context;
        internal static string Disposition { get; private set; } = "pending";

        internal static void Install(ModContext context)
        {
            if (_context != null || context == null) return;
            _context = context; context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed || ExpandedSummoningBlueprints.Registered == null) { Disposition = "bootstrap-unavailable"; return; }
            string detail = null; Exception failure = null;
            try
            {
                var bySymbol = ExpandedSummoningBlueprints.Registered.BySymbol;
                const string symbol = "KMG.Summoning.FeyCelestial.LillendAzata.Daze";
                Disposition = Bind(BlueprintBootstrap.Library, (BlueprintAbility)bySymbol[symbol], (BlueprintBuff)bySymbol[symbol + "Immunity"],
                    _context.FeatureModules.Active.ExpandedSummoning, ProviderRuns(entry), out detail);
            }
            catch (Exception exception) { Disposition = Failed; failure = exception; }
            if (Disposition == Failed || Disposition == StolenLandsDazeContract.Unrecognized)
                _context.Logger.Failure("summoning", "stolen-lands-daze.unavailable",
                    "The one-minute Daze immunities of this mod and of Stolen Lands Fixes could not be joined" + (detail == null ? string.Empty : ": " + detail) +
                    ". The game's Daze is left as it is and the Lillend's Daze works on its own. Please report the versions of both mods.",
                    failure);
            else _context.Logger.Info("summoning", "stolen-lands-daze.settled", "Daze immunity with Stolen Lands Fixes: " + Disposition + ".");
        }

        private static bool ProviderRuns(UnityModManager.ModEntry entry)
        {
            var entries = entry.GetType().DeclaringType.GetField("modEntries",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as IEnumerable;
            if (entries == null) throw new InvalidOperationException("Native UMM mod entries unavailable.");
            return entries.OfType<UnityModManager.ModEntry>().Any(value => value.Info?.Id == ModId && value.Loaded && value.Assembly != null);
        }

        /// <summary>A targeting check that only refuses creatures with the Stolen Lands Fixes marker.</summary>
        internal static bool IsMarkerRefusal(BlueprintComponent component)
        {
            var check = component as AbilityTargetHasFact;
            return check != null && check.Inverted && check.CheckedFacts != null && check.CheckedFacts.Length > 0 &&
                check.CheckedFacts.All(value => value != null && value.AssetGuid == MarkerGuid);
        }

        /// <summary>
        /// Lets each spell refuse the other's marker, both when a target is chosen and when a cast already on its way
        /// resolves. Only this mod's spell is changed while its summons are not published. Anything unexpected changes
        /// nothing; a fault half way takes back what was done.
        /// </summary>
        internal static string Bind(LibraryScriptableObject library, BlueprintAbility own, BlueprintBuff ownMarker, bool published,
            bool providerRuns, out string detail)
        {
            BlueprintScriptableObject found;
            library.BlueprintsByAssetId.TryGetValue(MarkerGuid, out found);
            var native = BlueprintLibraryLookup.RequireExact<BlueprintAbility>(library, NativeDazeGuid, "native Daze cantrip");
            var marker = found as BlueprintBuff;
            BlueprintComponent[] components = native.ComponentsArray;
            AbilityEffectRunAction[] runs = components.OfType<AbilityEffectRunAction>().ToArray();
            var contract = new StolenLandsDazeContract { MarkerExists = found != null, MarkerIsBuff = marker != null && marker.AssetGuid == MarkerGuid, ProviderRuns = providerRuns,
                Effects = runs.All(value => value.GetType() == typeof(AbilityEffectRunAction)) ? components.OfType<AbilityApplyEffect>().Count() : 0,
                WillSave = runs.All(value => value.SavingThrowType == SavingThrowType.Will),
                TargetingRefuses = marker == null ? components.Any(IsMarkerRefusal) : components.Any(value => Refuses(value, marker)) };
            foreach (var run in runs) Read(run.Actions, marker, new Place(), contract);
            string disposition = contract.Judge(published, out detail);
            if (disposition != StolenLandsDazeContract.Shared && disposition != StolenLandsDazeContract.LillendOnly) return disposition;

            var ownRefusal = own.ComponentsArray.OfType<AbilityTargetHasFact>().Single(value => Refuses(value, ownMarker));
            var ownRun = own.ComponentsArray.OfType<AbilityEffectRunAction>().Single();
            // Targeting and the effect are looked at separately: one of them being there already says nothing about the other.
            bool nativeRefuses = components.Any(value => Refuses(value, ownMarker)), nativeSkips = published && Skips(runs[0].Actions, ownMarker);
            BlueprintUnitFact[] ownFacts = ownRefusal.CheckedFacts; ActionList ownActions = ownRun.Actions;
            try
            {
                if (!Refuses(ownRefusal, marker) || !Skips(ownActions, marker))
                {
                    if (!Refuses(ownRefusal, marker)) ownRefusal.CheckedFacts = ownFacts.Concat(new BlueprintUnitFact[] { marker }).ToArray();
                    if (!Skips(ownActions, marker)) ownRun.Actions = Unless(marker, ownActions);
                    AlternateSummoningAdapterBuilder.ResetComponentCaches(own);
                }
                if (published && !(nativeRefuses && nativeSkips))
                {
                    // A new effect component around the same actions, in a new array: no object of the spell or of the
                    // other mod is edited, and putting the old array back undoes it.
                    BlueprintComponent[] joined = components.ToArray();
                    if (!nativeSkips)
                    {
                        var run = ScriptableObject.CreateInstance<AbilityEffectRunAction>();
                        run.name = runs[0].name; run.SavingThrowType = runs[0].SavingThrowType; run.Actions = Unless(ownMarker, runs[0].Actions);
                        joined[Array.IndexOf(joined, runs[0])] = run;
                    }
                    if (!nativeRefuses)
                    {
                        var refusal = ScriptableObject.CreateInstance<AbilityTargetHasFact>();
                        refusal.name = "$AbilityTargetHasFact$KMG_LillendDazeImmunity";
                        refusal.Inverted = true; refusal.CheckedFacts = new BlueprintUnitFact[] { ownMarker };
                        joined = joined.Concat(new BlueprintComponent[] { refusal }).ToArray();
                    }
                    native.ComponentsArray = joined;
                    AlternateSummoningAdapterBuilder.ResetComponentCaches(native);
                }
                return disposition;
            }
            catch
            {
                ownRefusal.CheckedFacts = ownFacts; ownRun.Actions = ownActions; native.ComponentsArray = components;
                AlternateSummoningAdapterBuilder.ResetComponentCaches(own); AlternateSummoningAdapterBuilder.ResetComponentCaches(native);
                throw;
            }
        }

        private static bool Refuses(BlueprintComponent component, BlueprintBuff marker)
        {
            var check = component as AbilityTargetHasFact;
            return check != null && check.Inverted && check.CheckedFacts != null && check.CheckedFacts.Contains(marker);
        }

        /// <summary>The same actions, skipped for a target that has the marker.</summary>
        private static ActionList Unless(BlueprintBuff marker, ActionList actions)
        {
            var absent = ScriptableObject.CreateInstance<ContextConditionHasBuff>();
            absent.Buff = marker; absent.Not = true;
            var guard = ScriptableObject.CreateInstance<Conditional>();
            guard.ConditionsChecker = new ConditionsChecker { Operation = Operation.And, Conditions = new Condition[] { absent } };
            guard.IfTrue = new ActionList { Actions = actions.Actions };
            guard.IfFalse = new ActionList { Actions = Array.Empty<GameAction>() };
            return new ActionList { Actions = new GameAction[] { guard } };
        }

        /// <summary>Whether nothing of these actions happens to a target that has the marker.</summary>
        private static bool Skips(ActionList actions, BlueprintBuff marker)
        {
            var guard = actions?.Actions != null && actions.Actions.Length == 1 ? actions.Actions[0] as Conditional : null;
            return guard != null && Asks(guard.ConditionsChecker, marker) && (guard.IfFalse?.Actions == null || guard.IfFalse.Actions.Length == 0);
        }

        private static bool Asks(ConditionsChecker checker, BlueprintBuff marker)
        {
            return marker != null && checker?.Conditions != null && checker.Operation == Operation.And &&
                checker.Conditions.OfType<ContextConditionHasBuff>().Any(value => value.Not && ReferenceEquals(value.Buff, marker));
        }

        /// <summary>Where in the spell's effect an action stands: what has to be true for it to happen.</summary>
        private sealed class Place
        {
            internal bool Skipped, Failed;
            internal object[] Conditions = Array.Empty<object>();

            internal Place Under(object condition, bool skipped, bool failed)
            {
                return new Place { Skipped = Skipped || skipped, Failed = Failed || failed, Conditions = Conditions.Concat(new[] { condition }).ToArray() };
            }
        }

        /// <summary>
        /// Counts the buffs that the actions give. The marker and the spell's own condition count as complete only for the
        /// target of a failed save, behind the marker's check, and under the same conditions as each other.
        /// </summary>
        private static void Read(ActionList list, BlueprintBuff marker, Place place, StolenLandsDazeContract contract)
        {
            foreach (GameAction action in list?.Actions ?? Array.Empty<GameAction>())
            {
                if (action == null) continue;
                var apply = action as ContextActionApplyBuff; var conditional = action as Conditional; var saved = action as ContextActionConditionalSaved;
                if (apply != null)
                {
                    bool complete = place.Skipped && place.Failed && !apply.ToCaster && apply.GetType() == typeof(ContextActionApplyBuff);
                    if (marker != null && ReferenceEquals(apply.Buff, marker))
                    {
                        contract.Grants++;
                        if (place.Skipped) contract.GuardedGrants++;
                        if (complete && IsOneMinute(apply)) contract.CompleteGrants++;
                        CompareConditions(contract, place);
                    }
                    else if (apply.Buff != null && apply.Buff.AssetGuid == NativeBuffGuid)
                    {
                        contract.Conditions++;
                        if (complete) contract.CompleteConditions++;
                        CompareConditions(contract, place);
                    }
                    else if (apply.Buff != null) contract.OtherBuffs++;
                }
                else if (saved != null)
                {
                    Read(saved.Succeed, marker, place.Under(saved.Succeed, false, false), contract);
                    Read(saved.Failed, marker, place.Under(saved.Failed, false, true), contract);
                }
                else if (conditional != null)
                {
                    // The game allows a guard without any conditions; it is always passed.
                    var checker = conditional.ConditionsChecker;
                    bool always = checker?.Conditions == null || checker.Conditions.Length == 0;
                    Read(conditional.IfTrue, marker, always ? place : place.Under(conditional.IfTrue, Asks(checker, marker), false), contract);
                    Read(conditional.IfFalse, marker, place.Under(conditional.IfFalse, false, false), contract);
                }
                else
                {
                    // Actions inside an unknown one still count, but never as complete: its rules are not known here.
                    foreach (FieldInfo field in action.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(value => value.FieldType == typeof(ActionList)))
                        Read((ActionList)field.GetValue(action), marker, new Place { Conditions = new object[] { action } }, contract);
                }
            }
        }

        private static void CompareConditions(StolenLandsDazeContract contract, Place place)
        {
            if (contract.Where == null) contract.Where = place.Conditions;
            contract.SameConditions &= contract.Where.SequenceEqual(place.Conditions);
        }

        /// <summary>A buff of its own for exactly one minute, not one that ends with the spell's condition.</summary>
        private static bool IsOneMinute(ContextActionApplyBuff apply)
        {
            if (apply.Permanent || apply.AsChild) return false;
            if (apply.UseDurationSeconds) return apply.DurationSeconds == 60f;
            ContextDurationValue length = apply.DurationValue;
            if (length == null || length.BonusValue == null || length.BonusValue.ValueType != ContextValueType.Simple) return false;
            bool dice = length.DiceType != DiceType.Zero && !(length.DiceCountValue != null && length.DiceCountValue.ValueType == ContextValueType.Simple && length.DiceCountValue.Value == 0);
            return !dice && (length.Rate == DurationRate.Minutes && length.BonusValue.Value == 1 || length.Rate == DurationRate.Rounds && length.BonusValue.Value == 10);
        }
    }
}
