using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SharedDismissalId = "5b21f6f7f14347948a2b77e3ae7e1fc4", SharedDismissalFeatureId = "b11206110fde4d8db12148284e4e8ede", DispelMagicId = "92681f181b507b34ea87018e8f7a528a", GreaseId = "95851f6e85fe87d4190675db0419d112";

        private static string[] MarkedFields()
        {
            return Resources.FindObjectsOfTypeAll<MeshRenderer>().Where(value => value.name == "KMG_BlackTentacles_Label" && value.gameObject.activeInHierarchy)
                .Select(value => value.transform.parent.name.Substring("KMG_BlackTentacles_".Length)).ToArray();
        }

        /// <summary>Free ground inside every one of these areas and outside the others, where no creature stands.</summary>
        private static Vector3 FreeGround(TentacleStage stage, AreaEffectEntityData[] inside, AreaEffectEntityData[] outside)
        {
            for (float x = -10; x <= 10; x += 0.5f)
                for (float z = -10; z <= 10; z += 0.5f)
                {
                    Vector3 point = stage.Centre + new Vector3(x, 0, z);
                    if (inside.All(area => area.View.Shape.Contains(point)) && !outside.Any(area => area.View.Shape.Contains(point)) && !GameHelper.GetTargetsAround(point, 0.5f, false).Any()) return point;
                }
            throw new InvalidOperationException("no free ground in the wanted fields");
        }

        /// <summary>BT25 beside Call of the Wild: its own "Dismiss Spell" ends these fields, and this spell adds no command. The mod's ability is used as it is.</summary>
        private IEnumerable<object> TentacleShared(TentacleStage stage)
        {
            var row = new JObject();
            Record["shared"] = row;
            var ability = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(SharedDismissalId);
            Expect(ability != null && (ability.Name == "Dismiss Spell"), "Call of the Wild has no Dismiss Spell");
            if (ability == null) yield break;
            var effect = ability.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>().FirstOrDefault();
            if (effect?.Actions?.Actions == null) { Expect(false, "Dismiss Spell has no actions"); yield break; }
            row["dismissActions"] = new JArray(effect.Actions.Actions.Select(action => action.GetType().FullName));
            if (Id("scene") == "shared-expanded")
                Expect(row["dismissActions"].Any(value => (string)value == "CowWithHatsCustomSpellsMod.ExpandedContextActionDismissSpell"),
                    "the fixture needs CowWithHat's actual domination dismissal override");
            row["partyMemberHasDismissSpell"] = stage.Main.Descriptor.Abilities.GetAbility(ability) != null;
            row["fixtureWizardHadIt"] = stage.Caster.Descriptor.Abilities.GetAbility(ability) != null;
            if (Id("scene") == "shared-expanded")
            {
                Expect((bool)row["partyMemberHasDismissSpell"] && (bool)row["fixtureWizardHadIt"],
                    "the party member and wizard must receive Dismiss Spell without fixture grants");
                if (!(bool)row["fixtureWizardHadIt"] || !(bool)row["partyMemberHasDismissSpell"]) yield break;
            }
            if (!(bool)row["fixtureWizardHadIt"]) stage.Caster.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintUnitFact>(SharedDismissalFeatureId));
            AbilityData dismiss = new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(ability));
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            Vector3 east = stage.Centre + stage.Away * 2f, west = stage.Centre - stage.Away * 2f;
            foreach (object wait in CastTentacles(stage, west, 20)) yield return wait;
            AreaEffectEntityData first = stage.Fields.Single();
            yield return Running("three seconds", WaitSeconds(3), 20);
            foreach (object wait in CastTentacles(stage, east, 20)) yield return wait;
            AreaEffectEntityData second = stage.Fields.Single(value => !ReferenceEquals(value, first));
            Func<Buff> control = () => OnUnit(stage.Caster, stage.Control);
            Func<bool> own = () => stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss) != null;
            row["offered"] = new JObject { ["ownCommand"] = own(), ["status"] = control() != null, ["statusNamesDismissSpell"] = stage.Control.Description.Contains("Use Dismiss Spell to end one sooner"),
                ["spellNamesDismissSpell"] = stage.Spell.Description.Contains("with Dismiss Spell."), ["abilitiesNamedDismissBlackTentacles"] = stage.Caster.Descriptor.Abilities.Enumerable.Count(value => value.Blueprint.Name == "Dismiss Black Tentacles") };
            Expect(!own() && control() != null && (bool)row["offered"]["statusNamesDismissSpell"] && (bool)row["offered"]["spellNamesDismissSpell"] && (int)row["offered"]["abilitiesNamedDismissBlackTentacles"] == 0, "a second dismissal was offered, or the texts name the wrong one");
            // A save made without Call of the Wild can bring the spell's own command along.
            stage.Caster.Descriptor.AddFact(stage.Dismiss);
            bool planted = own();
            yield return Running("the leftover command to go", WaitSeconds(0.3), 10);
            row["leftoverFromAnotherSave"] = new JObject { ["planted"] = planted, ["afterwards"] = own(), ["statusStays"] = control() != null };
            Expect(planted && !own() && control() != null, "the spell's own command stayed beside Dismiss Spell");

            // Another spell's area, and another caster's field, under the same command.
            Vector3 far = stage.Centre - stage.Away * 9f;
            Rulebook.Trigger(new RuleCastSpell(new AbilityData(stage.Caster.Descriptor.AddFact<Ability>(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GreaseId))), new TargetWrapper(far)));
            Func<AreaEffectEntityData> grease = () => Game.Instance.State.AreaEffects.All.FirstOrDefault(area => area.Context.SourceAbility != null && area.Context.SourceAbility.AssetGuid == GreaseId);
            yield return Running("the other spell's area", () => grease() != null, 10);

            var film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), Game.Instance.UI.GetCameraRig(), stage.Centre);
            Vector3 cameraBefore = Game.Instance.UI.GetCameraRig().transform.position;
            tentacles.Own("camera", () => Game.Instance.UI.GetCameraRig().ScrollToImmediately(cameraBefore));
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            tentacles.Own("selected ability", () => Game.Instance.SelectedAbilityHandler.DropAbility());
            Vector3 onlyFirst = FreeGround(stage, new[] { first }, new[] { second, grease() }), onlySecond = FreeGround(stage, new[] { second }, new[] { first, grease() }), both = FreeGround(stage, new[] { first, second }, new[] { grease() });
            Vector3 elsewhere = FreeGround(stage, new[] { grease() }, new[] { first, second });
            Game.Instance.SelectedAbilityHandler.SetAbility(dismiss);
            var marks = new JObject();
            row["marked"] = marks;
            foreach (var aim in new[] { new KeyValuePair<string, Vector3>("first", onlyFirst), new KeyValuePair<string, Vector3>("second", onlySecond), new KeyValuePair<string, Vector3>("both", both), new KeyValuePair<string, Vector3>("otherSpell", elsewhere), new KeyValuePair<string, Vector3>("aCreature", stage.Main.Position) })
            {
                TentacleTrace.Aim = aim.Value;
                yield return Running("aiming", WaitSeconds(0.6), 10);
                marks[aim.Key] = new JObject { ["marked"] = new JArray(MarkedFields().Select(id => (object)(id == first.UniqueId ? "first" : id == second.UniqueId ? "second" : "another")).ToArray()), ["commandAccepts"] = dismiss.CanTarget(new TargetWrapper(aim.Value)) };
            }
            TentacleTrace.Aim = null;
            Game.Instance.SelectedAbilityHandler.DropAbility();
            film.End();
            film = null;
            Func<string, string> mark = key => string.Join("+", marks[key]["marked"].Select(value => (string)value).ToArray());
            Expect(mark("first") == "first" && mark("second") == "second" && mark("otherSpell") == "" && mark("aCreature") == "" && marks["both"]["marked"].Count() == 1, "the mark does not show what Dismiss Spell would end");
            Expect((bool)marks["both"]["commandAccepts"] && (bool)marks["otherSpell"]["commandAccepts"] && !(bool)marks["aCreature"]["commandAccepts"], "Dismiss Spell accepts other targets than expected");
            AreaEffectEntityData chosen = mark("both") == "first" ? first : second, rest = ReferenceEquals(chosen, first) ? second : first;

            // In turns: what was marked is what ends, for one standard action, and its hold goes with it.
            JoinTentacleFight(stage, true);
            foreach (object wait in TentacleTurn(stage.Combat, stage.Caster)) yield return wait;
            var act = new JObject { ["before"] = Budget(stage.Caster), ["allyHeldBy"] = OnUnit(stage.Main, stage.Held)?.SourceAreaEffectId == chosen.UniqueId ? "marked" : "other" };
            row["inTurns"] = act;
            var command = new UnitUseAbility(dismiss, new TargetWrapper(both));
            stage.Caster.Commands.Run(command);
            yield return Until("the dismissal", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 30);
            yield return GameFrames(5);
            act["result"] = command.Result.ToString();
            act["after"] = Budget(stage.Caster);
            act["markedFieldEnded"] = chosen.IsEnded || chosen.Destroyed;
            act["otherFieldLives"] = !rest.IsEnded && !rest.Destroyed;
            act["otherSpellLives"] = grease() != null && !grease().IsEnded;
            act["leftOfTheMarkedField"] = stage.Main.Buffs.Enumerable.Count(value => value.SourceAreaEffectId == chosen.UniqueId);
            Expect((bool)act["markedFieldEnded"] && (bool)act["otherFieldLives"] && (bool)act["otherSpellLives"] && (int)act["leftOfTheMarkedField"] == 0, "Dismiss Spell did not end exactly the marked field with its hold and ground");
            Expect((bool)act["before"]["hasStandard"] && !(bool)act["after"]["hasStandard"], "Dismiss Spell did not cost one standard action");

            // Real time: an order whose field ends first costs nothing and takes no other field.
            JoinTentacleFight(stage, false);
            foreach (object wait in CastTentacles(stage, ReferenceEquals(rest, first) ? west + stage.Away * 0.3f : east + stage.Away * 0.3f, 20)) yield return wait;
            AreaEffectEntityData twin = stage.Fields.Single(value => !ReferenceEquals(value, rest));
            Vector3 shared = FreeGround(stage, new[] { rest, twin }, new[] { grease() });
            Ready(stage.Caster);
            string target = (string)((AreaEffectEntityData)Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl").GetMethod("SharedDismissalAt", Any).Invoke(null, new object[] { stage.Caster, shared, null }))?.UniqueId;
            AreaEffectEntityData aimed = stage.Fields.Single(value => value.UniqueId == target), other = stage.Fields.Single(value => value.UniqueId != target);
            var stale = new JObject();
            row["stale"] = stale;
            var late = new UnitUseAbility(dismiss, new TargetWrapper(shared));
            stage.Caster.Commands.Run(late);
            yield return Running("the order to start", () => late.IsStarted || late.IsFinished, 15);
            aimed.ForceEnd();
            yield return Running("the stale dismissal", () => late.IsFinished, 30);
            yield return GameFrames(20);
            stale["result"] = late.Result.ToString();
            stale["standardCooldown"] = Math.Round(stage.Caster.CombatState.Cooldown.StandardAction, 2);
            stale["otherFieldLives"] = !other.IsEnded && !other.Destroyed;
            Expect(late.Result != UnitCommand.ResultType.Success && (bool)stale["otherFieldLives"] && (double)stale["standardCooldown"] == 0, "a stale Dismiss Spell ended another field, or cost an action");

            // Aimed at the other spell, which ends on its own before the order acts. Nobody chose the tentacles underneath.
            Ready(stage.Caster);
            AreaEffectEntityData first_ = grease();
            Vector3 under = first_.View.transform.position;
            // The engine's list uses freed places again. They are filled first, so that the older spell stays ahead of the new field.
            AreaEffectEntityData[] standing = Game.Instance.State.AreaEffects.All.ToArray();
            var lentGrease = new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GreaseId)));
            Vector3 aside = stage.Centre + Vector3.Cross(Vector3.up, stage.Away) * 9f;
            for (int i = 0; i < 6; i++) Rulebook.Trigger(new RuleCastSpell(lentGrease, new TargetWrapper(aside)));
            Func<AreaEffectEntityData[]> fillers = () => Game.Instance.State.AreaEffects.All.Where(area => !standing.Contains(area) && area.Context.SourceAbility != null && area.Context.SourceAbility.AssetGuid == GreaseId).ToArray();
            yield return Running("six more of the other spell", () => fillers().Length == 6, 15);
            AreaEffectEntityData[] filled = fillers();
            Rulebook.Trigger(new RuleCastSpell(new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(stage.Spell) ?? stage.Caster.Descriptor.AddFact<Ability>(stage.Spell)), new TargetWrapper(under)));
            yield return Running("a field over the other spell", () => stage.Fields.Any(value => value.View.Shape.Contains(under) && !ReferenceEquals(value, other)), 10);
            AreaEffectEntityData over = stage.Fields.First(value => value.View.Shape.Contains(under) && !ReferenceEquals(value, other));
            Vector3 common = FreeGround(stage, new[] { first_, over }, filled.Concat(new[] { other }).ToArray());
            stage.Caster.CombatState.Cooldown.StandardAction = 3f;
            var crossing = new UnitUseAbility(dismiss, new TargetWrapper(common));
            var lostTarget = new JObject { ["acceptedForTheOtherSpell"] = dismiss.CanTarget(new TargetWrapper(common)), ["marksATentacleField"] = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl").GetMethod("SharedDismissalAt", Any).Invoke(null, new object[] { stage.Caster, common, null }) != null };
            row["targetLostBeforeTheAct"] = lostTarget;
            stage.Caster.Commands.Run(crossing);
            lostTarget["waiting"] = !crossing.IsStarted && !crossing.IsFinished;
            int told = TentacleTrace.Messages.Count;
            first_.ForceEnd();
            yield return Running("the order's end", () => crossing.IsFinished, 20);
            yield return Running("the time of the order", WaitSeconds(4.5), 20);
            lostTarget["message"] = TentacleTrace.Messages.Skip(told).FirstOrDefault(text => text.Contains("has lost its target"));
            lostTarget["result"] = crossing.Result.ToString();
            lostTarget["fieldLives"] = !over.IsEnded && !over.Destroyed;
            lostTarget["standardCooldown"] = Math.Round(stage.Caster.CombatState.Cooldown.StandardAction, 2);
            Expect((bool)lostTarget["acceptedForTheOtherSpell"] && !(bool)lostTarget["marksATentacleField"] && (bool)lostTarget["waiting"] && (string)lostTarget["result"] == "Interrupt" && lostTarget["message"].Type == JTokenType.String && (bool)lostTarget["fieldLives"] && (double)lostTarget["standardCooldown"] == 0, "an order aimed at another spell ended a tentacle field nobody chose, or cost an action");

            // The other way around: aimed at the tentacles, which end first. The other spell underneath stays, at no cost.
            Ready(stage.Caster);
            Func<AreaEffectEntityData[]> greases = () => Game.Instance.State.AreaEffects.All.Where(area => area.Context.SourceAbility != null && area.Context.SourceAbility.AssetGuid == GreaseId).ToArray();
            yield return Running("the ended spell to go", () => greases().Length == 6, 10);
            Rulebook.Trigger(new RuleCastSpell(lentGrease, new TargetWrapper(aside))); // takes the place that has just become free
            yield return Running("one more of the other spell", () => greases().Length == 7, 10);
            AreaEffectEntityData[] elsewhere_ = greases();
            Rulebook.Trigger(new RuleCastSpell(lentGrease, new TargetWrapper(under)));
            yield return Running("the other spell below the field", () => greases().Length == 8, 10);
            AreaEffectEntityData below = greases().Single(value => !elsewhere_.Contains(value));
            Vector3 both_ = FreeGround(stage, new[] { below, over }, elsewhere_.Concat(new[] { other }).ToArray());
            stage.Caster.CombatState.Cooldown.StandardAction = 3f;
            var reverse = new JObject { ["marksTheTentacles"] = ReferenceEquals(Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl").GetMethod("SharedDismissalAt", Any).Invoke(null, new object[] { stage.Caster, both_, null }), over) };
            row["tentaclesEndBeforeTheAct"] = reverse;
            var overtaken = new UnitUseAbility(dismiss, new TargetWrapper(both_));
            stage.Caster.Commands.Run(overtaken);
            reverse["waiting"] = !overtaken.IsStarted && !overtaken.IsFinished;
            over.ForceEnd();
            yield return Running("the order's end", () => overtaken.IsFinished, 20);
            yield return Running("the time of the order", WaitSeconds(4.5), 20);
            reverse["result"] = overtaken.Result.ToString();
            reverse["otherSpellLives"] = !below.IsEnded && !below.Destroyed;
            reverse["standardCooldown"] = Math.Round(stage.Caster.CombatState.Cooldown.StandardAction, 2);
            Expect((bool)reverse["marksTheTentacles"] && (bool)reverse["waiting"] && (string)reverse["result"] == "Interrupt" && (bool)reverse["otherSpellLives"] && (double)reverse["standardCooldown"] == 0, "an order aimed at the tentacles ended another spell, or cost an action");
            foreach (AreaEffectEntityData filler in greases()) filler.ForceEnd();
            yield return Running("the field's end", () => stage.Fields.Length == 1 && grease() == null, 15);
            Rulebook.Trigger(new RuleCastSpell(new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GreaseId))), new TargetWrapper(far)));
            yield return Running("the other spell again", () => grease() != null && !grease().IsEnded, 10);

            // The other spell's area still ends by the same command, and another caster's field does not.
            Ready(stage.Caster);
            AreaEffectEntityData slick = grease();
            var plain = new UnitUseAbility(dismiss, new TargetWrapper(FreeGround(stage, new[] { slick }, new[] { other })));
            stage.Caster.Commands.Run(plain);
            yield return Running("dismissing the other spell", () => plain.IsFinished && (plain.ExecutionProcess == null || plain.ExecutionProcess.IsEnded), 30);
            yield return GameFrames(10);
            row["otherSpell"] = new JObject { ["result"] = plain.Result.ToString(), ["ended"] = slick.IsEnded || slick.Destroyed, ["fieldLives"] = !other.IsEnded };
            Expect((bool)row["otherSpell"]["ended"] && (bool)row["otherSpell"]["fieldLives"], "Dismiss Spell no longer ends another spell's area");
            if (!(bool)row["partyMemberHasDismissSpell"]) stage.Main.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintUnitFact>(SharedDismissalFeatureId));
            row["anotherCasterMayDismissIt"] = new AbilityData(stage.Main.Descriptor.Abilities.GetAbility(ability)).CanTarget(new TargetWrapper(FreeGround(stage, new[] { other }, new AreaEffectEntityData[0])));
            if (!(bool)row["partyMemberHasDismissSpell"]) stage.Main.Descriptor.RemoveFact(ResourcesLibrary.TryGetBlueprint<BlueprintUnitFact>(SharedDismissalFeatureId));
            Expect(!(bool)row["anotherCasterMayDismissIt"], "another character could dismiss the wizard's field");

            Ready(stage.Caster);
            var end = new UnitUseAbility(dismiss, new TargetWrapper(FreeGround(stage, new[] { other }, new AreaEffectEntityData[0])));
            stage.Caster.Commands.Run(end);
            yield return Running("the last dismissal", () => end.IsFinished && (end.ExecutionProcess == null || end.ExecutionProcess.IsEnded), 30);
            yield return GameFrames(30);
            row["afterTheLast"] = new JObject { ["fields"] = stage.Fields.Length, ["status"] = control() != null, ["terrain"] = OnUnit(stage.Main, stage.Terrain) != null, ["hold"] = OnUnit(stage.Main, stage.Held) != null, ["views"] = (int)ProductStatic(TentacleViews, "OpenCount") };
            Expect((int)row["afterTheLast"]["fields"] == 0 && !(bool)row["afterTheLast"]["status"] && !(bool)row["afterTheLast"]["terrain"] && !(bool)row["afterTheLast"]["hold"], "the last Dismiss Spell left something behind");
            foreach (var wait in CreatureDismissal(stage, row, dismiss, false)) yield return wait;
            if (Id("scene") == "shared-expanded")
                foreach (var wait in CreatureDismissal(stage, row, dismiss, true)) yield return wait;
            else
                foreach (var wait in CasterWithoutSharedGrant(stage, row, ability)) yield return wait;
        }

        // Separate from the natural-grant checks above. Withdraw just the temporary
        // wizard's ability while the provider and the party member still have it.
        private IEnumerable<object> CasterWithoutSharedGrant(TentacleStage stage, JObject row, BlueprintAbility shared)
        {
            var wizard = stage.Caster.Descriptor;
            var other = stage.Main.Descriptor.Abilities.GetAbility(shared);
            var probe = new JObject();
            row["missingGrant"] = probe;
            foreach (var wait in CastTentacles(stage, stage.Centre, 1)) yield return wait;
            var field = stage.Fields.Single();
            var control = OnUnit(stage.Caster, stage.Control);
            Expect(other != null && wizard.Abilities.GetAbility(shared) != null &&
                wizard.Abilities.GetAbility(stage.Dismiss) == null && control != null, "shared grant control failed");
            wizard.RemoveFact(shared);
            yield return GameFrames(10);
            var fallback = wizard.Abilities.GetAbility(stage.Dismiss);
            probe["sharedAbsent"] = wizard.Abilities.GetAbility(shared) == null;
            probe["offered"] = fallback != null;
            probe["sameStatus"] = ReferenceEquals(control, OnUnit(stage.Caster, stage.Control));
            probe["otherUnaffected"] = other != null && ReferenceEquals(other, stage.Main.Descriptor.Abilities.GetAbility(shared)) &&
                stage.Main.Descriptor.Abilities.GetAbility(stage.Dismiss) == null;
            Expect((bool)probe["sharedAbsent"] && (bool)probe["offered"] && (bool)probe["sameStatus"] &&
                (bool)probe["otherUnaffected"], "losing the shared grant did not isolate the fallback to that caster");
            if (fallback == null) yield break;
            var instruction = "If you don't have " + shared.Name + ", use " + fallback.Blueprint.Name + ".";
            probe["availableCommand"] = fallback.Blueprint.Name;
            probe["statusInstructions"] = OnUnit(stage.Caster, stage.Control)?.Blueprint.Description;
            probe["spellInstructions"] = stage.Spell.Description;
            Expect(fallback.Blueprint.Name == "Dismiss Black Tentacles" && shared.Name == "Dismiss Spell" &&
                ((string)probe["statusInstructions"])?.Contains(instruction) == true &&
                ((string)probe["spellInstructions"])?.Contains(instruction) == true,
                "the active control status or spell description omitted the caster's available dismissal");
            Ready(stage.Caster);
            var point = FreeGround(stage, new[] { field }, new AreaEffectEntityData[0]);
            var command = new UnitUseAbility(fallback.Data, new TargetWrapper(point));
            stage.Caster.Commands.Run(command);
            yield return Running("the local dismissal", () => command.IsFinished &&
                (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 20);
            yield return GameFrames(10);
            probe["result"] = command.Result.ToString();
            probe["paid"] = stage.Caster.CombatState.Cooldown.StandardAction > 0;
            probe["clean"] = stage.Fields.Length == 0 && wizard.Abilities.GetAbility(stage.Dismiss) == null &&
                OnUnit(stage.Caster, stage.Control) == null;
            Expect(command.Result == UnitCommand.ResultType.Success && (bool)probe["paid"] && (bool)probe["clean"],
                "the per-caster fallback did not dismiss and retire for one standard action");
        }

        // A legitimate target on top of an owned area must still reach the provider's
        // original action. Establish the native summon or domination before aiming.
        private IEnumerable<object> CreatureDismissal(TentacleStage stage, JObject row, AbilityData dismiss, bool dominate)
        {
            string label = dominate ? "domination" : "summon";
            var seen = new JObject();
            row[label] = seen;
            Vector3 point = stage.Centre + Vector3.Cross(Vector3.up, stage.Away) * 3.5f;
            UnitEntityData actor;
            Func<bool> targetPresent;
            if (dominate)
            {
                actor = SpawnHostile(stage.Main, point);
                actor.IsBrainActive = false;
                yield return Running("domination target", () => actor.IsInState && actor.View != null, 12);
                var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("c0f4e1c24c9cd334ca988ed1bd9d201f");
                var effect = actor.Descriptor.AddBuff(blueprint, stage.Caster, TimeSpan.FromMinutes(2));
                targetPresent = () => effect != null && actor.Buffs.Enumerable.Contains(effect);
                seen["buff"] = blueprint.Name;
                Expect(effect != null && actor.IsPlayerFaction && effect.Context.MaybeCaster == stage.Caster &&
                    blueprint.Name == "Domination", "no native domination owned by this caster");
            }
            else
            {
                var wolf = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(u => u != null && u.name.Contains("Summon") && u.name.Contains("Wolf"))
                    .OrderBy(u => u.name.Length).ThenBy(u => u.AssetGuid, StringComparer.Ordinal).First();
                actor = Rulebook.Trigger(new RuleSummonUnit(stage.Caster, wolf, point, new Rounds(20), 5)).SummonedUnit;
                if (actor == null) throw new InvalidOperationException("the wizard could not summon the wolf");
                spawned.Add(actor);
                actor.IsBrainActive = false;
                yield return Running("summon target", () => actor.IsInState && actor.View != null, 12);
                targetPresent = () => actor.IsInState && actor.Descriptor.HasFact(Game.Instance.BlueprintRoot.SystemMechanics.SummonedUnitBuff);
                UnitEntityData owner;
                Expect(actor.IsSummoned(out owner) && owner == stage.Caster, "wrong summoner");
            }
            actor.Stats.HitPoints.BaseValue = 300;
            actor.Stats.AdditionalCMD.BaseValue += 50;
            foreach (var wait in CastTentacles(stage, stage.Centre, 1)) yield return wait;
            var field = stage.Fields.Single();
            var target = new TargetWrapper(actor.Position);
            seen["unit"] = actor.UniqueId;
            seen["present"] = targetPresent();
            seen["covered"] = field.View.Shape.Contains(actor.Position);
            seen["accepted"] = dismiss.CanTarget(target);
            seen["id"] = field.UniqueId;
            Expect((bool)seen["present"] && (bool)seen["accepted"] && (bool)seen["covered"], "missing " + label + " over a field");
            Ready(stage.Caster);
            var command = new UnitUseAbility(dismiss, target);
            stage.Caster.Commands.Run(command);
            yield return Running("shared dismissal of " + label, () => command.IsFinished &&
                (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 20);
            yield return GameFrames(10);
            seen["result"] = command.Result.ToString();
            seen["removed"] = !targetPresent();
            seen["paid"] = stage.Caster.CombatState.Cooldown.StandardAction > 0;
            seen["fieldLives"] = !field.IsEnded && !field.Destroyed && stage.Fields.Contains(field);
            Expect(command.Result == UnitCommand.ResultType.Success && (bool)seen["removed"] && (bool)seen["paid"] &&
                (bool)seen["fieldLives"], label + " dismissal failed or ended the field beneath it");
            if (!actor.IsInState) spawned.Remove(actor);
            yield return FieldsEnd(stage);
        }

        /// <summary>BT32: each icon on its exact object, and the player's own action bar with the spell, both escapes and the dismissal.</summary>
        private IEnumerable<object> TentacleIcons(TentacleStage stage)
        {
            var row = new JObject();
            Record["icons"] = row;
            Type icons = Product("KingmakerGunslinger.Blueprints.ProjectAssetIcons");
            object set = stage.Runtime.GetProperty("Blueprints", Any).GetValue(null, null);
            var shared = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(SharedDismissalId);
            row["callOfTheWildDismissSpell"] = shared != null;
            Func<string, Sprite> icon = name => { object value = Member(set, name); return value is BlueprintItem ? ((BlueprintItem)value).Icon : ((BlueprintUnitFact)value).Icon; };
            var objects = new JObject();
            row["objects"] = objects;
            foreach (string pair in new[] { "Spell black-tentacles", "Control black-tentacles", "Terrain black-tentacles", "Held held-by-black-tentacles", "BreakFree break-grapple", "KeepStruggling keep-breaking-grapple", "StruggleMode keep-breaking-grapple", "Scroll scroll-of-black-tentacles" })
            {
                string[] parts = pair.Split(' ');
                bool same = ReferenceEquals(icon(parts[0]), icons.GetMethod("RequireIcon", Any).Invoke(null, new object[] { parts[1] }));
                objects[parts[0]] = new JObject { ["key"] = parts[1], ["exact"] = same, ["pixels"] = (int)icon(parts[0]).rect.width };
                Expect(same, parts[0] + " does not carry " + parts[1]);
            }
            Sprite native = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(DispelMagicId).Icon;
            objects["Dismiss"] = new JObject { ["key"] = "native Dispel Magic", ["exact"] = ReferenceEquals(icon("Dismiss"), native), ["sameAsDismissSpell"] = shared == null ? null : (JToken)ReferenceEquals(shared.Icon, icon("Dismiss")) };
            Expect((bool)objects["Dismiss"]["exact"] && (shared == null || (bool)objects["Dismiss"]["sameAsDismissSpell"]), "the dismissal does not look like Dismiss Spell");

            // The main character casts, is caught by its own field and gets everything in its own action bar.
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            Ability lent = stage.Main.Descriptor.AddFact<Ability>(stage.Spell);
            tentacles.Own("lent spell", () => stage.Main.Descriptor.RemoveFact(stage.Spell));
            TentacleTrace.FieldSeeds.Enqueue(Seed(20));
            Rulebook.Trigger(new RuleCastSpell(new AbilityData(lent), new TargetWrapper(stage.Centre)));
            yield return Running("the field and its hold", () => OnUnit(stage.Main, stage.Held) != null && OnUnit(stage.Main, stage.Control) != null, 15);
            var scroll = (BlueprintItemEquipmentUsable)Member(set, "Scroll");
            ItemEntity item = NewScroll(scroll);
            UsableSlot quick = stage.Main.Body.QuickSlots.First(slot => !slot.HasItem);
            tentacles.Own("belt", () => { if (quick.HasItem && ReferenceEquals(quick.Item, item)) quick.RemoveItem(); Game.Instance.Player.Inventory.Remove(item); });
            quick.InsertItem(item);
            SelectAsPlayer(stage.Main);
            CameraRig rig = Game.Instance.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            tentacles.Own("camera", () => rig.ScrollToImmediately(cameraBefore));
            ScreenRecorder film = null;
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            yield return Running("the action bar", WaitSeconds(1), 10);
            film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), rig, stage.Centre);
            yield return GameFrames(30);
            var bar = new JArray();
            row["actionBar"] = bar;
            foreach (MechanicActionBarSlot slot in Enumerable.Range(0, 40).Select(index => stage.Main.UISettings.GetSlot(index, stage.Main)))
            {
                BlueprintUnitFact held = slot is MechanicActionBarSlotAbility ? ((MechanicActionBarSlotAbility)slot).Ability.Blueprint : slot is MechanicActionBarSlotActivableAbility ? ((MechanicActionBarSlotActivableAbility)slot).ActivatableAbility.Blueprint : (BlueprintUnitFact)null;
                if (held != null && (held.name.StartsWith("KMG_Spells_BlackTentacles", StringComparison.Ordinal) || ReferenceEquals(held, shared))) bar.Add(new JObject { ["name"] = held.Name, ["icon"] = slot.GetIcon() == null ? null : slot.GetIcon().name });
            }
            Func<string, int> shown = name => bar.Count(value => (string)value["name"] == name);
            Expect(shown("Escape Grapple") == 1 && shown("Escape Grapple (Auto)") == 1, "the escapes are not in the action bar");
            Expect(stage.Main.Descriptor.Abilities.GetAbility(stage.Dismiss) != null == (shared == null) && shown("Dismiss Black Tentacles") == (shared == null ? 1 : 0), "the spell's own dismissal is offered wrongly");
            if (shared != null)
                Expect(stage.Main.Descriptor.Abilities.GetAbility(shared) != null && shown("Dismiss Spell") == 1,
                    "the fixture needs one working Dismiss Spell on the bar");
            row["beltSlotFilm"] = film.Frames;
            foreach (object wait in QuickItemsSlot(stage.Main, (ItemEntityUsable)item, row, slot => { })) yield return wait;
            yield return GameFrames(30);

            // The statuses on the screen, at the size the player sees: the painting of the hold goes with the hold, the ground's stays.
            Sprite holdPainting = icon("Held"), groundPainting = icon("Terrain");
            Func<JObject> onScreen = () =>
            {
                UnityEngine.UI.Image[] drawn = Resources.FindObjectsOfTypeAll<UnityEngine.UI.Image>().Where(value => value.isActiveAndEnabled && value.gameObject.activeInHierarchy).ToArray();
                return new JObject
                {
                    ["held"] = OnUnit(stage.Main, stage.Held) != null, ["onTheGround"] = OnUnit(stage.Main, stage.Terrain) != null,
                    ["holdPaintings"] = drawn.Count(value => ReferenceEquals(value.sprite, holdPainting)), ["groundPaintings"] = drawn.Count(value => ReferenceEquals(value.sprite, groundPainting)), ["filmFrame"] = film.Frames
                };
            };
            var statuses = new JObject();
            row["statuses"] = statuses;
            statuses["whileHeld"] = onScreen();
            Ready(stage.Main);
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(20));
            UnitUseAbility escape = ClickBreakFree(stage, stage.Main);
            yield return Running("the escape", () => escape.IsFinished, 15);
            yield return Running("the status bar", WaitSeconds(0.8), 10);
            statuses["afterTheEscape"] = onScreen();
            yield return GameFrames(30);
            Expect((bool)statuses["whileHeld"]["held"] && (int)statuses["whileHeld"]["holdPaintings"] > 0 && !(bool)statuses["afterTheEscape"]["held"] && (int)statuses["afterTheEscape"]["holdPaintings"] == 0, "the painting of the hold is not shown exactly while the creature is held");
            Expect((bool)statuses["afterTheEscape"]["onTheGround"] && (int)statuses["afterTheEscape"]["groundPaintings"] > 0, "the painting of the ground went with the hold");
            film.End();
            film = null;
        }
    }
}
