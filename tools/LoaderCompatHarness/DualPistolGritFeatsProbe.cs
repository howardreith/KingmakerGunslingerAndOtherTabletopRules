using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View.Equipment;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Grit feats and automated dual-pistol handling on a development candidate. Units are disposable level-1 fixtures
    /// whose feats are added directly (synthetic: they prove behavior, not that the build route is obtainable). Records
    /// the module's publication, the Gun Twirling feint (payment on success and failure, range, visibility, focused
    /// firearm, strict melee-only benefit, no ammunition), Gun Twirling's free holster through the native charge path,
    /// a BAB 6 dual full attack with paper cartridges, pistol Rapid Reload, Gun Twirling and Quick Draw, and Amateur
    /// Gunslinger / Extra Grit pools through a rest notification.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string WeaponFocusParametrized = "1e1f627d26ad36f43bbd26cc2bf8ac7e";
        private const string WeaponFocusPistolParam = "8b39bd79d27048dda58e0a513e529f2c";
        private const string DazzlingDisplayFeature = "bcbd674ec70ff6f4894bb5f07b6f4095";
        private const string RapidReloadPistolChoice = "070f4f07b5164d8a82d647a93539746d";
        private const string GunTwirlingFeat = "a915aabd17714a56b410de0dff7dad42";
        private const string GunTwirlingFeintAbility = "a2cf1686dcca4c5b925ad41622a0c63b";
        private const string GunTwirlingFeintTarget = "24a97d57a4514e0ca559e5cedaa06670";
        private const string AmateurGunslingerFeat = "c77c65ba2b6d46588d2d8455299c88a8";
        private const string ExtraGritFeat = "b53c4d4da54f42609f6fd7b54eaafc76";
        private const string AmateurExchange = "90eac1e1ef0e462f88ef9f54e2da7550";

        private IEnumerator<object> DualPistolGritFeats()
        {
            Game.Instance.IsPaused = true;
            Record["module"] = (string)ProductStatic("KingmakerGunslinger.GritFeats.GritFeatsModule", "Status");
            var basic = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(BasicFeatSelection);
            var combat = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(CombatFeatSelection);
            Func<BlueprintFeatureSelection, string, bool> offers = (s, g) => s != null && s.AllFeatures.Any(f => f != null && f.AssetGuid == g);
            var progression = ((BlueprintCharacterClass)Blueprint<BlueprintCharacterClass>("class")).Progression;
            Record["publication"] = new JObject
            {
                ["basicAmateur"] = offers(basic, AmateurGunslingerFeat),
                ["basicExtraGrit"] = offers(basic, ExtraGritFeat),
                ["basicGunTwirling"] = offers(basic, GunTwirlingFeat),
                ["combatExtraGrit"] = offers(combat, ExtraGritFeat),
                ["combatGunTwirling"] = offers(combat, GunTwirlingFeat),
                ["combatAmateur"] = offers(combat, AmateurGunslingerFeat),
                ["gunslingerLevel1Exchange"] = progression.LevelEntries.First(e => e.Level == 1).Features.Any(f => f != null && f.AssetGuid == AmateurExchange)
            };

            FindProjectileLane(out Vector3 from, out Vector3 to);
            var silenced = SilenceOthers();
            try
            {
                var feint = new JObject();
                Record["feint"] = feint;
                foreach (object wait in FeintCases(from, to, feint)) yield return wait;
                var holster = new JObject();
                Record["gunTwirlingHolster"] = holster;
                foreach (object wait in HolsterCases(from, to, holster)) yield return wait;
                // The automated full attack is exercised by the legitimately built Gunslinger (dualPistolLevelUpRoute).
                var pools = new JObject();
                Record["gritPools"] = pools;
                foreach (object wait in GritPools(from, pools)) yield return wait;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private static Feature AddFeat(UnitEntityData unit, string guid, FeatureParam param = null)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);
            if (blueprint == null) throw new InvalidOperationException("missing feature " + guid);
            Feature feature = unit.Descriptor.Progression.Features.AddFeature(blueprint);
            if (param != null) feature.Param = param;
            return feature;
        }

        private static FeatureParam PistolFocusParam()
        {
            return new FeatureParam(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(WeaponFocusPistolParam));
        }

        private int GritOf(UnitEntityData unit) => unit.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>("grit"));

        private IEnumerable<object> FeintCases(Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("FeintWitness", from, Vector3.Lerp(from, to, 0.9f), out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            UnitEntityData far = SpawnHostile(actor, from + (to - from).normalized * 11f);
            far.IsBrainActive = false;
            far.Descriptor.State.AddCondition(UnitCondition.CantMove);
            try
            {
                SetRounds(primary, true);
                var ability = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GunTwirlingFeintAbility);
                var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(GunTwirlingFeintTarget);
                row["withoutFeatGranted"] = actor.Descriptor.Abilities.GetAbility(ability) != null;
                AddFeat(actor, DazzlingDisplayFeature);
                AddFeat(actor, GunTwirlingFeat);
                Ability granted = actor.Descriptor.Abilities.GetAbility(ability);
                row["grantedByFeat"] = granted != null;
                row["availableWithoutWeaponFocus"] = granted != null && new AbilityData(granted).IsAvailableForCast;
                Feature focus = AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
                row["availableWithPistolFocus"] = granted != null && new AbilityData(granted).IsAvailableForCast;
                row["targetDistanceFeet"] = Math.Round(actor.DistanceTo(target) * FeetPerMeter, 1);
                row["farDistanceFeet"] = Math.Round(actor.DistanceTo(far) * FeetPerMeter, 1);
                var data = new AbilityData(granted);
                row["targetHasLineOfSightToActor"] = target.HasLOS(actor);
                row["canTargetNear"] = data.CanTarget(new TargetWrapper(target));
                row["canTargetBeyond30Feet"] = data.CanTarget(new TargetWrapper(far));
                target.Descriptor.State.AddCondition(UnitCondition.Blindness);
                row["canTargetBlindTarget"] = data.CanTarget(new TargetWrapper(target));
                target.Descriptor.State.RemoveCondition(UnitCondition.Blindness);

                // Failure: the attempt is performed and its grit is spent.
                actor.Descriptor.Stats.SkillPersuasion.AddModifier(-100, (GameLogicComponent)null, ModifierDescriptor.None);
                int gritBefore = GritOf(actor);
                int rollsBefore = observer.Shots.Count;
                var failed = Use(actor, ability, target, new JObject());
                double t0 = Now();
                yield return Until("the failed feint", () => failed.IsFinished || Now() > t0 + 6, 30);
                row["failure"] = new JObject { ["command"] = failed.Result.ToString(), ["gritBefore"] = gritBefore, ["gritAfter"] = GritOf(actor),
                    ["feinted"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == buff), ["roundsAfter"] = Loaded(primary),
                    ["attackRollsByFeint"] = observer.Shots.Count - rollsBefore };
                actor.Descriptor.Stats.SkillPersuasion.AddModifier(200, (GameLogicComponent)null, ModifierDescriptor.None);
                actor.CombatState.Cooldown.StandardAction = 0f;
                gritBefore = GritOf(actor);
                rollsBefore = observer.Shots.Count;
                var passed = Use(actor, ability, target, new JObject());
                t0 = Now();
                yield return Until("the successful feint", () => passed.IsFinished || Now() > t0 + 6, 30);
                bool feinted = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == buff);
                row["success"] = new JObject { ["command"] = passed.Result.ToString(), ["gritBefore"] = gritBefore, ["gritAfter"] = GritOf(actor),
                    ["feinted"] = feinted, ["roundsAfter"] = Loaded(primary), ["attackRollsByFeint"] = observer.Shots.Count - rollsBefore };
                Game.Instance.IsPaused = true;

                // Strict benefit: a pistol shot is not flat-footed and keeps the feint; another attacker gets nothing; the
                // performer's melee attack (unarmed strike) is flat-footed and consumes it. Controls: the same attacks
                // without the feint, with the target in combat, able to act and aware of both attackers.
                UnitEntityData ally = SpawnFriendly("FeintAlly", from + Vector3.right * 1.5f);
                Fight(actor, target);
                Fight(ally, target);
                yield return Until("the feint target to be able to act in combat", () => target.CombatState.CanActInCombat, 10);
                Game.Instance.IsPaused = true;
                row["targetCanActInCombat"] = target.CombatState.CanActInCombat;
                row["meleeWeapon"] = actor.Body.EmptyHandWeapon.Blueprint.name;
                // Control: the ally never benefits from the feint, so its melee result is the target's baseline.
                var allyControl = Rulebook.Trigger(new RuleAttackWithWeapon(ally, target, ally.Body.EmptyHandWeapon, 0));
                row["controlAllyMeleeFlatFooted"] = allyControl.AttackRoll.IsTargetFlatFooted;
                var shot = Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, primary, 0));
                row["rangedShotFlatFooted"] = shot.AttackRoll.IsTargetFlatFooted;
                row["feintAfterRangedShot"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == buff);
                var allyRoll = Rulebook.Trigger(new RuleAttackWithWeapon(ally, target, ally.Body.EmptyHandWeapon, 0));
                row["otherAttackerFlatFooted"] = allyRoll.AttackRoll.IsTargetFlatFooted;
                var melee = Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, actor.Body.EmptyHandWeapon, 0));
                row["performerMeleeFlatFooted"] = melee.AttackRoll.IsTargetFlatFooted;
                row["feintAfterMelee"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == buff);
                var melee2 = Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, actor.Body.EmptyHandWeapon, 0));
                row["secondPerformerMeleeFlatFooted"] = melee2.AttackRoll.IsTargetFlatFooted;
                RemoveWitness(ally);
                spawned.Remove(ally);

                // Range: a target beyond 30 feet is approached first; the feint resolves within 30 feet.
                actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                Fight(actor, far);
                var toFar = Use(actor, ability, far, new JObject());
                double tf = Now();
                yield return Until("the feint against the far target", () => toFar.IsFinished || Now() > tf + 10, 40);
                row["farFeint"] = new JObject { ["command"] = toFar.Result.ToString(), ["acted"] = toFar.IsActed,
                    ["distanceFeetWhenFinished"] = Math.Round(actor.DistanceTo(far) * FeetPerMeter, 1) };
            }
            finally
            {
                RemoveWitness(far);
                spawned.Remove(far);
            }
            ReleaseWitness(actor, target);
        }

        /// <summary>Counts native StartCombatChangeAnimation calls per unit (the charged equipment-change path).</summary>
        private sealed class ChargeReader : IDisposable
        {
            internal static readonly Dictionary<UnitEntityData, int> Starts = new Dictionary<UnitEntityData, int>();
            private readonly HarmonyInstance harmony = HarmonyInstance.Create("KMG.LoaderCompat.ChargeReader." + Guid.NewGuid().ToString("N"));
            private readonly MethodInfo method = AccessTools.Method(typeof(UnitViewHandsEquipment), "StartCombatChangeAnimation");
            internal ChargeReader()
            {
                Starts.Clear();
                harmony.Patch(method, new HarmonyMethod(typeof(ChargeReader).GetMethod(nameof(Before), BindingFlags.Static | BindingFlags.NonPublic)), null);
            }
            private static void Before(UnitViewHandsEquipment __instance)
            {
                UnitEntityData unit = __instance == null ? null : __instance.Owner;
                if (unit == null || __instance.IsDollRoom) return;
                Starts[unit] = Starts.TryGetValue(unit, out int n) ? n + 1 : 1;
            }
            internal static int For(UnitEntityData unit) => Starts.TryGetValue(unit, out int n) ? n : 0;
            public void Dispose() { harmony.Unpatch(method, HarmonyPatchType.Prefix, harmony.Id); }
        }

        private IEnumerable<object> ObserveChange(UnitEntityData unit, Action change, JObject row, string name)
        {
            yield return Until(name + ": unit can act in combat", () => unit.CombatState.CanActInCombat, 10);
            unit.CombatState.Cooldown.MoveAction = 0f;
            unit.CombatState.Cooldown.StandardAction = 0f;
            int startsBefore = ChargeReader.For(unit);
            float move = 0f, standard = 0f;
            change();
            double started = Now();
            yield return Until(name + " charge window", () =>
            {
                move = Math.Max(move, unit.CombatState.Cooldown.MoveAction);
                standard = Math.Max(standard, unit.CombatState.Cooldown.StandardAction);
                return Now() >= started + 2.5d;
            }, 30);
            row[name] = new JObject
            {
                ["nativeChargedPathStarted"] = ChargeReader.For(unit) > startsBefore,
                ["maxMoveCooldown"] = Math.Round(move, 2),
                ["maxStandardCooldown"] = Math.Round(standard, 2),
                ["grit"] = GritOf(unit)
            };
        }

        private IEnumerable<object> HolsterCases(Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("HolsterWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            using (new ChargeReader())
            {
                var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
                AddFeat(actor, DazzlingDisplayFeature);
                AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
                AddFeat(actor, GunTwirlingFeat);
                Fight(actor, target);
                yield return GameSeconds(0.6);
                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.RemoveItem(false), row, "gunTwirlingWithoutQuickDrawStow")) yield return w;
                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.InsertItem(secondary), row, "withoutQuickDrawDraw")) yield return w;
                AddFeat(actor, quickDraw.AssetGuid);
                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.RemoveItem(false), row, "gunTwirlingQuickDrawGritStow")) yield return w;
                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.InsertItem(secondary), row, "quickDrawDraw")) yield return w;
                var grit = Blueprint<BlueprintAbilityResource>("grit");
                actor.Descriptor.Resources.Spend(grit, GritOf(actor));
                foreach (object w in ObserveChange(actor, () => actor.Body.SecondaryHand.RemoveItem(false), row, "gunTwirlingQuickDrawNoGritStow")) yield return w;
                foreach (object w in ObserveChange(actor, () => actor.Body.CurrentHandEquipmentSetIndex = 1, row, "quickDrawSetSwitchStowPrimary")) yield return w;
                foreach (object w in ObserveChange(actor, () => actor.Body.CurrentHandEquipmentSetIndex = 0, row, "quickDrawSetSwitchDrawPrimary")) yield return w;
                if (secondary.Wielder == null) secondary.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> AutomatedFullAttack(Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("AutomationWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
            var paper = (BlueprintItem)Member(ammunition, "PaperCartridge");
            var inventory = Game.Instance.Player.Inventory;
            int paperBefore = inventory.Count(paper);
            inventory.Add(paper, 6);
            DualProjectileTrace trace = null;
            try
            {
                actor.Descriptor.Stats.BaseAttackBonus.AddModifier(5, (GameLogicComponent)null, ModifierDescriptor.None);
                row["fixture"] = "synthetic: level-1 Gunslinger with +5 base attack bonus (BAB 6) and directly added feats";
                var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
                AddFeat(actor, DazzlingDisplayFeature);
                AddFeat(actor, WeaponFocusParametrized, PistolFocusParam());
                AddFeat(actor, GunTwirlingFeat);
                AddFeat(actor, quickDraw.AssetGuid);
                AddFeat(actor, RapidReloadPistolChoice);
                object mode = ProductStatic(Bootstrap, "PaperCartridgeMode");
                var toggleBlueprint = (BlueprintActivatableAbility)Member(mode, "Ability");
                var toggle = (ActivatableAbility)(actor.Descriptor.ActivatableAbilities.RawFacts.FirstOrDefault(a => a.Blueprint == toggleBlueprint)
                    ?? actor.Descriptor.AddFact(toggleBlueprint));
                toggle.IsOn = true;
                var reload = actor.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                actor.AutoUseAbility = reload == null ? null : new AbilityData(reload);
                row["autoUseReload"] = actor.AutoUseAbility != null;
                SetRounds(primary, true);
                SetRounds(secondary, true);
                row["gritBefore"] = GritOf(actor);
                row["paperBefore"] = inventory.Count(paper);
                yield return GameSeconds(0.3);
                trace = new DualProjectileTrace(actor, Camera.main, name => Capture("automation-" + name));
                row["launches"] = trace.Launches;
                int before = observer.Shots.Count;
                long reloadsBefore = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "ContinuationReloads");
                QueueNatural(19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target);
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("the automated full attack", () => { trace.SampleFlight(); return command.IsFinished || Now() > started + 10d; }, 60);
                CancelNatural();
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon),
                    ["attackBonusWithoutAdditional100"] = s.Key.AttackBonus - 100
                }));
                row["continuationReloads"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "ContinuationReloads") - reloadsBefore;
                row["paperAfter"] = inventory.Count(paper);
                row["gritAfter"] = GritOf(actor);
                row["loadedAfter"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
            }
            finally
            {
                CancelNatural();
                trace?.Dispose();
                inventory.Remove(paper, inventory.Count(paper) - paperBefore);
                row["paperRestored"] = inventory.Count(paper) == paperBefore;
            }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> GritPools(Vector3 from, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData unit = SpawnFriendly("AmateurWitness", from);
            unit.Descriptor.Stats.Wisdom.BaseValue = 18;
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            row["fixture"] = "synthetic: non-Gunslinger unit with directly added feats; the rest is a native IRestFinishedHandler notification after the native per-unit resource restore";
            row["gritResourceBefore"] = unit.Descriptor.Resources.ContainsResource(grit);
            AddFeat(unit, AmateurGunslingerFeat);
            row["afterAmateur"] = new JObject { ["hasResource"] = unit.Descriptor.Resources.ContainsResource(grit),
                ["amount"] = unit.Descriptor.Resources.GetResourceAmount(grit), ["max"] = grit.GetMaxAmount(unit.Descriptor) };
            row["afterNativeRestoreBeforeRestEvent"] = Rest(unit, grit, notify: false);
            row["afterRest"] = Rest(unit, grit, notify: true);
            AddFeat(unit, ExtraGritFeat);
            row["afterExtraGritRest"] = Rest(unit, grit, notify: true);
            var extraGrit = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ExtraGritFeat);
            var repeat = extraGrit.GetComponents<Prerequisite>().Select(p => new JObject { ["type"] = p.GetType().Name, ["passes"] = p.Check(null, unit.Descriptor, null) });
            row["extraGritPrerequisitesForSecondRankWithoutGunslinger"] = new JArray(repeat);
            yield return GameSeconds(0.1);
            RemoveWitness(unit);
            spawned.Remove(unit);
        }

        private static JObject Rest(UnitEntityData unit, BlueprintAbilityResource grit, bool notify)
        {
            unit.Descriptor.Resources.Restore(grit);
            if (notify)
            {
                var status = new Kingmaker.Controllers.Rest.RestStatus();
                var succeeded = typeof(Kingmaker.Controllers.Rest.RestStatus).GetProperty("RestSucceeded", Any);
                if (succeeded != null && succeeded.CanWrite) succeeded.SetValue(status, true, null);
                else typeof(Kingmaker.Controllers.Rest.RestStatus).GetField("RestSucceeded", Any)?.SetValue(status, true);
                Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IRestFinishedHandler>(h => h.HandleRestFinished(status));
            }
            return new JObject { ["amount"] = unit.Descriptor.Resources.GetResourceAmount(grit),
                ["max"] = grit.GetMaxAmount(unit.Descriptor) };
        }
    }
}
