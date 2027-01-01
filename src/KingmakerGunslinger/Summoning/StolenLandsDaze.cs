using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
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
            var contract = new StolenLandsDazeContract { MarkerExists = found != null, MarkerIsBuff = marker != null, ProviderRuns = providerRuns,
                Effects = runs.All(value => value.GetType() == typeof(AbilityEffectRunAction)) ? components.OfType<AbilityApplyEffect>().Count() : 0,
                TargetingRefuses = marker == null ? components.Any(IsMarkerRefusal) : components.Any(value => Refuses(value, marker)) };
            foreach (var run in runs) CountBuffs(run.Actions, marker, false, contract);
            string disposition = contract.Judge(published, out detail);
            if (disposition != StolenLandsDazeContract.Shared && disposition != StolenLandsDazeContract.LillendOnly) return disposition;

            var ownRefusal = own.ComponentsArray.OfType<AbilityTargetHasFact>().Single(value => Refuses(value, ownMarker));
            var ownRun = own.ComponentsArray.OfType<AbilityEffectRunAction>().Single();
            bool nativeDone = components.Any(value => Refuses(value, ownMarker));
            BlueprintUnitFact[] ownFacts = ownRefusal.CheckedFacts; ActionList ownActions = ownRun.Actions;
            try
            {
                if (!Refuses(ownRefusal, marker))
                {
                    ownRefusal.CheckedFacts = ownFacts.Concat(new BlueprintUnitFact[] { marker }).ToArray();
                    ownRun.Actions = Unless(marker, ownActions);
                    AlternateSummoningAdapterBuilder.ResetComponentCaches(own);
                }
                if (published && !nativeDone)
                {
                    // A new effect component around the same actions, in a new array: no object of the spell or of the
                    // other mod is edited, and putting the old array back undoes it.
                    var run = ScriptableObject.CreateInstance<AbilityEffectRunAction>();
                    run.name = runs[0].name; run.SavingThrowType = runs[0].SavingThrowType; run.Actions = Unless(ownMarker, runs[0].Actions);
                    var refusal = ScriptableObject.CreateInstance<AbilityTargetHasFact>();
                    refusal.name = "$AbilityTargetHasFact$KMG_LillendDazeImmunity";
                    refusal.Inverted = true; refusal.CheckedFacts = new BlueprintUnitFact[] { ownMarker };
                    native.ComponentsArray = components.Select(value => ReferenceEquals(value, runs[0]) ? run : value)
                        .Concat(new BlueprintComponent[] { refusal }).ToArray();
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

        /// <summary>
        /// How often the actions give the marker, how often only to a target that does not have it yet, and how often they
        /// give a buff that is neither the marker nor the spell's own condition.
        /// </summary>
        private static void CountBuffs(ActionList list, BlueprintBuff marker, bool behindCheck, StolenLandsDazeContract contract)
        {
            foreach (GameAction action in list?.Actions ?? Array.Empty<GameAction>())
            {
                var apply = action as ContextActionApplyBuff; var conditional = action as Conditional; var saved = action as ContextActionConditionalSaved;
                if (apply != null && marker != null && ReferenceEquals(apply.Buff, marker)) { contract.Grants++; if (behindCheck) contract.GuardedGrants++; }
                else if (apply != null && apply.Buff != null && apply.Buff.AssetGuid != NativeBuffGuid) contract.OtherBuffs++;
                if (saved != null)
                {
                    CountBuffs(saved.Succeed, marker, behindCheck, contract);
                    CountBuffs(saved.Failed, marker, behindCheck, contract);
                }
                if (conditional == null) continue;
                // The game allows a guard without any conditions; it is always passed.
                var checker = conditional.ConditionsChecker;
                bool check = marker != null && checker?.Conditions != null && checker.Operation == Operation.And && checker.Conditions
                    .OfType<ContextConditionHasBuff>().Any(value => value.Not && ReferenceEquals(value.Buff, marker));
                CountBuffs(conditional.IfTrue, marker, behindCheck || check, contract);
                CountBuffs(conditional.IfFalse, marker, behindCheck, contract);
            }
        }
    }
}
