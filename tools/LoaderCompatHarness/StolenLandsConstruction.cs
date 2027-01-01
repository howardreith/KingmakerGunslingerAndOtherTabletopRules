using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The product's own Daze builder and binding, run on private copies of the native spell in a private library: as the
    /// game has it, as Stolen Lands Fixes' own code leaves it, and with changes no known mod makes. Needs a process in
    /// which the real native spell is unchanged, that is, one where SLF's Daze option is off or SLF is absent.
    /// </summary>
    internal static class StolenLandsConstruction
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Builder = "KingmakerGunslinger.Blueprints.ExpandedSummoningSpecialBuilder", Adapter = "KingmakerGunslinger.Summoning.StolenLandsDaze";
        private const string Symbol = "KMG.Summoning.FeyCelestial.LillendAzata.Daze";
        private static int resetsUntilFault = -1;

        private sealed class Stage
        {
            public LibraryScriptableObject Library;
            public BlueprintAbility Native, Own;
            public BlueprintBuff NativeBuff, OwnMarker;
            public Dictionary<string, BlueprintScriptableObject> BySymbol;
        }

        internal static JObject Run(out string failure)
        {
            var findings = new List<string>();
            var rows = new JObject();
            Action<bool, string> expect = (condition, finding) => { if (!condition) findings.Add(finding); };
            Assembly product = ProductProbes.Entry().Assembly;
            var realNative = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.NativeDaze);
            string realBefore = Sha(realNative), releasedOwn = null, releasedBuff = null, releasedMarker = null;
            expect(ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.Marker) == null, "the native spell is already changed in this process");

            // ---- the private builder on every donor ----
            var donors = new Dictionary<string, Action<Stage>>
            {
                { "vanilla", stage => { } },
                { "with warm target caches", stage => { int warm = stage.Native.TargetCheckers.Length; } },
                { "changed by Stolen Lands Fixes", ApplyProvider },
                { "wrapped the same way", stage => Wrap(stage, StolenLandsObserver.Marker, true, true, true) },
                { "with a second failed-save action", stage => Saved(stage).Failed = new ActionList { Actions = Saved(stage).Failed.Actions.Concat(new GameAction[] { Foreign(stage) }).ToArray() } },
                { "behind an unrelated guard", stage => { AbilityEffectRunAction run = Effect(stage.Native); run.Actions = Guard(Buff(stage, "0000000000000000000000000000a001"), run.Actions); } },
                { "without spell resistance", stage => stage.Native.SpellResistance = false },
                { "without its cantrip mark", stage => stage.Native.ComponentsArray = stage.Native.ComponentsArray.Where(one => !(one is CantripComponent)).ToArray() },
                { "with a second cantrip mark", stage => stage.Native.ComponentsArray = stage.Native.ComponentsArray.Concat(new BlueprintComponent[] { ScriptableObject.CreateInstance<CantripComponent>() }).ToArray() },
                { "without any action", stage => Effect(stage.Native).Actions = new ActionList { Actions = new GameAction[0] } }
            };
            var builder = new JObject();
            rows["builder"] = builder;
            foreach (var donor in donors)
            {
                Stage stage = Fresh(product);
                donor.Value(stage);
                string nativeBefore = Sha(stage.Native), buffBefore = Sha(stage.NativeBuff);
                string error = Build(product, stage);
                var row = new JObject { ["error"] = error, ["ownSha256"] = Sha(stage.Own), ["nativeUnchanged"] = Sha(stage.Native) == nativeBefore && Sha(stage.NativeBuff) == buffBefore };
                builder[donor.Key] = row;
                if (error != null) { findings.Add("a donor " + donor.Key + " stops the builder: " + error); continue; }
                string own = Sha(stage.Own), buff = Sha(stage.BySymbol[Symbol + "Buff"]), marker = Sha(stage.OwnMarker);
                if (donor.Key == "vanilla") { releasedOwn = own; releasedBuff = buff; releasedMarker = marker; }
                expect((bool)row["nativeUnchanged"], "building from a donor " + donor.Key + " changes the donor");
                expect(own == releasedOwn && buff == releasedBuff && marker == releasedMarker, "a donor " + donor.Key + " gives another private spell");
                row["sharedWithDonor"] = new JArray(StolenLandsObserver.SharedObjects(stage.Own, stage.Native).Cast<object>().ToArray());
                expect(!row["sharedWithDonor"].Any(), "the private spell shares objects with a donor " + donor.Key);
                expect(!stage.Own.TargetCheckers.OfType<AbilityTargetHasFact>().Any(check => check.CheckedFacts.Any(fact => fact.AssetGuid == StolenLandsObserver.Marker)), "the private spell inherits the other mod's check from a donor " + donor.Key);
            }
            rows["sameAsThisProcess"] = releasedOwn == Sha(ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.OwnDaze)) && releasedBuff == Sha(ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.OwnBuff));
            expect((bool)rows["sameAsThisProcess"], "the vanilla donor does not give the spell this process uses");

            // Corrections in targeting, descriptors and the short condition are kept.
            Stage corrected = Fresh(product);
            var extra = ScriptableObject.CreateInstance<AbilityTargetHasFact>();
            extra.CheckedFacts = new BlueprintUnitFact[] { Buff(corrected, "0000000000000000000000000000a002") };
            extra.Inverted = true;
            corrected.Native.ComponentsArray = corrected.Native.ComponentsArray.Concat(new BlueprintComponent[] { extra }).ToArray();
            string correctedError = Build(product, corrected);
            rows["anotherTargetCheck"] = new JObject { ["error"] = correctedError, ["kept"] = correctedError == null && corrected.Own.TargetCheckers.OfType<AbilityTargetHasFact>().Any(check => check.CheckedFacts.Contains(extra.CheckedFacts[0])) };
            expect((bool)rows["anotherTargetCheck"]["kept"], "another mod's target check is lost");

            // ---- joining the two immunities ----
            var cases = new[]
            {
                new { Name = "changed by Stolen Lands Fixes", Change = (Action<Stage>)ApplyProvider, Expected = "shared" },
                new { Name = "not changed", Change = (Action<Stage>)(stage => { }), Expected = "absent" },
                new { Name = "changed by it, inside a guard without conditions", Change = (Action<Stage>)(stage => { ApplyProvider(stage); AbilityEffectRunAction run = Effect(stage.Native); run.Actions = Guard(stage.NativeBuff, run.Actions); ((Conditional)run.Actions.Actions[0]).ConditionsChecker.Conditions = null; }), Expected = "shared" },
                new { Name = "another marker", Change = (Action<Stage>)(stage => Wrap(stage, "0000000000000000000000000000a003", true, true, true)), Expected = "unrecognized" },
                new { Name = "the marker is no buff", Change = (Action<Stage>)(stage => { ApplyProvider(stage); stage.Library.BlueprintsByAssetId[StolenLandsObserver.Marker] = Identify(ScriptableObject.CreateInstance<BlueprintUnitFact>(), StolenLandsObserver.Marker); }), Expected = "unrecognized" },
                new { Name = "the marker is not registered", Change = (Action<Stage>)(stage => { ApplyProvider(stage); stage.Library.BlueprintsByAssetId.Remove(StolenLandsObserver.Marker); }), Expected = "unrecognized" },
                new { Name = "registered only", Change = (Action<Stage>)(stage => Buff(stage, StolenLandsObserver.Marker)), Expected = "unrecognized" },
                new { Name = "no check when targeting", Change = (Action<Stage>)(stage => Wrap(stage, StolenLandsObserver.Marker, true, true, false)), Expected = "unrecognized" },
                new { Name = "no check in the effect", Change = (Action<Stage>)(stage => Wrap(stage, StolenLandsObserver.Marker, true, false, true)), Expected = "unrecognized" },
                new { Name = "no grant", Change = (Action<Stage>)(stage => Wrap(stage, StolenLandsObserver.Marker, false, true, true)), Expected = "unrecognized" },
                new { Name = "wrapped the same way", Change = Grants((stage, saved, grant) => { }), Expected = "shared" },
                new { Name = "granted on a made save", Change = Grants((stage, saved, grant) => { saved.Failed = Without(saved.Failed, grant); saved.Succeed = new ActionList { Actions = new GameAction[] { grant } }; }), Expected = "unrecognized" },
                new { Name = "granted to the caster", Change = Grants((stage, saved, grant) => grant.ToCaster = true), Expected = "unrecognized" },
                new { Name = "granted for one round", Change = Grants((stage, saved, grant) => grant.DurationValue = Lasts(DurationRate.Rounds, 1)), Expected = "unrecognized" },
                new { Name = "granted for ten rounds", Change = Grants((stage, saved, grant) => grant.DurationValue = Lasts(DurationRate.Rounds, 10)), Expected = "shared" },
                new { Name = "granted for two minutes", Change = Grants((stage, saved, grant) => grant.DurationValue = Lasts(DurationRate.Minutes, 2)), Expected = "unrecognized" },
                new { Name = "granted as a part of the condition", Change = Grants((stage, saved, grant) => grant.AsChild = true), Expected = "unrecognized" },
                new { Name = "granted for ever", Change = Grants((stage, saved, grant) => grant.Permanent = true), Expected = "unrecognized" },
                new { Name = "without the spell's own condition", Change = Grants((stage, saved, grant) => saved.Failed = new ActionList { Actions = new GameAction[] { grant } }), Expected = "unrecognized" },
                new { Name = "the condition outside the check", Change = (Action<Stage>)(stage =>
                    {
                        GameAction condition = null;
                        Grants((same, saved, grant) => { condition = saved.Failed.Actions[0]; saved.Failed = new ActionList { Actions = new GameAction[] { grant } }; })(stage);
                        AbilityEffectRunAction run = Effect(stage.Native);
                        var outside = ScriptableObject.CreateInstance<ContextActionConditionalSaved>();
                        outside.Succeed = new ActionList { Actions = new GameAction[0] };
                        outside.Failed = new ActionList { Actions = new[] { condition } };
                        run.Actions = new ActionList { Actions = run.Actions.Actions.Concat(new GameAction[] { outside }).ToArray() };
                    }), Expected = "unrecognized" },
                new { Name = "granted under a condition of its own", Change = Grants((stage, saved, grant) => saved.Failed = new ActionList { Actions = Without(saved.Failed, grant).Actions.Concat(Guard(Buff(stage, "0000000000000000000000000000a004"), new ActionList { Actions = new GameAction[] { grant } }).Actions).ToArray() }), Expected = "unrecognized" },
                new { Name = "granted twice", Change = Grants((stage, saved, grant) => saved.Failed = new ActionList { Actions = saved.Failed.Actions.Concat(new GameAction[] { UnityEngine.Object.Instantiate(grant) }).ToArray() }), Expected = "unrecognized" },
                new { Name = "another saving throw", Change = (Action<Stage>)(stage => { ApplyProvider(stage); Effect(stage.Native).SavingThrowType = Kingmaker.EntitySystem.Stats.SavingThrowType.Reflex; }), Expected = "unrecognized" },
                new { Name = "the marker names another identity", Change = (Action<Stage>)(stage => { ApplyProvider(stage); Identify(stage.Library.BlueprintsByAssetId[StolenLandsObserver.Marker], "0000000000000000000000000000a005"); }), Expected = "unrecognized" },
                // Half of the link is there already: only the other half may be added.
                new { Name = "targeting already asks for this mod's marker", Change = (Action<Stage>)(stage => { ApplyProvider(stage); Refuse(stage, stage.OwnMarker); }), Expected = "shared" },
                new { Name = "the effect already asks for this mod's marker", Change = (Action<Stage>)(stage => { ApplyProvider(stage); AbilityEffectRunAction run = Effect(stage.Native); run.Actions = Guard(stage.OwnMarker, run.Actions); }), Expected = "shared" }
            };
            var binding = new JObject();
            rows["binding"] = binding;
            foreach (var one in cases)
            {
                Stage stage = Fresh(product);
                string error = Build(product, stage);
                if (error != null) { findings.Add(one.Name + ": " + error); continue; }
                one.Change(stage);
                int nativeChecks = stage.Native.TargetCheckers.Length, ownChecks = stage.Own.TargetCheckers.Length;
                string nativeBefore = Sha(stage.Native), ownBefore = Sha(stage.Own);
                bool asked = Checks(stage.Native, stage.OwnMarker);
                AbilityEffectRunAction donorRun = Effect(stage.Native);
                string donorRunBefore = Text(donorRun);
                string detail, disposition = Bind(product, stage, true, true, out detail);
                string nativeAfter = Sha(stage.Native), ownAfter = Sha(stage.Own);
                string repeated = Bind(product, stage, true, true, out string ignored);
                var row = new JObject { ["disposition"] = disposition, ["detail"] = detail, ["nativeChanged"] = nativeAfter != nativeBefore, ["ownChanged"] = ownAfter != ownBefore,
                    ["repeated"] = repeated, ["repeatChanges"] = Sha(stage.Native) != nativeAfter || Sha(stage.Own) != ownAfter, ["donorEffectUnchanged"] = Text(donorRun) == donorRunBefore,
                    ["nativeChecks"] = new JArray(nativeChecks, stage.Native.TargetCheckers.Length), ["ownChecks"] = new JArray(ownChecks, stage.Own.TargetCheckers.Length) };
                binding[one.Name] = row;
                bool shared = one.Expected == "shared";
                expect(disposition == one.Expected && repeated == one.Expected, one.Name + " is " + disposition + ", then " + repeated + ", expected " + one.Expected);
                expect((bool)row["nativeChanged"] == shared && (bool)row["ownChanged"] == shared, one.Name + ": the spells changed is " + row["nativeChanged"] + "/" + row["ownChanged"]);
                expect(!(bool)row["repeatChanges"], one.Name + ": a second call changes a spell again");
                expect((bool)row["donorEffectUnchanged"], one.Name + ": the other mod's effect object was edited");
                expect((disposition == "unrecognized") == (detail != null), one.Name + ": the diagnostic names " + (detail ?? "nothing"));
                if (!shared) continue;
                int nativeAdded = asked ? 0 : 1;
                row["bothEffectsAsk"] = new JArray(Asks(stage.Native, stage.OwnMarker), Asks(stage.Own, stage.Library.BlueprintsByAssetId[StolenLandsObserver.Marker]));
                expect((bool)row["bothEffectsAsk"][0] && (bool)row["bothEffectsAsk"][1], one.Name + ": an effect does not ask for the other marker exactly once");
                expect(stage.Native.TargetCheckers.Length == nativeChecks + nativeAdded && stage.Own.TargetCheckers.Length == ownChecks, one.Name + ": the warm target caches were not renewed");
                expect(Checks(stage.Native, stage.OwnMarker) && Checks(stage.Own, stage.Library.BlueprintsByAssetId[StolenLandsObserver.Marker]), one.Name + ": targeting does not ask for the other marker");
            }

            // Published summons off: only this mod's spell may change.
            Stage hidden = Fresh(product);
            Build(product, hidden);
            ApplyProvider(hidden);
            string hiddenBefore = Sha(hidden.Native), hiddenOwn = Sha(hidden.Own);
            rows["notPublished"] = new JObject { ["disposition"] = Bind(product, hidden, false, true, out string none), ["nativeChanged"] = Sha(hidden.Native) != hiddenBefore, ["ownChanged"] = Sha(hidden.Own) != hiddenOwn };
            expect((string)rows["notPublished"]["disposition"] == "lillend-only" && !(bool)rows["notPublished"]["nativeChanged"] && (bool)rows["notPublished"]["ownChanged"], "with the summons off: " + rows["notPublished"].ToString(Newtonsoft.Json.Formatting.None));

            // The mod's files are gone but its changes are there: not a shape to build on.
            Stage orphan = Fresh(product);
            Build(product, orphan);
            ApplyProvider(orphan);
            expect(Bind(product, orphan, true, false, out none) == "unrecognized", "a marker without its mod is joined");

            // A fault after each of the two changes takes back everything.
            MethodInfo reset = product.GetType("KingmakerGunslinger.Blueprints.AlternateSummoningAdapterBuilder", true).GetMethod("ResetComponentCaches", Any);
            HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.stolen-lands-fault");
            harmony.Patch(reset, new HarmonyMethod(typeof(StolenLandsConstruction).GetMethod(nameof(FaultingReset), Any)));
            try
            {
                foreach (int after in new[] { 0, 1 })
                {
                    Stage stage = Fresh(product);
                    Build(product, stage);
                    ApplyProvider(stage);
                    string nativeBefore = Sha(stage.Native), ownBefore = Sha(stage.Own);
                    resetsUntilFault = after;
                    string thrown = null;
                    try { Bind(product, stage, true, true, out none); }
                    catch (TargetInvocationException exception) { thrown = exception.InnerException?.Message; }
                    finally { resetsUntilFault = -1; }
                    rows["faultAfter" + after] = new JObject { ["thrown"] = thrown, ["nativeRestored"] = Sha(stage.Native) == nativeBefore, ["ownRestored"] = Sha(stage.Own) == ownBefore };
                    expect(thrown == "kmg-harness-fault" && Sha(stage.Native) == nativeBefore && Sha(stage.Own) == ownBefore && !Checks(stage.Native, stage.OwnMarker), "a fault after change " + after + " leaves something behind");
                }
            }
            finally { harmony.Unpatch(reset, typeof(StolenLandsConstruction).GetMethod(nameof(FaultingReset), Any)); }

            rows["realNativeUntouched"] = Sha(realNative) == realBefore;
            expect((bool)rows["realNativeUntouched"], "the game's own spell was changed by this check");
            failure = findings.Count == 0 ? null : string.Join("; ", findings.ToArray());
            return rows;
        }

        private static void FaultingReset()
        {
            if (resetsUntilFault >= 0 && resetsUntilFault-- == 0) throw new InvalidOperationException("kmg-harness-fault");
        }

        // ---- copies ----

        private static Stage Fresh(Assembly product)
        {
            var stage = new Stage { Library = ScriptableObject.CreateInstance<LibraryScriptableObject>(), BySymbol = new Dictionary<string, BlueprintScriptableObject>() };
            typeof(LibraryScriptableObject).GetField("m_AllBlueprints", Any).SetValue(stage.Library, new List<BlueprintScriptableObject>());
            typeof(LibraryScriptableObject).GetProperty("BlueprintsByAssetId", Any).SetValue(stage.Library, new Dictionary<string, BlueprintScriptableObject>(), null);
            MethodInfo clone = product.GetType("KingmakerGunslinger.Blueprints.ExpandedSummoningAbilityBuilder", true).GetMethod("DeepCloneComponent", Any);
            stage.Native = Copy((BlueprintAbility)ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.NativeDaze), clone);
            foreach (string cache in new[] { "m_CachedAvailabilityProviders", "m_CachedTargetCheckers", "m_CachedCasterCheckers" }) typeof(BlueprintAbility).GetField(cache, Any)?.SetValue(stage.Native, null);
            stage.NativeBuff = Copy((BlueprintBuff)ResourcesLibrary.TryGetBlueprint(StolenLandsObserver.NativeBuff), clone);
            foreach (BlueprintScriptableObject blueprint in new BlueprintScriptableObject[] { stage.Native, stage.NativeBuff }) Add(stage.Library, blueprint);
            foreach (GameAction action in Saved(stage).Failed.Actions) ((ContextActionApplyBuff)action).Buff = stage.NativeBuff;
            stage.Own = Identify(ScriptableObject.CreateInstance<BlueprintAbility>(), StolenLandsObserver.OwnDaze);
            stage.OwnMarker = Identify(ScriptableObject.CreateInstance<BlueprintBuff>(), StolenLandsObserver.OwnImmunity);
            stage.BySymbol[Symbol] = stage.Own;
            stage.BySymbol[Symbol + "Buff"] = Identify(ScriptableObject.CreateInstance<BlueprintBuff>(), StolenLandsObserver.OwnBuff);
            stage.BySymbol[Symbol + "Immunity"] = stage.OwnMarker;
            return stage;
        }

        private static T Copy<T>(T original, MethodInfo clone) where T : BlueprintScriptableObject
        {
            T copy = UnityEngine.Object.Instantiate(original);
            copy.ComponentsArray = original.ComponentsArray.Select(component => (BlueprintComponent)clone.Invoke(null, new object[] { component })).ToArray();
            return Identify(copy, original.AssetGuid);
        }

        private static T Identify<T>(T blueprint, string guid) where T : BlueprintScriptableObject
        {
            typeof(BlueprintScriptableObject).GetField("m_AssetGuid", Any).SetValue(blueprint, guid);
            if (blueprint.ComponentsArray == null) blueprint.ComponentsArray = new BlueprintComponent[0];
            return blueprint;
        }

        private static void Add(LibraryScriptableObject library, BlueprintScriptableObject blueprint)
        {
            library.BlueprintsByAssetId[blueprint.AssetGuid] = blueprint;
            library.GetAllBlueprints().Add(blueprint);
        }

        private static BlueprintBuff Buff(Stage stage, string guid)
        {
            BlueprintBuff buff = Identify(ScriptableObject.CreateInstance<BlueprintBuff>(), guid);
            buff.name = "KmgLoaderCompat_Foreign";
            Add(stage.Library, buff);
            return buff;
        }

        // ---- changes to the donor ----

        /// <summary>The other mod's own code on the private copies; its option is switched on in memory for this call only.</summary>
        private static void ApplyProvider(Stage stage)
        {
            Assembly provider = StolenLandsObserver.Provider()?.Assembly;
            if (provider == null) throw new InvalidOperationException("Stolen Lands Fixes is not loaded in this process");
            object settings = provider.GetType("StolenLandsFixes.Main", true).GetProperty("Settings", Any).GetValue(null, null);
            FieldInfo option = settings.GetType().GetField("FixDazeImmunity", Any);
            bool before = (bool)option.GetValue(settings);
            option.SetValue(settings, true);
            try { provider.GetType("StolenLandsFixes.Fixes.Spells.DazeFix", true).GetMethod("Apply", Any).Invoke(null, new object[] { stage.Library }); }
            finally { option.SetValue(settings, before); }
        }

        private static void Wrap(Stage stage, string guid, bool grant, bool guard, bool targeting)
        {
            BlueprintBuff marker = Buff(stage, guid);
            if (grant)
            {
                var apply = (ContextActionApplyBuff)Foreign(stage);
                apply.Buff = marker;
                apply.DurationValue = Lasts(DurationRate.Minutes, 1);
                Saved(stage).Failed = new ActionList { Actions = Saved(stage).Failed.Actions.Concat(new GameAction[] { apply }).ToArray() };
            }
            AbilityEffectRunAction run = Effect(stage.Native);
            if (guard) run.Actions = Guard(marker, run.Actions);
            if (targeting) Refuse(stage, marker);
        }

        private static void Refuse(Stage stage, BlueprintBuff marker)
        {
            var check = ScriptableObject.CreateInstance<AbilityTargetHasFact>();
            check.CheckedFacts = new BlueprintUnitFact[] { marker };
            check.Inverted = true;
            stage.Native.ComponentsArray = stage.Native.ComponentsArray.Concat(new BlueprintComponent[] { check }).ToArray();
        }

        /// <summary>The same change as the other mod's, with its grant altered before the check goes around it.</summary>
        private static Action<Stage> Grants(Action<Stage, ContextActionConditionalSaved, ContextActionApplyBuff> change)
        {
            return stage =>
            {
                ContextActionConditionalSaved saved = Saved(stage);
                Wrap(stage, StolenLandsObserver.Marker, true, true, true);
                change(stage, saved, (ContextActionApplyBuff)saved.Failed.Actions.Last());
            };
        }

        private static ActionList Without(ActionList list, GameAction one) => new ActionList { Actions = list.Actions.Where(action => !ReferenceEquals(action, one)).ToArray() };

        private static ContextDurationValue Lasts(DurationRate rate, int count) => new ContextDurationValue { Rate = rate, DiceType = Kingmaker.RuleSystem.DiceType.Zero, DiceCountValue = 0, BonusValue = count };

        private static GameAction Foreign(Stage stage)
        {
            var apply = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            apply.Buff = Buff(stage, "0000000000000000000000000000a003");
            apply.DurationValue = ((ContextActionApplyBuff)Saved(stage).Failed.Actions[0]).DurationValue;
            return apply;
        }

        private static ActionList Guard(BlueprintBuff buff, ActionList actions)
        {
            var absent = ScriptableObject.CreateInstance<ContextConditionHasBuff>();
            absent.Buff = buff;
            absent.Not = true;
            var guard = ScriptableObject.CreateInstance<Conditional>();
            guard.ConditionsChecker = new ConditionsChecker { Operation = Operation.And, Conditions = new Condition[] { absent } };
            guard.IfTrue = new ActionList { Actions = actions.Actions };
            guard.IfFalse = new ActionList { Actions = new GameAction[0] };
            return new ActionList { Actions = new GameAction[] { guard } };
        }

        private static AbilityEffectRunAction Effect(BlueprintAbility spell) => spell.ComponentsArray.OfType<AbilityEffectRunAction>().Single();
        private static ContextActionConditionalSaved Saved(Stage stage) => (ContextActionConditionalSaved)Effect(stage.Native).Actions.Actions.Single();

        private static bool Checks(BlueprintAbility spell, BlueprintScriptableObject marker)
        {
            return spell.TargetCheckers.OfType<AbilityTargetHasFact>().Any(check => check.Inverted && check.CheckedFacts.Any(fact => ReferenceEquals(fact, marker)));
        }

        /// <summary>Whether the whole effect stands behind exactly one check for the marker.</summary>
        private static bool Asks(BlueprintAbility spell, BlueprintScriptableObject marker)
        {
            int asked = 0;
            ActionList list = Effect(spell).Actions;
            while (list.Actions.Length == 1 && list.Actions[0] is Conditional)
            {
                var guard = (Conditional)list.Actions[0];
                asked += (guard.ConditionsChecker.Conditions ?? new Condition[0]).OfType<ContextConditionHasBuff>().Count(one => one.Not && ReferenceEquals(one.Buff, marker));
                list = guard.IfTrue;
            }
            return asked == 1;
        }

        // ---- the product ----

        private static string Build(Assembly product, Stage stage)
        {
            try
            {
                product.GetType(Builder, true).GetMethod("ConfigureLillendDaze32", Any).Invoke(null, new object[] { stage.Library, stage.BySymbol });
                return null;
            }
            catch (TargetInvocationException exception) { return exception.InnerException?.ToString(); }
        }

        private static string Bind(Assembly product, Stage stage, bool published, bool providerRuns, out string detail)
        {
            var arguments = new object[] { stage.Library, stage.Own, stage.OwnMarker, published, providerRuns, null };
            var disposition = (string)product.GetType(Adapter, true).GetMethod("Bind", Any).Invoke(null, arguments);
            detail = (string)arguments[5];
            return disposition;
        }

        private static string Sha(BlueprintScriptableObject blueprint) => (string)StolenLandsObserver.Graph(blueprint)["sha256"];
        private static string Text(AbilityEffectRunAction run) => StolenLandsObserver.Describe(run).ToString(Newtonsoft.Json.Formatting.None);
    }
}
