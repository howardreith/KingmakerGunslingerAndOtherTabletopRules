using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.AbilityTarget;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Tooltip;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>Counts what the engine itself reports: weapon attacks, saving throws, spell resistance, attacks of opportunity, and whom a spell was aimed at.</summary>
    internal sealed class TentacleWitness : IDisposable, IGlobalRulebookHandler<RuleAttackWithWeapon>, IRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleDealDamage>, IRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleSavingThrow>,
        IRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleSpellResistanceCheck>, IRulebookHandler<RuleSpellResistanceCheck>, IGlobalRulebookHandler<RuleSkillCheck>, IRulebookHandler<RuleSkillCheck>, IGlobalRulebookSubscriber, IApplyAbilityEffectHandler, IGlobalSubscriber
    {
        internal readonly List<RuleAttackWithWeapon> Attacks = new List<RuleAttackWithWeapon>();
        internal readonly List<RuleDealDamage> Dealt = new List<RuleDealDamage>();
        internal readonly List<string> Saves = new List<string>(), Resistance = new List<string>(), AimedAt = new List<string>(), Skills = new List<string>();
        internal int Opportunity { get { return Attacks.Count(value => value.IsAttackOfOpportunity); } }
        internal TentacleWitness() { EventBus.Subscribe(this); }
        public void Dispose() { EventBus.Unsubscribe(this); }
        internal void Clear() { Attacks.Clear(); Dealt.Clear(); Saves.Clear(); Resistance.Clear(); AimedAt.Clear(); }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { Attacks.Add(evt); }
        public void OnEventAboutToTrigger(RuleDealDamage evt) { }
        public void OnEventDidTrigger(RuleDealDamage evt) { Dealt.Add(evt); }
        public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
        public void OnEventDidTrigger(RuleSavingThrow evt) { Saves.Add(evt.Initiator.UniqueId); }
        public void OnEventAboutToTrigger(RuleSpellResistanceCheck evt) { }
        public void OnEventDidTrigger(RuleSpellResistanceCheck evt) { Resistance.Add(evt.Target.UniqueId); }
        public void OnEventAboutToTrigger(RuleSkillCheck evt) { }
        public void OnEventDidTrigger(RuleSkillCheck evt) { Skills.Add(evt.Initiator.UniqueId); }
        public void OnAbilityEffectApplied(AbilityExecutionContext context) { }
        public void OnTryToApplyAbilityEffect(AbilityExecutionContext context, TargetWrapper target) { if (target != null && target.Unit != null) AimedAt.Add(target.Unit.UniqueId); }
        public void OnAbilityEffectAppliedToTarget(AbilityExecutionContext context, TargetWrapper target) { }
    }

    /// <summary>Sets the seed right before the product's own cone rolls its two dice, so that a free shot does not misfire. Nothing else is altered.</summary>
    internal static class TentacleCone
    {
        private const string Id = "kmg.loadercompat.blacktentacles.cone";
        private static Harmony12.HarmonyInstance harmony;
        private static int seed;

        internal static void Install(MethodInfo target, int chosen)
        {
            seed = chosen;
            harmony = Harmony12.HarmonyInstance.Create(Id);
            harmony.Patch(target, new Harmony12.HarmonyMethod(typeof(TentacleCone).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)));
        }

        internal static void Remove() { if (harmony != null) harmony.UnpatchAll(Id); harmony = null; }
        private static void Before() { UnityEngine.Random.InitState(seed); }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private const string ControlType = "KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl";

        private TentacleWitness OwnWitness()
        {
            var witness = new TentacleWitness();
            tentacles.Own("rule witness", witness.Dispose);
            return witness;
        }

        /// <summary>
        /// Casts by the native cast rule, without a command: for a second caster or a moment inside another's command. The game
        /// carries the cast out in a later frame, so the caller has to wait for the field.
        /// </summary>
        private void Conjure(TentacleStage stage, UnitEntityData caster, Vector3 point, int natural)
        {
            Ability lent = caster.Descriptor.Abilities.GetAbility(stage.Spell) ?? caster.Descriptor.AddFact<Ability>(stage.Spell);
            TentacleTrace.FieldSeeds.Enqueue(Seed(natural));
            Rulebook.Trigger(new RuleCastSpell(new AbilityData(lent), new TargetWrapper(point)));
        }

        private object FieldStarts(TentacleStage stage, int fields)
        {
            return Running("the field", () => stage.Fields.Length == fields && stage.Fields.All(area => (int)TentacleTrace.Read(stage.State(area), "Round") >= 0), 10);
        }

        private object FieldsEnd(TentacleStage stage)
        {
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            return Running("the fields' end", () => stage.Fields.Length == 0 && (int)ProductStatic(TentacleViews, "OpenCount") == 0, 15);
        }

        private static string[] HeldIn(TentacleStage stage, AreaEffectEntityData area)
        {
            return Game.Instance.State.Units.Where(unit => unit != null && unit.Buffs.Enumerable.Any(buff => ReferenceEquals(buff.Blueprint, stage.Held) && buff.SourceAreaEffectId == area.UniqueId))
                .Select(unit => unit.UniqueId).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        }

        private object ViewOf(AreaEffectEntityData area) { return Product(TentacleViews).GetMethod("For", Any).Invoke(null, new object[] { area }); }

        private string[] ShownIn(AreaEffectEntityData area)
        {
            object view = ViewOf(area);
            return view == null ? new string[0] : ((IEnumerable<string>)TentacleTrace.Read(view, "Shown")).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        }

        // ---- R6-F1: abilities that strike with both hands -------------------------------------------------------------------

        private IEnumerable<object> TentacleAttacks(TentacleStage stage)
        {
            var row = new JObject();
            Record["attacks"] = row;
            TentacleWitness witness = OwnWitness();
            UnitEntityData foe = stage.Foe;
            foe.Stats.AdditionalCMD.BaseValue += 80;
            foe.Stats.HitPoints.BaseValue = 900;
            stage.Main.Position = stage.Centre - stage.Away * 12f;
            UnitEntityData gunner = Gunslinger("TentacleGunner", stage.Centre, 11, 18);
            gunner.IsBrainActive = false;
            gunner.Stats.HitPoints.BaseValue = 300;
            yield return Running("the gunslinger", () => gunner.IsInState, 10);
            gunner.JoinCombat();
            foe.Position = stage.Centre - stage.Away * 2f;
            BlueprintAbility scatter = Blueprint<BlueprintAbility>("scatter"), torso = Blueprint<BlueprintAbility>("torso"), reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            foreach (BlueprintAbility ability in new[] { scatter, torso, reload }) if (gunner.Descriptor.Abilities.GetAbility(ability) == null) gunner.Descriptor.AddFact(ability);

            Func<ItemEntityWeapon, int> rounds = weapon => (int)ItemProof(weapon)["loadedRounds"];
            Func<string, string, BlueprintAbility, bool, IEnumerable<object>> attempt = (label, kind, ability, interrupted) => AttemptShot(stage, witness, row, gunner, foe, label, kind, ability, interrupted);
            foreach (object wait in attempt("freeScatterShot", "Blunderbuss", scatter, false)) yield return wait;
            foreach (object wait in attempt("freeTargetingTorso", "Musket", torso, false)) yield return wait;
            // Two more that fire the gun by themselves: the cone of a loaded Dragon's Breath Cartridge, and Stop Bleeding.
            object cartridges = Product("KingmakerGunslinger.GunChemist.AlchemicalCartridgeRuntime").GetProperty("Blueprints", Any).GetValue(null, null);
            BlueprintAbility dragon = (BlueprintAbility)Member(cartridges, "DragonsBreathCone"), cure = Blueprint<BlueprintAbility>("stopBleeding");
            foreach (BlueprintAbility ability in new[] { dragon, cure }) if (gunner.Descriptor.Abilities.GetAbility(ability) == null) gunner.Descriptor.AddFact(ability);
            tentacles.Own("the cone's dice", TentacleCone.Remove);
            TentacleCone.Install(Product(ResolutionRuntimeType).GetMethod("Execute", Any), SeedD6Pair(4, 5));
            foreach (object wait in attempt("freeDragonsBreath", "Blunderbuss", dragon, false)) yield return wait;
            foreach (object wait in attempt("freeStopBleeding", "Musket", cure, false)) yield return wait;
            // The hold begins after the order and before the shot.
            foreach (object wait in attempt("holdBeginsAfterTheOrder", "Blunderbuss", scatter, true)) yield return wait;
            Expect(OnUnit(gunner, stage.Held) != null, "the fixture needs the gunslinger held");
            foreach (object wait in attempt("heldScatterShot", "Blunderbuss", scatter, false)) yield return wait;
            foreach (object wait in attempt("heldTargetingTorso", "Musket", torso, false)) yield return wait;
            foreach (object wait in attempt("heldPistolTargetingTorso", "Pistol", torso, false)) yield return wait;
            foreach (object wait in attempt("heldDragonsBreath", "Blunderbuss", dragon, false)) yield return wait;
            foreach (object wait in attempt("heldStopBleeding", "Musket", cure, false)) yield return wait;
            foreach (object wait in attempt("heldPistolStopBleeding", "Pistol", cure, false)) yield return wait;
            Expect(OnUnit(gunner, stage.Held) != null, "the fixture lost its hold");
            yield return FieldsEnd(stage);
            foreach (object wait in attempt("holdBeginsAfterTheConeIsOrdered", "Blunderbuss", dragon, true)) yield return wait;
            foreach (string name in new[] { "freeDragonsBreath", "freeStopBleeding", "heldPistolStopBleeding" })
                Expect((bool)row[name]["offered"] && (int)row[name]["roundsSpent"] == 1 && (double)row[name]["standardCooldown"] > 0 && (string)row[name]["result"] == "Success", name + ": a legal shot was not fired");
            Expect((int)row["freeDragonsBreath"]["cones"] == 1 && (int)row["freeDragonsBreath"]["damageDealt"] > 0 && (bool)row["freeStopBleeding"]["bleedingEnded"] && (bool)row["heldPistolStopBleeding"]["bleedingEnded"], "the legal shots had no effect");
            foreach (string name in new[] { "holdBeginsAfterTheConeIsOrdered", "heldDragonsBreath", "heldStopBleeding" })
                Expect((bool)row[name]["offered"] == (name == "holdBeginsAfterTheConeIsOrdered") && (bool)row[name]["held"] && (int)row[name]["cones"] == 0 && (int)row[name]["damageDealt"] == 0 && (int)row[name]["roundsSpent"] == 0 && (int)row[name]["gritSpent"] == 0 &&
                    (double)row[name]["standardCooldown"] == 0 && (string)row[name]["loadedAfter"] == (string)row[name]["loadedBefore"], name + ": a two-handed gun was fired, or its refusal cost something");
            Expect(!(bool)row["heldStopBleeding"]["bleedingEnded"] && ((string)row["heldDragonsBreath"]["reason"]).Contains("two-handed") && ((string)row["heldStopBleeding"]["reason"]).Contains("two-handed"), "a refused shot had an effect, or does not say why");
            foreach (string name in new[] { "freeScatterShot", "freeTargetingTorso", "heldPistolTargetingTorso" })
                Expect((bool)row[name]["offered"] && (int)row[name]["attacks"] > 0 && (int)row[name]["roundsSpent"] == 1 && (double)row[name]["standardCooldown"] > 0, name + ": a legal shot was not fired");
            foreach (string name in new[] { "holdBeginsAfterTheOrder", "heldScatterShot", "heldTargetingTorso" })
                Expect((bool)row[name]["offered"] == (name == "holdBeginsAfterTheOrder") && (int)row[name]["attacks"] == 0 && (int)row[name]["roundsSpent"] == 0 && (int)row[name]["gritSpent"] == 0 && (double)row[name]["standardCooldown"] == 0,
                    name + ": a two-handed shot was fired, or its refusal cost something");
            Expect(((string)row["heldScatterShot"]["reason"]).Contains("two-handed"), "the refusal does not say why");

            yield return FieldsEnd(stage);
            foreach (object wait in TentacleReloads(stage, witness, row, gunner, foe, reload)) yield return wait;
        }

        private static long Discharges(string kind) { return Convert.ToInt64(ProductStatic("KingmakerGunslinger.Firing.FirearmDischargeRuntimeDiagnostics", kind)); }

        /// <summary>
        /// One pistol, an empty other hand, spare cartridges, Rapid Reload, automatic reloading and several attacks: everything a
        /// free reload needs, except that a held gunslinger has one hand. The same gunslinger, held and free.
        /// </summary>
        private IEnumerable<object> TentacleReloads(TentacleStage stage, TentacleWitness witness, JObject rows, UnitEntityData gunner, UnitEntityData foe, BlueprintAbility reload)
        {
            var row = new JObject();
            rows["reloads"] = row;
            AddFeat(gunner, RapidReloadPistolChoice);
            var lightningUsed = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("b35b22a49a4c4645a1b730698d35837d");
            var lightning = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("13626eb6f20248b5934172c3270d167f");
            row["lightningReloadKnown"] = gunner.Descriptor.Abilities.GetAbility(lightning) != null;
            using (var supplies = new AmmunitionScope())
            {
                supplies.Exactly(0, 0, 20);
                PaperMode(gunner, true);
                AutoUseReload(gunner);
                foreach (string[] one in new[] { new[] { "heldLoaded", "held", "loaded" }, new[] { "freeLoaded", "free", "loaded" }, new[] { "heldEmpty", "held", "empty" }, new[] { "freeEmpty", "free", "empty" } })
                {
                    bool held = one[1] == "held";
                    var shots = new JObject();
                    row[one[0]] = shots;
                    ItemEntityWeapon pistol = Equip(gunner, Firearm("Pistol"));
                    if (one[2] == "loaded") LoadRound(pistol);
                    supplies.Exactly(0, 0, 20);
                    gunner.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                    if (held) { Conjure(stage, stage.Caster, stage.Centre, 20); yield return Running("the hold", () => OnUnit(gunner, stage.Held) != null, 10); }
                    Ready(gunner);
                    yield return Running("the pistol in hand", WaitSeconds(0.6), 10);
                    int grit = Grit(gunner);
                    var button = new AbilityData(gunner.Descriptor.Abilities.GetAbility(reload));
                    shots["held"] = OnUnit(gunner, stage.Held) != null;
                    shots["reloadOffered"] = button.IsAvailableForCast;
                    shots["reloadReason"] = button.IsAvailableForCast ? null : button.GetUnavailableReason();
                    shots["lightningOffered"] = gunner.Descriptor.Abilities.GetAbility(lightning) != null && new AbilityData(gunner.Descriptor.Abilities.GetAbility(lightning)).IsAvailableForCast;
                    witness.Clear();
                    long fired = Discharges("Fired"), clicked = Discharges("EmptyRejected");
                    var attack = new UnitAttack(foe) { ForceFullAttack = true };
                    gunner.Commands.Run(attack);
                    yield return Running("the attack", () => attack.IsFinished, 25);
                    yield return Running("a moment more", WaitSeconds(1), 10);
                    shots["result"] = attack.Result.ToString();
                    shots["attacks"] = witness.Attacks.Count(value => ReferenceEquals(value.Initiator, gunner));
                    shots["roundsFired"] = Discharges("Fired") - fired;
                    shots["emptyClicks"] = Discharges("EmptyRejected") - clicked;
                    shots["roundsLeft"] = (int)ItemProof(pistol)["loadedRounds"];
                    shots["cartridgesSpent"] = 20 - (int)supplies.Counts()["paperCartridges"];
                    shots["gritSpent"] = grit - Grit(gunner);
                    shots["lightningAllowanceUsed"] = OnUnit(gunner, lightningUsed) != null;
                    gunner.Commands.InterruptAll(true);
                    if (held) yield return FieldsEnd(stage);
                }
                // An attack with an empty gun is a click that always misses, for a free gunslinger too. The held one gets no further than that.
                Expect((int)row["heldLoaded"]["attacks"] == 1 && (int)row["heldLoaded"]["roundsFired"] == 1 && (int)row["heldLoaded"]["roundsLeft"] == 0, "a held gunslinger did not fire exactly the round in the pistol");
                Expect((int)row["heldEmpty"]["roundsFired"] == 0 && (int)row["heldEmpty"]["attacks"] == 1 && (int)row["heldEmpty"]["emptyClicks"] == 1 && (int)row["freeEmpty"]["emptyClicks"] == 1, "a held gunslinger with an empty pistol did more than click once");
                foreach (string name in new[] { "heldLoaded", "heldEmpty" })
                    Expect(!(bool)row[name]["reloadOffered"] && !(bool)row[name]["lightningOffered"] && (int)row[name]["cartridgesSpent"] == 0 && (int)row[name]["gritSpent"] == 0 && !(bool)row[name]["lightningAllowanceUsed"], name + ": a held gunslinger loaded, or the refusal cost something");
                Expect((int)row["freeLoaded"]["roundsFired"] > 1 && (int)row["freeLoaded"]["cartridgesSpent"] >= 1 && (int)row["freeEmpty"]["cartridgesSpent"] >= 1 && (int)row["freeEmpty"]["roundsFired"] >= 1, "the same gunslinger does not reload when free: the control failed");

                // Gun Twirling with Quick Draw holsters the other pistol to free the loading hand. Held, there is no such hand.
                HandlingFeats(gunner);
                foreach (string name in new[] { "heldTwirling", "freeTwirling" })
                {
                    bool held = name == "heldTwirling";
                    var twirl = new JObject();
                    row[name] = twirl;
                    ItemEntityWeapon drawn = Equip(gunner, Firearm("Pistol")), beside = new ItemEntityWeapon(Firearm("Pistol"));
                    gunner.Body.SecondaryHand.InsertItem(beside);
                    gunner.View.HandsEquipment.UpdateAll();
                    SetRounds(drawn, false);
                    SetRounds(beside, true);
                    SelectionToggle(gunner).IsOn = false;
                    supplies.Exactly(0, 0, 20);
                    gunner.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
                    if (held) { Conjure(stage, stage.Caster, stage.Centre, 20); yield return Running("the hold", () => OnUnit(gunner, stage.Held) != null, 10); }
                    Ready(gunner);
                    yield return Running("the pistols in hand", WaitSeconds(0.6), 10);
                    int grit = Grit(gunner);
                    var twirling = new AbilityData(gunner.Descriptor.Abilities.GetAbility(reload));
                    twirl["held"] = OnUnit(gunner, stage.Held) != null;
                    twirl["reloadOffered"] = twirling.IsAvailableForCast;
                    var loads = new UnitUseAbility(twirling, gunner);
                    gunner.Commands.Run(loads);
                    yield return Running("the reload", () => loads.IsFinished && (loads.ExecutionProcess == null || loads.ExecutionProcess.IsEnded), 20);
                    yield return Running("a moment more", WaitSeconds(0.5), 10);
                    twirl["result"] = loads.Result.ToString();
                    twirl["rounds"] = (int)ItemProof(drawn)["loadedRounds"];
                    twirl["cartridgesSpent"] = 20 - (int)supplies.Counts()["paperCartridges"];
                    twirl["gritSpent"] = grit - Grit(gunner);
                    twirl["bothPistolsInHand"] = ReferenceEquals(gunner.Body.PrimaryHand.MaybeItem, drawn) && ReferenceEquals(gunner.Body.SecondaryHand.MaybeItem, beside);
                    twirl["standardCooldown"] = Math.Round(gunner.CombatState.Cooldown.StandardAction, 2);
                    twirl["moveCooldown"] = Math.Round(gunner.CombatState.Cooldown.MoveAction, 2);
                    gunner.Commands.InterruptAll(true);
                    if (held) yield return FieldsEnd(stage);
                }
                Expect(!(bool)row["heldTwirling"]["reloadOffered"] && (int)row["heldTwirling"]["rounds"] == 0 && (int)row["heldTwirling"]["cartridgesSpent"] == 0 && (int)row["heldTwirling"]["gritSpent"] == 0 && (bool)row["heldTwirling"]["bothPistolsInHand"] &&
                    (double)row["heldTwirling"]["standardCooldown"] == 0 && (double)row["heldTwirling"]["moveCooldown"] == 0, "a held gunslinger loaded with Gun Twirling, or the refusal cost something");
                Expect((bool)row["freeTwirling"]["reloadOffered"] && (int)row["freeTwirling"]["rounds"] == 1 && (int)row["freeTwirling"]["cartridgesSpent"] == 1, "the same gunslinger does not load with Gun Twirling when free: the control failed");

                // A reload that was legal when it was ordered.
                var pending = new JObject();
                row["orderedBeforeTheHold"] = pending;
                ItemEntityWeapon empty = Equip(gunner, Firearm("Pistol"));
                PaperMode(gunner, false);
                supplies.Exactly(20, 20, 0);
                Ready(gunner);
                yield return Running("the pistol in hand", WaitSeconds(0.6), 10);
                gunner.CombatState.Cooldown.StandardAction = gunner.CombatState.Cooldown.MoveAction = 3f;
                var data = new AbilityData(gunner.Descriptor.Abilities.GetAbility(reload));
                pending["offeredBefore"] = data.IsAvailableForCast;
                var order = new UnitUseAbility(data, gunner);
                gunner.Commands.Run(order);
                pending["waiting"] = !order.IsStarted && !order.IsFinished;
                Conjure(stage, stage.Caster, stage.Centre, 20);
                yield return Running("the hold", () => OnUnit(gunner, stage.Held) != null, 10);
                pending["held"] = OnUnit(gunner, stage.Held) != null;
                pending["cooldownLeftAtTheHold"] = Math.Round(gunner.CombatState.Cooldown.StandardAction, 2);
                yield return Running("the time of the order", WaitSeconds(4), 20);
                pending["result"] = order.Result.ToString();
                pending["rounds"] = (int)ItemProof(empty)["loadedRounds"];
                pending["powderSpent"] = 20 - (int)supplies.Counts()["blackPowder"];
                pending["standardCooldown"] = Math.Round(gunner.CombatState.Cooldown.StandardAction, 2);
                pending["moveCooldown"] = Math.Round(gunner.CombatState.Cooldown.MoveAction, 2);
                Expect((double)pending["cooldownLeftAtTheHold"] > 0.5, "the order was not waiting any more when the hold came");
                Expect((bool)pending["offeredBefore"] && (bool)pending["waiting"] && (bool)pending["held"] && (int)pending["rounds"] == 0 && (int)pending["powderSpent"] == 0 && (double)pending["standardCooldown"] == 0 && (double)pending["moveCooldown"] == 0, "a reload ordered before the hold loaded or cost something");
                // Standing in the field without being held changes nothing.
                TentacleTrace.EscapeSeeds.Clear();
                TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
                UnitUseAbility escape = ClickBreakFree(stage, gunner);
                yield return Running("the escape", () => escape.IsFinished, 15);
                yield return GameFrames(5);
                pending["freeInTheField"] = new JObject { ["held"] = OnUnit(gunner, stage.Held) != null, ["onTheGround"] = OnUnit(gunner, stage.Terrain) != null, ["reloadOffered"] = data.IsAvailableForCast };
                Expect(!(bool)pending["freeInTheField"]["held"] && (bool)pending["freeInTheField"]["onTheGround"] && (bool)pending["freeInTheField"]["reloadOffered"], "standing in the tentacles without being held stops a reload");
                yield return FieldsEnd(stage);
                Ready(gunner);
                var again = new UnitUseAbility(new AbilityData(gunner.Descriptor.Abilities.GetAbility(reload)), gunner);
                gunner.Commands.Run(again);
                yield return Running("the reload afterwards", () => again.IsFinished && (again.ExecutionProcess == null || again.ExecutionProcess.IsEnded), 20);
                yield return Running("a moment more", WaitSeconds(0.5), 10);
                pending["afterwards"] = new JObject { ["result"] = again.Result.ToString(), ["rounds"] = (int)ItemProof(empty)["loadedRounds"] };
                Expect((int)pending["afterwards"]["rounds"] == 1, "the gunslinger can't reload after the hold");
                gunner.AutoUseAbility = null;
            }
        }

        private IEnumerable<object> AttemptShot(TentacleStage stage, TentacleWitness witness, JObject rows, UnitEntityData gunner, UnitEntityData foe, string label, string kind, BlueprintAbility ability, bool holdDuring)
        {
            var row = new JObject { ["weapon"] = kind, ["ability"] = ability.name };
            rows[label] = row;
            ItemEntityWeapon weapon = Equip(gunner, Firearm(kind));
            bool cone = label.IndexOf("Cone", StringComparison.Ordinal) >= 0 || label.IndexOf("DragonsBreath", StringComparison.Ordinal) >= 0, cures = label.IndexOf("StopBleeding", StringComparison.Ordinal) >= 0;
            if (cone) LoadDragonsBreath(weapon); else LoadRound(weapon);
            Ready(gunner);
            gunner.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
            Vector3 stood = foe.Position;
            Buff bleeding = null;
            if (cures)
            {
                foe.Position = stage.Centre - stage.Away * 1.4f;
                bleeding = foe.Descriptor.AddBuff(Blueprint<BlueprintBuff>("bleed"), gunner, TimeSpan.FromMinutes(5));
            }
            yield return Running("the weapon in hand", WaitSeconds(0.6), 10);
            var data = new AbilityData(gunner.Descriptor.Abilities.GetAbility(ability));
            int loaded = (int)ItemProof(weapon)["loadedRounds"], grit = Grit(gunner);
            witness.Clear();
            row["held"] = OnUnit(gunner, stage.Held) != null;
            row["offered"] = data.IsAvailableForCast;
            row["reason"] = data.IsAvailableForCast ? null : data.GetUnavailableReason();
            row["loadedBefore"] = LoadedWith(weapon);
            long cones = Counter(ResolutionRuntimeType, "DragonsBreathCones");
            var slot = new MechanicActionBarSlotAbility { Unit = gunner, Ability = data };
            row["actionBarSlotActive"] = slot.IsPossibleActive;
            // The order is issued in any case: a refused one must be stopped by the engine, not by this test.
            var order = new UnitUseAbility(data, ability.CanTargetPoint ? new TargetWrapper(foe.Position) : new TargetWrapper(foe));
            gunner.Commands.Run(order);
            if (holdDuring)
            {
                row["startedBeforeTheHold"] = order.IsStarted;
                row["actedBeforeTheHold"] = order.IsActed;
                Conjure(stage, stage.Caster, stage.Centre, 20);
            }
            yield return Running(label, () => order.IsFinished && (order.ExecutionProcess == null || order.ExecutionProcess.IsEnded), 20);
            yield return Running("a moment more", WaitSeconds(1), 10);
            row["result"] = order.Result.ToString();
            row["attacks"] = witness.Attacks.Count(value => ReferenceEquals(value.Initiator, gunner));
            row["roundsSpent"] = loaded - (int)ItemProof(weapon)["loadedRounds"];
            row["gritSpent"] = grit - Grit(gunner);
            row["standardCooldown"] = Math.Round(gunner.CombatState.Cooldown.StandardAction, 2);
            row["loadedAfter"] = LoadedWith(weapon);
            row["cones"] = Counter(ResolutionRuntimeType, "DragonsBreathCones") - cones;
            // The gunslinger's own damage only: the tentacles may hurt the same creature meanwhile.
            row["damageDealt"] = cone ? witness.Dealt.Where(value => ReferenceEquals(value.Initiator, gunner) && ReferenceEquals(value.Target, foe)).Sum(value => value.Damage) : 0;
            if (holdDuring) row["held"] = OnUnit(gunner, stage.Held) != null; // the field came a frame after it was conjured
            if (!cures) yield break;
            row["bleedingEnded"] = bleeding != null && !foe.Buffs.Enumerable.Contains(bleeding);
            if (bleeding != null && foe.Buffs.Enumerable.Contains(bleeding)) bleeding.Remove();
            foe.Position = stood;
        }

        private static void LoadDragonsBreath(ItemEntityWeapon weapon, string profile = "DragonsBreathCartridge")
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object round = Member(ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", profile), "LoadedAmmunition");
            object state = stateType.GetConstructors(Any).Single(constructor => constructor.GetParameters().Length == 4)
                .Invoke(new[] { stateType.GetField("CurrentSchemaVersion", Any).GetValue(null), 1, round, Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal") });
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            service.GetType().GetMethods(Any).Single(method => method.Name == "Set" && method.GetParameters().Length == 2).Invoke(service, new[] { (object)weapon, state });
        }

        private static string LoadedWith(ItemEntityWeapon weapon)
        {
            object profile = Product(ResolutionRuntimeType).GetMethod("LoadedProfile", Any).Invoke(null, new object[] { weapon });
            return profile == null ? "empty" : Member(profile, "SourceKind").ToString();
        }

        // ---- R6-F2: two fields on exactly one spot ---------------------------------------------------------------------------

        private IEnumerable<object> TentacleCoincident(TentacleStage stage)
        {
            var row = new JObject();
            Record["coincident"] = row;
            var shared = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(SharedDismissalId);
            BlueprintAbility blueprint = shared ?? stage.Dismiss;
            row["command"] = blueprint.Name;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 80;
            stage.Main.Stats.AdditionalCMD.BaseValue += 80;
            tentacles.Own("main character's defense", () => stage.Main.Stats.AdditionalCMD.BaseValue -= 80);
            Vector3 cameraBefore = Game.Instance.UI.GetCameraRig().transform.position;
            tentacles.Own("camera", () => Game.Instance.UI.GetCameraRig().ScrollToImmediately(cameraBefore));
            tentacles.Own("selected ability", () => Game.Instance.SelectedAbilityHandler.DropAbility());
            ScreenRecorder film = null;
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            foreach (string wanted in new[] { "later", "earlier" })
            {
                var one = new JObject();
                row[wanted] = one;
                JoinTentacleFight(stage, false);
                foreach (object wait in CastTentacles(stage, stage.Centre, 5)) yield return wait;
                AreaEffectEntityData early = stage.Fields.Single();
                yield return Running("three seconds", WaitSeconds(3), 20);
                foreach (object wait in CastTentacles(stage, stage.Centre, 5)) yield return wait;
                AreaEffectEntityData late = stage.Fields.Single(area => !ReferenceEquals(area, early));
                AreaEffectEntityData chosen = wanted == "later" ? late : early, rest = wanted == "later" ? early : late;
                one["earlierField"] = early.UniqueId;
                one["laterField"] = late.UniqueId;
                one["centresApartMeters"] = Math.Round(Vector3.Distance(early.View.transform.position, late.View.transform.position), 3);
                AbilityData dismiss = new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(blueprint));
                film = film ?? ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), Game.Instance.UI.GetCameraRig(), stage.Centre);
                Game.Instance.SelectedAbilityHandler.SetAbility(dismiss);
                // Moving the pointer around the common centre, as a player would, until the wanted one lights up.
                var seen = new JArray();
                one["aroundTheCentre"] = seen;
                Vector3? place = null;
                string selected = null;
                for (int step = 0; step < 8; step++)
                {
                    Vector3 point = stage.Centre + Quaternion.Euler(0, 22.5f + step * 45f, 0) * Vector3.forward * 4f;
                    if (Kingmaker.Designers.GameHelper.GetTargetsAround(point, 0.4f, false).Any()) continue;
                    TentacleTrace.Aim = point;
                    yield return Running("aiming", WaitSeconds(0.25), 10);
                    string[] marked = MarkedFields();
                    string which = marked.Length != 1 ? marked.Length + " marked" : marked[0] == late.UniqueId ? "later" : "earlier";
                    string text = Resources.FindObjectsOfTypeAll<MeshRenderer>().Where(value => value.name == "KMG_BlackTentacles_Label" && value.gameObject.activeInHierarchy)
                        .Select(value => { Component label = value.GetComponent("TextMesh"); return (string)label.GetType().GetProperty("text").GetValue(label, null); }).FirstOrDefault();
                    seen.Add(new JObject { ["degrees"] = 22.5 + step * 45, ["marked"] = which, ["label"] = text == null ? null : text.Replace("\n", " | "), ["covered"] = LabelCover() });
                    if (which == wanted && !place.HasValue) { place = point; selected = marked[0]; }
                }
                TentacleTrace.Aim = null;
                Game.Instance.SelectedAbilityHandler.DropAbility();
                Expect(seen.Count > 0 && seen.All(value => (double)value["covered"]["largestShare"] < 0.02), wanted + ": a nameplate covers the mark over the chosen field");
                Expect(place.HasValue && seen.Select(value => (string)value["marked"]).Distinct().Count() == 2, wanted + ": pointing around the centre does not reach both fields");
                if (!place.HasValue) yield break;
                int slots = stage.Book.GetMemorizedSpells(4).Count(value => value.Available);
                JoinTentacleFight(stage, true);
                foreach (object wait in TentacleTurn(stage.Combat, stage.Caster)) yield return wait;
                one["before"] = Budget(stage.Caster);
                var order = new UnitUseAbility(dismiss, new TargetWrapper(place.Value));
                stage.Caster.Commands.Run(order);
                yield return Until("the dismissal", () => order.IsFinished && (order.ExecutionProcess == null || order.ExecutionProcess.IsEnded), 30);
                yield return GameFrames(5);
                one["result"] = order.Result.ToString();
                one["after"] = Budget(stage.Caster);
                one["chosenEnded"] = chosen.IsEnded || chosen.Destroyed;
                one["otherLives"] = !rest.IsEnded && !rest.Destroyed && stage.Fields.Contains(rest);
                one["selectedByThePointer"] = selected;
                one["survivors"] = new JArray(stage.Fields.Where(area => !area.IsEnded && !area.Destroyed).Select(area => (object)area.UniqueId).ToArray());
                Expect(selected == chosen.UniqueId && one["survivors"].Count() == 1 && (string)one["survivors"][0] == rest.UniqueId, wanted + ": the marked field is not the one that ended, or the survivor is another");
                one["preparedSpellsUsed"] = slots - stage.Book.GetMemorizedSpells(4).Count(value => value.Available);
                Expect((bool)one["chosenEnded"] && (bool)one["otherLives"], wanted + ": the dismissal did not end exactly the chosen field");
                Expect((bool)one["before"]["hasStandard"] && !(bool)one["after"]["hasStandard"] && (int)one["preparedSpellsUsed"] == 0, wanted + ": the dismissal did not cost exactly one standard action");
                JoinTentacleFight(stage, false);
                yield return FieldsEnd(stage);
            }
            film.End();
            film = null;
        }

        // ---- R6-F5 and F6: who is in reach, and who is told that the spell was aimed at them ------------------------------------

        // Owner playtest. Count native application attempts, since a permanently absent buff can also
        // mean hundreds of refusals. Compare the same CR5 creature with and without
        // Call of the Wild, which grants Airborne by unit type. Keep a grounded ally.
        private IEnumerable<object> TentacleManticore(TentacleStage stage)
        {
            var row = new JObject();
            Record["manticore"] = row;
            stage.Foe.Position = stage.Centre - stage.Away * 12f;
            // Oakenhide is a Manticore-like treant. Keep that control distinct from
            // the ordinary enemy and never substitute a lookalike for either one.
            bool regular = Id("scene") != "manticore";
            bool grounded = Id("scene") == "manticore-standard";
            string guid = regular ? "da807351572c540478b703957d863e68" : "fd58705a8c7138243b83a0e96d28cb6f";
            string name = regular ? "CR5_ManticoreStandard" : "ManticoreLairBoss";
            UnitEntityData beast = SpawnKind(stage, unit => unit.AssetGuid == guid, stage.Centre + stage.Away * 2.5f);
            Expect(beast != null, "the fixture needs a hostile " + name);
            if (beast == null) yield break;
            yield return Running("the Manticore", () => beast.IsInState && beast.View != null, 20);
            beast.Stats.HitPoints.BaseValue = 500;
            row["unit"] = beast.UniqueId;
            row["blueprint"] = beast.Blueprint.name;
            row["guid"] = beast.Blueprint.AssetGuid;
            row["creatureType"] = beast.Blueprint.Type.AssetGuid;
            row["hostile"] = beast.IsEnemy(stage.Main);
            Expect(beast.Blueprint.name == name && beast.Blueprint.AssetGuid == guid && beast.IsEnemy(stage.Main),
                "unexpected identity or faction for " + name);
            row["terrainImmunity"] = beast.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain);
            row["traits"] = new JArray(beast.Descriptor.Progression.Features.Enumerable.Where(f => f.IsTurnedOn)
                .Select(f => f.Blueprint.name + "/" + f.Blueprint.AssetGuid));
            row["airborne"] = beast.Descriptor.Progression.Features.Enumerable.Any(f => f.IsTurnedOn &&
                f.Blueprint.AssetGuid == "70cffb448c132fa409e49156d013b175");
            Expect((bool)row["airborne"] == !grounded && (bool)row["terrainImmunity"] == !grounded,
                "the creature's native traits do not match this terrain control");
            row["nativeVariants"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintUnit>()
                .Where(b => b != null && b.name != null && b.name.IndexOf("Manticore", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(b => b.name, StringComparer.Ordinal).Select(b => new JObject
                {
                    ["name"] = b.name, ["guid"] = b.AssetGuid, ["creatureType"] = b.Type?.AssetGuid,
                    ["hasAirborneFact"] = b.AddFacts != null && b.AddFacts.Any(f => f != null && f.AssetGuid == "70cffb448c132fa409e49156d013b175")
                }));
            row["startingSpeed"] = beast.Stats.Speed.ModifiedValue;
            TentacleTrace.SteadyFieldSeed = Seed(1);
            TentacleTrace.WatchedTerrain = stage.Terrain;
            TentacleWitness witness = OwnWitness();
            // Read the native Combat channel, including game-generated immunity
            // messages that don't pass through the mod's publication helper.
            var log = (Kingmaker.UI.Log.LogDataManager)typeof(Kingmaker.UI.Log.BattleLogView)
                .GetField("m_LogDataList", Any).GetValue(null);
            var combat = log.GetChannelData((int)Kingmaker.UI.Log.LogChannel.Combat);
            var prior = new HashSet<Kingmaker.UI.Log.LogItemData>(combat);
            foreach (object wait in CastTentacles(stage, stage.Centre, 1)) yield return wait;
            yield return GameFrames(30);
            row["miss"] = OnUnit(beast, stage.Held) == null && Dealt(beast) == 0;
            row["groundControl"] = TraceCount("terrain-attempt", stage.Main);
            Expect((int)row["groundControl"] == 1 && OnUnit(stage.Main, stage.Terrain) != null, "no positive control for terrain applications");
            Expect((bool)row["miss"] && TraceCount("check", beast) == 1 && beast.Descriptor.State.CanMove,
                "the first roll did not miss a mobile Manticore");
            var walk = new JArray();
            row["walk"] = walk;
            float outsideSpeed = 0;
            foreach (float distance in new[] { 8.8f, 3.5f })
            {
                var from = beast.Position;
                var target = stage.Centre + Quaternion.Euler(0, 45f, 0) * stage.Away * distance;
                Ready(beast);
                var move = new UnitMoveTo(target, 0.15f);
                beast.Commands.Run(move);
                bool slowed = false;
                yield return Running("the Manticore crossing the edge", () =>
                {
                    slowed |= beast.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain);
                    return move.IsFinished;
                }, 12);
                yield return GameFrames(3);
                float actual = Vector3.Distance(stage.Centre, beast.Position);
                bool inside = distance < 6;
                if (!inside) outsideSpeed = beast.View.AgentASP.MaxSpeed;
                bool terrain = OnUnit(beast, stage.Terrain) != null;
                walk.Add(new JObject { ["metres"] = Vector3.Distance(from, beast.Position), ["radius"] = actual,
                    ["speed"] = beast.Stats.Speed.ModifiedValue, ["maxSpeed"] = beast.View.AgentASP.MaxSpeed,
                    ["terrainAtEnd"] = terrain, ["attempts"] = TraceCount("terrain-attempt", beast),
                    ["slowed"] = slowed, ["checks"] = TraceCount("check", beast), ["result"] = move.Result.ToString() });
                Expect((inside ? actual < 5.5f : actual > 7.5f) && outsideSpeed > 0 &&
                    terrain == (inside && grounded) && slowed == grounded &&
                    Mathf.Abs(beast.View.AgentASP.MaxSpeed - outsideSpeed * (inside && grounded ? 0.5f : 1f)) < 0.01f &&
                    beast.Stats.Speed.ModifiedValue == (int)row["startingSpeed"],
                    "the Manticore's movement did not match its active traits at the boundary");
            }
            int misses = TraceCount("check", beast);
            Expect(misses >= 2 && OnUnit(beast, stage.Held) == null, "no miss on reentry");
            yield return NextPulse(stage, 20);
            yield return GameFrames(5);
            var checks = TentacleTrace.Events.Where(value => (string)value["event"] == "check" && (string)value["unit"] == beast.UniqueId).ToArray();
            row["attempts"] = TraceCount("terrain-attempt", beast);
            row["held"] = OnUnit(beast, stage.Held) != null;
            row["damage"] = Dealt(beast);
            row["slowed"] = beast.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain);
            row["saves"] = witness.Saves.Count(id => id == beast.UniqueId);
            Expect(checks.Length == misses + 1 && checks.All(value => value["cmd"] != null) &&
                checks.Take(misses).All(c => (int)c["dieUsed"] == 1 && !(bool)c["success"]) &&
                (int)checks.Last()["dieUsed"] == 20 && (bool)checks.Last()["success"] &&
                (bool)row["held"] && (int)row["damage"] >= 5 && (int)row["saves"] == 0,
                "the Manticore must be checked against CMD, missed, then caught and damaged without a save");
            Expect((int)row["attempts"] == (grounded ? 2 : 0) && (bool)row["slowed"] == grounded &&
                (OnUnit(beast, stage.Terrain) != null) == grounded,
                "expected one successful application per grounded entry and no attempts against an immune target");
            var additions = combat.Where(item => item != null && !prior.Contains(item))
                .Select(item => Regex.Replace(item.Msg ?? "", "<[^>]*>", "")).ToArray();
            var messages = additions.Where(line => line.Contains(beast.CharacterName)).ToArray();
            row["combatChannelEntries"] = additions.Length;
            row["creatureMessages"] = new JArray(messages);
            row["terrainMessages"] = messages.Count(line => line.IndexOf("difficult terrain", StringComparison.OrdinalIgnoreCase) >= 0);
            Expect(messages.Count(line => line.Contains("Black Tentacles miss ") && line.Contains("against CMD")) == misses &&
                messages.Count(line => line.Contains("Black Tentacles grab ") && line.Contains("against CMD")) == 1,
                "the native combat channel does not match the Manticore's checks");
            Expect((int)row["terrainMessages"] == 0, "the native combat channel still names difficult terrain for the Manticore");
            yield return FieldsEnd(stage);
            Expect(OnUnit(beast, stage.Held) == null && beast.Descriptor.State.CanMove, "the Manticore stayed held after the field ended");
        }

        private IEnumerable<object> TentacleReach(TentacleStage stage)
        {
            var row = new JObject();
            Record["reach"] = row;
            TentacleWitness witness = OwnWitness();
            UnitEntityData main = stage.Main, foe = stage.Foe;
            Vector3 outside = stage.Centre - stage.Away * 12f;
            foe.Position = outside - stage.Away * 1.5f;

            // Flight changes terrain only. On the same tile the held creature stays in the same grip.
            var flight = new JObject();
            row["flight"] = flight;
            var wings = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>((string)Product("KingmakerGunslinger.ElementalRaces.AerialObserverFlightContract").GetField("CarrierGuid", Any).GetValue(null));
            main.Position = stage.Centre;
            Buff carrier = main.Descriptor.AddBuff(wings, main, TimeSpan.FromMinutes(5));
            tentacles.Own("wings", () => { Buff left = OnUnit(main, wings); if (left != null) left.Remove(); });
            yield return Running("the wings", WaitSeconds(0.3), 10);
            Expect(carrier != null && carrier.IsTurnedOn && !carrier.IsSuppressed, "the test requires active Wings of Air");
            if (carrier == null) yield break;
            TentacleTrace.WatchedTerrain = stage.Terrain;
            witness.Clear();
            int checks = TraceCount("check", main), damage = main.Damage;
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            Buff grip = OnUnit(main, stage.Held);
            var firstField = stage.Fields.Single();
            long due = (long)TentacleTrace.Read(stage.State(firstField), "NextPulse");
            int generation = Generation(stage, firstField, main);
            int dice = TraceCount("field-die", null), damageAfterGrab = main.Damage;
            flight["active"] = new JObject
            {
                ["carrier"] = wings.name, ["checks"] = TraceCount("check", main) - checks, ["held"] = grip != null,
                ["terrain"] = OnUnit(main, stage.Terrain) != null, ["damage"] = main.Damage - damage,
                ["aimedAt"] = witness.AimedAt.Contains(main.UniqueId), ["saves"] = witness.Saves.Count(id => id == main.UniqueId),
                ["attempts"] = TraceCount("terrain-attempt", main), ["canMove"] = main.Descriptor.State.CanMove
            };
            Expect((int)flight["active"]["checks"] == 1 && grip != null && !main.Descriptor.State.CanMove &&
                (int)flight["active"]["damage"] >= 5 && (bool)flight["active"]["aimedAt"] && (int)flight["active"]["saves"] == 0 &&
                !(bool)flight["active"]["terrain"] && (int)flight["active"]["attempts"] == 0,
                "Wings of Air must ignore difficult terrain and remain subject to the grapple");
            carrier.Remove();
            yield return GameFrames(5);
            flight["lost"] = new JObject
            {
                ["sameHold"] = ReferenceEquals(grip, OnUnit(main, stage.Held)), ["terrain"] = OnUnit(main, stage.Terrain) != null,
                ["checks"] = TraceCount("check", main) - checks, ["newDice"] = TraceCount("field-die", null) - dice
            };
            Expect((bool)flight["lost"]["sameHold"] && (bool)flight["lost"]["terrain"] &&
                (int)flight["lost"]["checks"] == 1 && (int)flight["lost"]["newDice"] == 0 && main.Damage == damageAfterGrab &&
                TraceCount("terrain-attempt", main) == 1, "losing Wings should restore only the terrain penalty");
            carrier = main.Descriptor.AddBuff(wings, main, TimeSpan.FromMinutes(5));
            yield return GameFrames(5);
            long stillDue = (long)TentacleTrace.Read(stage.State(firstField), "NextPulse");
            flight["regained"] = new JObject
            {
                ["originalDue"] = due, ["stillDue"] = stillDue, ["sameHold"] = ReferenceEquals(grip, OnUnit(main, stage.Held)),
                ["generation"] = Generation(stage, firstField, main), ["terrain"] = OnUnit(main, stage.Terrain) != null,
                ["checks"] = TraceCount("check", main) - checks, ["newDice"] = TraceCount("field-die", null) - dice,
                ["newDamage"] = main.Damage - damageAfterGrab
            };
            Expect(carrier != null && carrier.IsTurnedOn && !carrier.IsSuppressed && due == stillDue &&
                ReferenceEquals(grip, OnUnit(main, stage.Held)) && generation > 0 && Generation(stage, firstField, main) == generation &&
                OnUnit(main, stage.Terrain) == null && main.Damage == damageAfterGrab &&
                TraceCount("check", main) == checks + 1 && TraceCount("field-die", null) == dice,
                "regaining Wings changed the original grip or schedule");
            yield return NextPulse(stage, 15);
            yield return GameFrames(5);
            var maintenance = TentacleTrace.Events.Last(e => (string)e["event"] == "check" && (string)e["unit"] == main.UniqueId);
            flight["maintenance"] = new JObject
            {
                ["check"] = maintenance.DeepClone(), ["due"] = due, ["damage"] = main.Damage - damageAfterGrab,
                ["sameHold"] = ReferenceEquals(grip, OnUnit(main, stage.Held)), ["attempts"] = TraceCount("terrain-attempt", main),
                ["saves"] = witness.Saves.Count(id => id == main.UniqueId)
            };
            Expect(TraceCount("check", main) == checks + 2 && TraceCount("field-die", null) == dice + 1 &&
                (string)maintenance["field"] == firstField.UniqueId && (int)maintenance["dieUsed"] == 15 &&
                (bool)maintenance["maintaining"] && (bool)maintenance["success"] &&
                Math.Abs((double)maintenance["gameSeconds"] - TimeSpan.FromTicks(due).TotalSeconds) < 0.2 &&
                ReferenceEquals(grip, OnUnit(main, stage.Held)) && Generation(stage, firstField, main) == generation &&
                main.Damage - damageAfterGrab >= 5 && !main.Descriptor.State.CanMove && OnUnit(main, stage.Terrain) == null &&
                TraceCount("terrain-attempt", main) == 1 && !witness.Saves.Contains(main.UniqueId),
                "the unchanged deadline did not produce one ordinary maintenance hit against the flyer");
            if (carrier != null) carrier.Remove();
            yield return FieldsEnd(stage);
            // The same carrier and die, but now there is a separate reason the grapple must fail.
            var protection = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("1533e782fca42b84ea370fc1dcbf4fc1");
            var ward = main.Descriptor.AddBuff(protection, main, TimeSpan.FromMinutes(5));
            if (ward == null) { Expect(false, "Freedom of Movement could not be applied"); yield break; }
            tentacles.Own("freedom while flying", () => { if (ReferenceEquals(OnUnit(main, protection), ward)) ward.Remove(); });
            carrier = main.Descriptor.AddBuff(wings, main, TimeSpan.FromMinutes(5));
            checks = TraceCount("check", main);
            damage = main.Damage;
            witness.Clear();
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            flight["withFreedom"] = new JObject
            {
                ["checks"] = TraceCount("check", main) - checks, ["aimedAt"] = witness.AimedAt.Contains(main.UniqueId),
                ["held"] = OnUnit(main, stage.Held) != null, ["terrain"] = OnUnit(main, stage.Terrain) != null,
                ["damage"] = main.Damage - damage
            };
            Expect(carrier != null && carrier.IsTurnedOn && !carrier.IsSuppressed && ward.IsTurnedOn &&
                (bool)flight["withFreedom"]["aimedAt"] && (int)flight["withFreedom"]["checks"] == 1 &&
                !(bool)flight["withFreedom"]["held"] && !(bool)flight["withFreedom"]["terrain"] &&
                (int)flight["withFreedom"]["damage"] == 0, "Freedom of Movement should protect an otherwise reachable flyer");
            yield return FieldsEnd(stage);
            if (carrier != null) carrier.Remove();
            ward.Remove();

            // Wings that do not carry, and protection from difficult ground alone.
            var step = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("f3c0b267dd17a2a45a40805e31fe3cd1").ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>()
                .SelectMany(value => value.Actions.Actions).OfType<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff>().First().Buff;
            foreach (string control in new[] { "suppressedWings", "featherStep" })
            {
                bool initiallyImmune = main.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain);
                Expect(!initiallyImmune, control + ": the previous effect left a condition immunity");
                Buff buff = main.Descriptor.AddBuff(control == "featherStep" ? step : wings, main,
                    control == "featherStep" ? TimeSpan.FromSeconds(6) : TimeSpan.FromMinutes(5));
                // Buff.IsSuppressed is just a flag. The native service first deactivates
                // the fact, removing the granted condition and descriptor protections.
                Kingmaker.UnitLogic.Parts.UnitPartBuffSuppress suppression = null;
                if (control == "suppressedWings")
                {
                    suppression = main.Descriptor.Ensure<Kingmaker.UnitLogic.Parts.UnitPartBuffSuppress>();
                    suppression.Suppress(wings);
                    tentacles.Own("suppressed Wings", () => { if (suppression != null) suppression.Release(wings); });
                    Expect(buff.IsSuppressed && !buff.IsTurnedOn && !main.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain),
                        "native suppression did not remove the active Wings grant");
                }
                checks = TraceCount("check", main);
                damage = main.Damage;
                int terrainBefore = TraceCount("terrain-attempt", main);
                foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                flight[control] = new JObject { ["buff"] = buff.Blueprint.name, ["checks"] = TraceCount("check", main) - checks, ["held"] = OnUnit(main, stage.Held) != null, ["damage"] = main.Damage - damage, ["slowedByTheGround"] = main.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain) };
                Expect((bool)flight[control]["held"] && (int)flight[control]["damage"] >= 5, control + ": a creature on the ground was not grabbed");
                flight[control]["active"] = buff.IsTurnedOn;
                flight[control]["suppressed"] = buff.IsSuppressed;
                flight[control]["initiallyImmune"] = initiallyImmune;
                flight[control]["applications"] = TraceCount("terrain-attempt", main) - terrainBefore;
                flight[control]["conditionImmune"] = main.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain);
                flight[control]["terrain"] = OnUnit(main, stage.Terrain) != null;
                if (suppression != null)
                {
                    buff.Remove();
                    suppression.Release(wings);
                    suppression = null;
                }
                if (control == "featherStep")
                {
                    Expect(buff.IsTurnedOn && OnUnit(main, step) == buff && (int)flight[control]["applications"] == 0,
                        "Feather Step did not protect the subject until expiry");
                    long expiry = buff.EndTime.Ticks;
                    yield return Running("natural Feather Step expiry", () => OnUnit(main, step) == null, 10);
                    flight[control]["expiryOffsetMs"] = (Game.Instance.TimeController.GameTime.Ticks - expiry) / TimeSpan.TicksPerMillisecond;
                    yield return GameFrames(5);
                    flight[control]["slowedAfterExpiry"] = main.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain);
                    flight[control]["checksAfterExpiry"] = TraceCount("check", main) - checks;
                    Expect((bool)flight[control]["slowedAfterExpiry"] && OnUnit(main, stage.Terrain) != null,
                        "losing Feather Step in place did not restore the slow");
                    Expect(TraceCount("check", main) - checks == 1, "losing Feather Step triggered another grapple");
                }
                flight[control]["immuneAfter"] = main.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain);
                flight[control]["applicationsAfter"] = TraceCount("terrain-attempt", main) - terrainBefore;
                Expect(!(bool)flight[control]["immuneAfter"] && (int)flight[control]["applicationsAfter"] == 1,
                    control + ": expected one ground application and no remaining immunity");
                yield return FieldsEnd(stage);
            }
            Expect((bool)flight["suppressedWings"]["slowedByTheGround"], "suppressed Wings still protected against terrain");
            Expect(!(bool)flight["featherStep"]["slowedByTheGround"], "Feather Step no longer ignores the slow ground");

            // The aiming circle, the field and the edge of the bodies on open ground.
            var circle = new JObject();
            row["circle"] = circle;
            AbilityData aimed = new AbilityData(stage.Spell, stage.Book);
            Game.Instance.SelectedAbilityHandler.SetAbility(aimed);
            tentacles.Own("selected ability", () => Game.Instance.SelectedAbilityHandler.DropAbility());
            yield return Running("the aiming circle", WaitSeconds(0.5), 10);
            AbilityAoERange range = Game.Instance.UI.AbilityTargetSelection.GetComponent<AbilityAoERange>();
            circle["previewRadiusMeters"] = Math.Round(range.Range.transform.lossyScale.x / 2, 3);
            circle["abilityRadiusMeters"] = Math.Round(stage.Spell.AoERadius.Meters, 3);
            Game.Instance.SelectedAbilityHandler.DropAbility();
            main.Position = outside;
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            AreaEffectEntityData open = stage.Fields.Single();
            circle["fieldRadiusMeters"] = Math.Round(open.Blueprint.Size.Meters, 3);
            circle["edgeRadiusMeters"] = Math.Round(Resources.FindObjectsOfTypeAll<Kingmaker.Visual.Decals.ScreenSpaceDecal>().First(value => value.name == "KMG_BlackTentacles_Edge" && value.gameObject.activeInHierarchy).transform.lossyScale.x / 2, 3);
            circle["edgeHeightMeters"] = Math.Round(Resources.FindObjectsOfTypeAll<Kingmaker.Visual.Decals.ScreenSpaceDecal>().First(value => value.name == "KMG_BlackTentacles_Edge" && value.gameObject.activeInHierarchy).transform.lossyScale.y, 2);
            circle["bodyRadiusMeters"] = Math.Round(main.View.Corpulence, 3);
            var edgeSamples = new JArray();
            circle["edgeSamples"] = edgeSamples;
            foreach (float offset in new[] { -0.15f, 0.15f })
            {
                main.Position = outside;
                yield return GameFrames(5);
                int beforeEdge = TraceCount("check", main), beforeTerrain = TraceCount("terrain-attempt", main);
                main.Position = stage.Centre - stage.Away * (open.Blueprint.Size.Meters + main.View.Corpulence + offset);
                yield return GameFrames(5);
                object field = stage.State(open);
                bool resident = (bool)field.GetType().GetMethod("IsResident", Any).Invoke(field, new object[] { main.UniqueId });
                Vector3 delta = main.Position - open.View.transform.position;
                double actual = new Vector2(delta.x, delta.z).magnitude - open.Blueprint.Size.Meters - main.View.Corpulence;
                bool terrain = OnUnit(main, stage.Terrain) != null;
                circle[offset < 0 ? "bodyTouchesTheRing" : "bodyJustOutside"] = terrain;
                edgeSamples.Add(new JObject
                {
                    ["offset"] = offset, ["actual"] = Math.Round(actual, 3), ["resident"] = resident, ["terrain"] = terrain,
                    ["held"] = OnUnit(main, stage.Held) != null, ["checks"] = TraceCount("check", main) - beforeEdge,
                    ["applications"] = TraceCount("terrain-attempt", main) - beforeTerrain,
                    ["immune"] = main.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain)
                });
                Expect(Math.Abs(actual - offset) < 0.05, "the body did not reach the requested edge position");
                Expect(resident == (offset < 0) && TraceCount("check", main) - beforeEdge == (offset < 0 ? 1 : 0),
                    "field membership or entry check did not follow the body edge");
                Expect(terrain == (offset < 0) && TraceCount("terrain-attempt", main) - beforeTerrain == (offset < 0 ? 1 : 0),
                    "ground contribution did not follow the unprotected body edge");
            }
            foreach (string measure in new[] { "previewRadiusMeters", "abilityRadiusMeters", "edgeRadiusMeters", "fieldRadiusMeters" })
                Expect(Math.Abs((double)circle[measure] - 6.096) < 0.05, measure + " differs from the twenty-foot radius");
            yield return FieldsEnd(stage);

            // Creatures that already stand behind something, or on another storey, when the spell resolves.
            var hidden = new JObject();
            row["obstructed"] = hidden;
            foreach (string kind in new[] { "corner", "sealedWall", "storeyAbove" })
            {
                Vector3 centre = stage.Centre, behind;
                GameObject floor = null;
                if (kind == "storeyAbove")
                {
                    // No place in reach has two storeys, so a solid floor is put up over the field for this one control.
                    floor = new GameObject("KmgTentacleUpperFloor") { layer = 8 };
                    floor.transform.position = centre + Vector3.up * 4f;
                    Component slab = floor.AddComponent(Type.GetType("UnityEngine.BoxCollider, UnityEngine.PhysicsModule", true));
                    slab.GetType().GetProperty("size").SetValue(slab, new Vector3(8, 0.2f, 8), null);
                    Type.GetType("UnityEngine.Physics, UnityEngine.PhysicsModule", true).GetMethod("SyncTransforms").Invoke(null, null);
                    behind = centre + Vector3.up * 4.1f;
                }
                else if (!FindObstructed(stage, kind == "corner", out centre, out behind)) { hidden[kind] = "no such place within reach"; continue; }
                main.Position = behind;
                foe.Position = centre + (kind == "storeyAbove" ? stage.Away * 2f : Vector3.zero);
                yield return GameFrames(5);
                witness.Clear();
                int before = TraceCount("check", main);
                Conjure(stage, stage.Caster, centre, 20);
                yield return FieldStarts(stage, 1);
                AreaEffectEntityData field = stage.Fields.Single();
                yield return GameFrames(5);
                hidden[kind] = new JObject
                {
                    ["planted"] = floor != null, ["meters"] = Math.Round(Vector3.Distance(centre, main.Position), 2), ["insideTheEngineCylinder"] = field.View.Shape.Contains(main.Position, main.View.Corpulence),
                    ["creature"] = new JObject { ["aimedAt"] = witness.AimedAt.Contains(main.UniqueId), ["checks"] = TraceCount("check", main) - before, ["held"] = OnUnit(main, stage.Held) != null, ["terrain"] = OnUnit(main, stage.Terrain) != null },
                    ["inTheOpen"] = new JObject { ["aimedAt"] = witness.AimedAt.Contains(foe.UniqueId), ["held"] = OnUnit(foe, stage.Held) != null, ["terrain"] = OnUnit(foe, stage.Terrain) != null }
                };
                if (floor != null) UnityEngine.Object.Destroy(floor);
                Expect((bool)hidden[kind]["insideTheEngineCylinder"] && !(bool)hidden[kind]["creature"]["aimedAt"] && (int)hidden[kind]["creature"]["checks"] == 0 && !(bool)hidden[kind]["creature"]["held"] && !(bool)hidden[kind]["creature"]["terrain"],
                    kind + ": a creature out of reach was told of the spell, attacked or slowed");
                Expect((bool)hidden[kind]["inTheOpen"]["aimedAt"] && (bool)hidden[kind]["inTheOpen"]["terrain"], kind + ": the creature in the open was not reached");
                main.Position = outside;
                foe.Position = outside - stage.Away * 1.5f;
                yield return FieldsEnd(stage);
            }
            // A creature that is missed was still aimed at.
            foe.Stats.AdditionalCMD.BaseValue += 80;
            foe.Position = stage.Centre;
            yield return GameFrames(5);
            witness.Clear();
            Conjure(stage, stage.Caster, stage.Centre, 5);
            yield return FieldStarts(stage, 1);
            yield return GameFrames(5);
            row["missedButAimedAt"] = new JObject { ["held"] = OnUnit(foe, stage.Held) != null, ["aimedAt"] = witness.AimedAt.Contains(foe.UniqueId) };
            Expect(!(bool)row["missedButAimedAt"]["held"] && (bool)row["missedButAimedAt"]["aimedAt"], "a missed creature was not told of the spell");
            yield return FieldsEnd(stage);
        }

        /// <summary>A centre in the open and a point within 5 m of it that it cannot see. Around a corner: some third point near the centre sees both. Sealed: none does.</summary>
        private static bool FindObstructed(TentacleStage stage, bool corner, out Vector3 centre, out Vector3 behind)
        {
            var floor = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesGround").GetMethod("Floor", Any);
            Func<Vector3, Vector3?> grounded = point => { var asked = new object[] { point, 0f }; if (!(bool)floor.Invoke(null, asked)) return null; point.y = (float)asked[1]; return point; };
            LineOfSightGeometry sight = LineOfSightGeometry.Instance;
            for (int ring = 0; ring < 30; ring++)
                for (int spoke = 0; spoke < 36; spoke++)
                {
                    Vector3? from = grounded(stage.Centre + Quaternion.Euler(0, spoke * 10f, 0) * Vector3.forward * ring);
                    if (!from.HasValue) continue;
                    for (int ray = 0; ray < 12; ray++)
                    {
                        Vector3? to = grounded(from.Value + Quaternion.Euler(0, ray * 30f, 0) * Vector3.forward * 4f);
                        if (!to.HasValue || Math.Abs(to.Value.y - from.Value.y) > 1f || !sight.HasObstacle(from.Value, to.Value)) continue;
                        bool around = false;
                        for (float x = -6; x <= 6 && !around; x += 1f)
                            for (float z = -6; z <= 6 && !around; z += 1f)
                            {
                                Vector3? bend = x * x + z * z > 36 ? null : grounded(from.Value + new Vector3(x, 0, z));
                                around = bend.HasValue && !sight.HasObstacle(from.Value, bend.Value) && !sight.HasObstacle(bend.Value, to.Value);
                            }
                        if (around != corner) continue;
                        centre = from.Value;
                        behind = to.Value;
                        return true;
                    }
                }
            centre = behind = Vector3.zero;
            return false;
        }

        // ---- R6-F7 and F8: the picture of a crowd, and a caster who is gone ------------------------------------------------------

        private IEnumerable<object> TentacleCrowd(TentacleStage stage)
        {
            var row = new JObject();
            Record["crowd"] = row;
            var crowd = new List<UnitEntityData>();
            for (int i = 0; i < 22; i++)
            {
                float angle = i * 137.5f, far = 1.2f + 4.2f * Mathf.Sqrt(i / 22f);
                UnitEntityData unit = SpawnHostile(stage.Main, stage.Centre + Quaternion.Euler(0, angle, 0) * Vector3.forward * far);
                unit.IsBrainActive = false;
                unit.Stats.HitPoints.BaseValue = 400;
                crowd.Add(unit);
            }
            var reserve = new List<UnitEntityData>();
            for (int i = 0; i < 10; i++)
            {
                UnitEntityData unit = SpawnHostile(stage.Main, stage.Centre - stage.Away * 13f + Vector3.Cross(Vector3.up, stage.Away) * (i - 4.5f) * 0.8f);
                unit.IsBrainActive = false;
                unit.Stats.HitPoints.BaseValue = 400;
                reserve.Add(unit);
            }
            yield return Running("the crowd", () => crowd.Concat(reserve).All(unit => unit.IsInState), 30);
            // Exercise the engine's conditional buff immunity predicate without granting
            // flight, movement protection, or a difficult-terrain condition immunity.
            var ground = ScriptableObject.CreateInstance<BuffDescriptorImmunity>();
            ground.Descriptor = SpellDescriptor.Ground;
            var guard = ScriptableObject.CreateInstance<BlueprintFeature>();
            guard.name = "TentacleGroundOnly";
            guard.Ranks = 1;
            guard.ComponentsArray = new BlueprintComponent[] { ground };
            var guarded = crowd.Take(20).ToArray();
            foreach (var actor in guarded)
            {
                var fact = actor.Descriptor.AddFact(guard);
                tentacles.Own("Ground only " + actor.UniqueId, () => { if (actor.IsInState) actor.Descriptor.RemoveFact(fact); });
            }
            TentacleTrace.WatchedTerrain = stage.Terrain;
            Func<JObject> counts = () => new JObject { ["meshes"] = Resources.FindObjectsOfTypeAll<Mesh>().Count(value => value.name.StartsWith("KMG_BlackTentacles", StringComparison.Ordinal)), ["views"] = (int)ProductStatic(TentacleViews, "OpenCount") };
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            AreaEffectEntityData area = stage.Fields.Single();
            yield return Running("the coils", WaitSeconds(1), 10);
            Func<string, bool> agree = label =>
            {
                string[] held = HeldIn(stage, area), shown = ShownIn(area);
                row[label] = new JObject { ["held"] = held.Length, ["shown"] = shown.Length, ["same"] = held.SequenceEqual(shown), ["meshes"] = counts()["meshes"] };
                return held.SequenceEqual(shown);
            };
            Expect(agree("crowd") && (int)row["crowd"]["held"] > 16, "not every held creature of a crowd is shown held");
            ScreenRecorder film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), Game.Instance.UI.GetCameraRig(), stage.Centre);
            Vector3 cameraBefore = Game.Instance.UI.GetCameraRig().transform.position;
            tentacles.Own("camera", () => Game.Instance.UI.GetCameraRig().ScrollToImmediately(cameraBefore));
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            yield return Running("a look at the crowd", WaitSeconds(1.5), 10);
            film.End();
            film = null;

            // What a crowd in one field costs.
            tentacles.Own("cost hooks", TentacleCost.Remove);
            TentacleCost.Install(stage.Runtime);
            TentacleCost.Reset();
            int start = Time.frameCount;
            yield return GameFrames(200);
            JObject cost = TentacleCost.Read(Time.frameCount - start);
            TentacleCost.Remove();
            cost["held"] = HeldIn(stage, area).Length;
            row["cost"] = cost;
            cost["groundOnly"] = guarded.Count(actor => actor.Descriptor.HasFact(guard) &&
                !actor.Descriptor.State.HasConditionImmunity(UnitCondition.DifficultTerrain) &&
                OnUnit(actor, stage.Terrain) == null && OnUnit(actor, stage.Held) != null);
            cost["groundAttempts"] = guarded.Sum(actor => TraceCount("terrain-attempt", actor));
            cost["controls"] = crowd.Skip(20).Count(actor => OnUnit(actor, stage.Terrain) != null);
            Expect((int)cost["groundOnly"] == guarded.Length && (int)cost["groundAttempts"] == 0 && (int)cost["controls"] > 0,
                "descriptor-only group did not retain grapples without rejected applications");
            Expect((int)cost["held"] > 16 && (double)cost["totalMsPerFrame"] < 5, "a crowd in one field costs more than five milliseconds a frame");

            // Ten leave and ten others take their places in the same frame, while the coils of the first are still sinking.
            Func<System.Collections.ICollection> grips = () => (System.Collections.ICollection)ViewOf(area).GetType().GetField("_grips", Any).GetValue(ViewOf(area));
            for (int i = 0; i < 10; i++)
            {
                Vector3 place = crowd[10 + i].Position;
                crowd[10 + i].Position = reserve[i].Position;
                reserve[i].Position = place;
            }
            yield return GameFrames(4);
            bool replaced = agree("replacedWhileTheOldCoilsSink");
            string[] shownNow = ShownIn(area);
            var swap = (JObject)row["replacedWhileTheOldCoilsSink"];
            swap["newcomersShown"] = reserve.Count(unit => shownNow.Contains(unit.UniqueId));
            swap["leaversShown"] = Enumerable.Range(10, 10).Count(i => shownNow.Contains(crowd[i].UniqueId));
            swap["coilsDrawn"] = grips().Count;
            Expect(replaced && (int)swap["newcomersShown"] == 10 && (int)swap["leaversShown"] == 0 && (int)swap["coilsDrawn"] >= (int)swap["held"] + 10, "a creature caught while other coils were still sinking is not shown held, or one that left is");
            yield return Running("the old coils to go", () => grips().Count == HeldIn(stage, area).Length, 10);

            // Another effect takes the restraint away; a creature walks out; one is removed from the game for good.
            OnUnit(crowd[0], stage.Held).Remove();
            yield return GameFrames(5);
            Expect(agree("restraintRemovedByAnother") && OnUnit(crowd[0], stage.Held) == null && !ShownIn(area).Contains(crowd[0].UniqueId), "a creature whose restraint another effect removed still looks held");
            crowd[1].Position = stage.Centre - stage.Away * 14f;
            yield return GameFrames(5);
            Expect(agree("departed") && !ShownIn(area).Contains(crowd[1].UniqueId), "a creature that left still looks held");
            string gone = crowd[2].UniqueId;
            crowd[2].Destroy();
            yield return Running("the removal", () => Game.Instance.State.Units[gone] == null, 10);
            yield return GameFrames(5);
            Expect(agree("removedFromTheGame") && !ShownIn(area).Contains(gone), "a creature that no longer exists still looks held");
            spawned.Remove(crowd[2]);

            // The picture is lost and built anew in a paused game: everyone is wrapped in the first picture, with no new attack.
            int events = TentacleTrace.Events.Count;
            int settled = 0;
            yield return Until("the pause", () => { Game.Instance.IsPaused = true; return ++settled > 5; }, 5);
            UnityEngine.Object.DestroyImmediate(((Component)ViewOf(area)).gameObject);
            stage.Runtime.GetMethod("Tick", Any).Invoke(null, null);
            object rebuilt = ViewOf(area);
            Mesh mesh = ((Component)rebuilt).GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            int searching = ((Array)rebuilt.GetType().GetField("_limbs", Any).GetValue(rebuilt)).Length, perLimb = points.Length / (searching + 3 * (int)rebuilt.GetType().GetField("_gripSlots", Any).GetValue(rebuilt));
            int drawn = Enumerable.Range(searching, points.Length / perLimb - searching).Count(limb => Enumerable.Range(limb * perLimb, perLimb).Any(i => points[i] != Vector3.zero));
            agree("rebuiltWhilePaused");
            ((JObject)row["rebuiltWhilePaused"])["coilLimbsDrawn"] = drawn;
            ((JObject)row["rebuiltWhilePaused"])["newEvents"] = TentacleTrace.Events.Count - events;
            Expect((bool)row["rebuiltWhilePaused"]["same"] && drawn == 3 * (int)row["rebuiltWhilePaused"]["held"] && (int)row["rebuiltWhilePaused"]["newEvents"] == 0, "a picture rebuilt in a paused game does not show every hold at once");

            // Who attacks once the caster no longer exists.
            var lost = new JObject();
            row["casterRemoved"] = lost;
            string caster = stage.Caster.UniqueId;
            long deadline = (long)TentacleTrace.Read(stage.State(area), "Deadline");
            stage.Caster.Destroy();
            tentacleWizard = stage.Main;
            tentaclePost = stage.Main.Position;
            FieldInfo reference = typeof(MechanicsContext).GetField("m_CasterReference", Any), owner = typeof(MechanicsContext).GetField("m_OwnerDescriptor", Any);
            yield return Running("the caster's removal", () => Game.Instance.State.Units[caster] == null && ((UnitReference)reference.GetValue(area.Context)).Value == null, 10);
            spawned.Remove(stage.Caster);
            events = TentacleTrace.Events.Count;
            yield return NextPulse(stage, 12);
            yield return GameFrames(5);
            JToken[] later = TentacleTrace.Events.Skip(events).ToArray();
            lost["casterReferenceResolves"] = ((UnitReference)reference.GetValue(area.Context)).Value != null;
            lost["engineNamesItAsTheOwner"] = area.Context.MaybeCaster != null && area.Context.MaybeCaster.UniqueId == caster;
            lost["checks"] = later.Count(value => (string)value["event"] == "check");
            lost["damageEvents"] = later.Count(value => (string)value["event"] == "dealt");
            lost["attackers"] = new JArray(later.Where(value => (string)value["event"] == "dealt").Select(value => (string)value["attacker"]).Distinct().Select(id => (object)(id == caster ? "the original caster" : id)).ToArray());
            lost["defenseAskedFor"] = DefenseAskedFor(later, caster);
            lost["deadlineUnchanged"] = (long)TentacleTrace.Read(stage.State(area), "Deadline") == deadline;
            Expect(!(bool)lost["casterReferenceResolves"] && (bool)lost["engineNamesItAsTheOwner"] && (int)lost["checks"] > 16 && (int)lost["damageEvents"] > 0 && lost["attackers"].Count() == 1 && (string)lost["attackers"][0] == "the original caster" && (string)lost["defenseAskedFor"] == "the original caster" &&
                (bool)lost["deadlineUnchanged"], "without its caster the field changed its name or time");
            // Within one session the game always names a removed caster as the area's owner. This cuts that too, for one round.
            var unnamed = new JObject { ["induced"] = "the area's context loses its owner for one round; play does not do this" };
            row["casterUnresolvable"] = unnamed;
            object kept = owner.GetValue(area.Context);
            tentacles.Own("the field's owner", () => owner.SetValue(area.Context, kept));
            owner.SetValue(area.Context, null);
            unnamed["engineFindsTheCaster"] = area.Context.MaybeCaster != null;
            events = TentacleTrace.Events.Count;
            yield return NextPulse(stage, 12);
            yield return GameFrames(5);
            later = TentacleTrace.Events.Skip(events).ToArray();
            unnamed["checks"] = later.Count(value => (string)value["event"] == "check");
            unnamed["damageEvents"] = later.Count(value => (string)value["event"] == "dealt");
            unnamed["attackers"] = new JArray(later.Where(value => (string)value["event"] == "dealt").Select(value => (string)value["attacker"]).Distinct().Select(id => (object)(id == caster ? "the original caster" : id)).ToArray());
            unnamed["defenseAskedFor"] = DefenseAskedFor(later, caster);
            unnamed["deadlineUnchanged"] = (long)TentacleTrace.Read(stage.State(area), "Deadline") == deadline;
            owner.SetValue(area.Context, kept);
            Expect(!(bool)unnamed["engineFindsTheCaster"] && (int)unnamed["checks"] > 16 && (int)unnamed["damageEvents"] > 0 && unnamed["attackers"].Count() == 1 && (string)unnamed["attackers"][0] == "the original caster" &&
                (string)unnamed["defenseAskedFor"] == "the original caster" && (bool)unnamed["deadlineUnchanged"], "a caster the game can't name any more was replaced by another");
            yield return Running("the field's own end", () => stage.Fields.Length == 0 && (int)ProductStatic(TentacleViews, "OpenCount") == 0, 60);
            lost["endedAfterDeadlineMs"] = Math.Round((Game.Instance.TimeController.GameTime.Ticks - deadline) / 10000.0);
            row["afterTheEnd"] = counts();
            Expect((int)row["afterTheEnd"]["meshes"] == 0 && (int)row["afterTheEnd"]["views"] == 0, "the crowd's picture left something behind");
        }

        /// <summary>The initiator of the game's own CMD rule in every one of these checks.</summary>
        private static string DefenseAskedFor(JToken[] events, string caster)
        {
            string[] asked = events.Where(value => (string)value["event"] == "check" && value["cmd"] != null).Select(value => (string)value["attacker"]).Distinct().ToArray();
            return asked.Length == 1 && asked[0] == caster ? "the original caster" : "another: " + string.Join(", ", asked);
        }

        /// <summary>How much of the mark over the chosen field lies under the names, icons and bars the game really draws over creatures now.</summary>
        private static JObject LabelCover()
        {
            MeshRenderer label = Resources.FindObjectsOfTypeAll<MeshRenderer>().FirstOrDefault(value => value.name == "KMG_BlackTentacles_Label" && value.gameObject.activeInHierarchy);
            if (label == null) return new JObject { ["largestShare"] = 1.0, ["by"] = "no label" };
            Camera world = Game.Instance.UI.GetCameraRig().Camera, screen = Game.Instance.UI.UICamera;
            Quaternion turned = label.transform.rotation;
            label.transform.rotation = Quaternion.identity; // its own width and height, not those of the box around the turned text
            Vector3 size = label.bounds.size, foot = label.bounds.center - Vector3.up * size.y / 2 - label.transform.position;
            label.transform.rotation = turned;
            Vector3 low = label.transform.position + turned * (foot - Vector3.right * size.x / 2), high = low + turned * new Vector3(size.x, size.y, 0);
            Vector2 from = world.WorldToViewportPoint(low), to = world.WorldToViewportPoint(high);
            double largest = 0;
            string by = null;
            int drawn = 0;
            foreach (Kingmaker.UI.Overtip.OvertipController plate in Resources.FindObjectsOfTypeAll<Kingmaker.UI.Overtip.OvertipController>().Where(value => value.isActiveAndEnabled))
                foreach (UnityEngine.UI.Graphic part in plate.GetComponentsInChildren<UnityEngine.UI.Graphic>(false))
                {
                    float alpha = part.color.a * part.canvasRenderer.GetAlpha();
                    for (Transform up = part.transform; up != null; up = up.parent) { CanvasGroup group = up.GetComponent<CanvasGroup>(); if (group != null) alpha *= group.alpha; }
                    if (!part.isActiveAndEnabled || alpha < 0.05f) continue;
                    drawn++;
                    var corners = new Vector3[4];
                    part.rectTransform.GetWorldCorners(corners);
                    Vector2 a = screen.WorldToViewportPoint(corners[0]), b = screen.WorldToViewportPoint(corners[2]);
                    double share = Math.Max(0, Math.Min(to.x, b.x) - Math.Max(from.x, a.x)) * Math.Max(0, Math.Min(to.y, b.y) - Math.Max(from.y, a.y)) / ((to.x - from.x) * (to.y - from.y));
                    if (share > largest) { largest = share; by = part.name; }
                }
            return new JObject { ["largestShare"] = Math.Round(largest, 3), ["by"] = by, ["partsDrawnOverCreatures"] = drawn,
                ["label"] = new JArray(Math.Round(from.x, 3), Math.Round(from.y, 3), Math.Round(to.x, 3), Math.Round(to.y, 3)) };
        }

        // ---- R6-F9: the number a held creature has to beat, before it pays ---------------------------------------------------------

        private IEnumerable<object> TentacleNumbers(TentacleStage stage)
        {
            var row = new JObject();
            Record["numbers"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 80;
            SelectAsPlayer(stage.Main);
            foreach (string field in new[] { "level7", "takeoverAtLevel9" })
            {
                if (field == "takeoverAtLevel9")
                {
                    stage.Book.AddCasterLevel();
                    stage.Book.AddCasterLevel();
                }
                foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                Expect(OnUnit(stage.Main, stage.Held) != null, "the fixture needs the ally held");
                Ready(stage.Main);
                yield return Running("the action bar", WaitSeconds(0.6), 10);
                var one = new JObject();
                row[field] = one;
                one["heldStatus"] = LastNumber(OnUnit(stage.Main, stage.Held).Description);
                ActionBarSlot slot = UnityEngine.Object.FindObjectsOfType<ActionBarSlot>().FirstOrDefault(value => value.MechanicSlot is MechanicActionBarSlotAbility &&
                    ((MechanicActionBarSlotAbility)value.MechanicSlot).Ability != null && ReferenceEquals(((MechanicActionBarSlotAbility)value.MechanicSlot).Ability.Blueprint, stage.BreakFree));
                TooltipTrigger tooltip = slot == null ? null : slot.GetComponentInChildren<TooltipTrigger>(true) ?? slot.GetComponentInParent<TooltipTrigger>();
                one["actionBarSlotFound"] = slot != null && tooltip != null;
                if (tooltip == null) { Expect(false, "Escape Grapple has no slot with a tooltip"); yield break; }
                tooltip.ShowTooltipManual(true);
                yield return Running("the tooltip", WaitSeconds(0.8), 10);
                string shown = VisibleEscapeText();
                one["tooltip"] = shown;
                one["breakFreeTooltip"] = LastNumber(shown);
                tooltip.ShowTooltipManual(false);
                TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
                UnitUseAbility order = ClickBreakFree(stage, stage.Main);
                yield return Running("the attempt", () => order == null || order.IsFinished, 15);
                yield return GameFrames(5);
                one["attempt"] = TentacleTrace.Events.Last(value => (string)value["event"] == "break-free")["Defense"];
                int expected = field == "level7" ? 22 : 24;
                Expect((int)one["heldStatus"] == expected && (int)one["breakFreeTooltip"] == expected && (int)one["attempt"] == expected, field + ": the number shown before paying is not the one that counted");
            }
            yield return FieldsEnd(stage);

            // Two creatures held at once by fields of different levels: each reads its own number.
            var two = new JObject();
            row["twoAtOnce"] = two;
            Vector3 apart = stage.Centre - stage.Away * 14f;
            foreach (object wait in ConjureWeaker(stage, 20, null)) yield return wait;
            stage.Foe.Stats.AdditionalCMD.BaseValue -= 80;
            stage.Foe.Position = apart;
            yield return GameFrames(5);
            // By the cast rule alone: on foot the wizard's way leads through the first field.
            stage.Book.Rest();
            TentacleTrace.FieldSeeds.Enqueue(Seed(20));
            Rulebook.Trigger(new RuleCastSpell(stage.Book.GetMemorizedSpells(4).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell)).Spell, new TargetWrapper(apart)));
            yield return FieldStarts(stage, 2);
            yield return Running("both holds", () => OnUnit(stage.Main, stage.Held) != null && OnUnit(stage.Foe, stage.Held) != null, 10);
            Ready(stage.Main);
            yield return Running("the action bar", WaitSeconds(0.6), 10);
            two["ally"] = LastNumber(OnUnit(stage.Main, stage.Held)?.Description);
            two["foe"] = LastNumber(OnUnit(stage.Foe, stage.Held)?.Description);
            ActionBarSlot mine = UnityEngine.Object.FindObjectsOfType<ActionBarSlot>().FirstOrDefault(value => value.MechanicSlot is MechanicActionBarSlotAbility &&
                ((MechanicActionBarSlotAbility)value.MechanicSlot).Ability != null && ReferenceEquals(((MechanicActionBarSlotAbility)value.MechanicSlot).Ability.Blueprint, stage.BreakFree));
            TooltipTrigger hint = mine == null ? null : mine.GetComponentInChildren<TooltipTrigger>(true) ?? mine.GetComponentInParent<TooltipTrigger>();
            if (hint != null)
            {
                hint.ShowTooltipManual(true);
                yield return Running("the tooltip", WaitSeconds(0.8), 10);
                two["tooltip"] = VisibleEscapeText();
                two["allysTooltip"] = LastNumber((string)two["tooltip"]);
                hint.ShowTooltipManual(false);
            }
            Expect((int)two["ally"] == 22 && (int)two["foe"] == 24 && two["allysTooltip"] != null && (int)two["allysTooltip"] == 22, "two creatures held at once do not each read their own number");
            yield return FieldsEnd(stage);

            // The bar places an ability by itself once per character. These come with every hold and every field, so they have to come back.
            var bar = new JArray();
            row["onTheBarEachTime"] = bar;
            for (int hold = 1; hold <= 3; hold++)
            {
                foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                yield return Running("the action bar", WaitSeconds(0.6), 10);
                stage.Caster.UISettings.TryToInitialize(stage.Caster); // what the bar does when this character is selected
                var one = new JObject { ["breakFree"] = OnTheBar(stage.Main, stage.BreakFree), ["keepBreakingFree"] = OnTheBar(stage.Main, stage.Keep), ["dismiss"] = OnTheBar(stage.Caster, stage.Dismiss) };
                yield return FieldsEnd(stage);
                yield return Running("the action bar", WaitSeconds(0.6), 10);
                stage.Caster.UISettings.TryToInitialize(stage.Caster);
                one["afterwards"] = OnTheBar(stage.Main, stage.BreakFree) + OnTheBar(stage.Main, stage.Keep) + OnTheBar(stage.Caster, stage.Dismiss);
                bar.Add(one);
                Expect((int)one["breakFree"] == 1 && (int)one["keepBreakingFree"] == 1 && (int)one["dismiss"] == 1 && (int)one["afterwards"] == 0, "hold " + hold + ": a command of this spell is missing from the action bar, stands there twice or stayed behind");
            }
        }

        private static int OnTheBar(UnitEntityData unit, BlueprintScriptableObject command)
        {
            return (unit.UISettings.Slots ?? new MechanicActionBarSlot[0]).Count(slot => slot != null && !slot.IsBad() && (slot is MechanicActionBarSlotAbility && ((MechanicActionBarSlotAbility)slot).Ability != null &&
                ReferenceEquals(((MechanicActionBarSlotAbility)slot).Ability.Blueprint, command) || slot is MechanicActionBarSlotActivableAbility && ((MechanicActionBarSlotActivableAbility)slot).ActivatableAbility != null &&
                ReferenceEquals(((MechanicActionBarSlotActivableAbility)slot).ActivatableAbility.Blueprint, command)));
        }

        // Read the live target from the rendered action description. Exclude the
        // separate Held status and the generic "15 + caster level" rule.
        private static string VisibleEscapeText()
        {
            return ScreenTexts().Where(text => text.Contains("to try to break a grapple.") &&
                Regex.IsMatch(text, @"You need \d+ or more now\.")).Distinct().SingleOrDefault();
        }

        private static int LastNumber(string text)
        {
            MatchCollection numbers = Regex.Matches(text ?? string.Empty, @"\d+");
            return numbers.Count == 0 ? -1 : int.Parse(numbers[numbers.Count - 1].Value);
        }

        private static IEnumerable<string> ScreenTexts()
        {
            foreach (Component part in UnityEngine.Object.FindObjectsOfType<Component>())
            {
                if (part == null || part.GetType().Name != "TextMeshProUGUI" && part.GetType().Name != "Text") continue;
                var text = part.GetType().GetProperty("text").GetValue(part, null) as string;
                if (!string.IsNullOrEmpty(text)) yield return text;
            }
        }
    }
}
