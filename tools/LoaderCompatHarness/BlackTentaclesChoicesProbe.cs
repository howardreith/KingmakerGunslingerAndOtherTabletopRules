using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>The bonus the log names in its last line about a creature, or 0.</summary>
        private static int LoggedBonus(string verb, UnitEntityData unit)
        {
            Match match = TentacleTrace.Messages.Select(value => Regex.Match(value, "^Black Tentacles " + verb + " " + Regex.Escape(unit.CharacterName) + @" \(\d+ \+ (\d+) = ")).LastOrDefault(value => value.Success);
            return match == null ? 0 : int.Parse(match.Groups[1].Value);
        }

        private static int LastDefense(UnitEntityData unit)
        {
            return (int)TentacleTrace.Events.Last(value => (string)value["event"] == "check" && (string)value["unit"] == unit.UniqueId)["cmd"];
        }

        /// <summary>One ordered walk: meters per second of game time, taken after the first meter and over the next three.</summary>
        private IEnumerable<object> Walk(string label, JObject into, UnitEntityData unit, Vector3 from, Vector3 to)
        {
            Ready(unit);
            unit.Position = from;
            yield return GameFrames(5);
            var walk = new UnitMoveTo(to, 0.1f);
            Vector3 last = unit.Position;
            double gone = 0, startedAt = 0, speed = 0;
            unit.Commands.Run(walk);
            yield return Running(label, () =>
            {
                double now = Game.Instance.TimeController.GameTime.TotalSeconds;
                gone += Vector3.Distance(unit.Position, last);
                last = unit.Position;
                if (startedAt == 0 && gone >= 1) { startedAt = now; gone = 1; }
                if (startedAt != 0 && speed == 0 && gone >= 4) speed = (gone - 1) / (now - startedAt);
                return speed != 0 || walk.IsFinished;
            }, 20);
            into[label] = Math.Round(speed, 2);
            Ready(unit);
        }

        /// <summary>BT01's independence and second level, BT09's invisibility, BT12's outsider, BT14's choices and BT18's slow ground.</summary>
        private IEnumerable<object> TentacleChoices(TentacleStage stage)
        {
            UnitEntityData main = stage.Main, foe = stage.Foe;
            var row = new JObject();
            Record["choices"] = row;
            tentaclePost = stage.Centre + stage.Away * 9.5f;

            // BT18: a creature the tentacles keep missing still walks at half speed, and only inside.
            var speed = new JObject();
            row["metersPerSecond"] = speed;
            foe.Position = stage.Centre - stage.Away * 10f;
            Vector3 side = Vector3.Cross(Vector3.up, stage.Away), from = stage.Centre - side * 4f, to = stage.Centre + side * 4f;
            foreach (object wait in Walk("openGround", speed, main, from, to)) yield return wait;
            main.Stats.AdditionalCMD.BaseValue += 60;
            bool raised = true;
            tentacles.Own("main character's defense", () => { if (raised) main.Stats.AdditionalCMD.BaseValue -= 60; });
            main.Position = from;
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            foreach (object wait in Walk("insideAndFree", speed, main, from, to)) yield return wait;
            speed["heldMeanwhile"] = OnUnit(main, stage.Held) != null;
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the field's end", () => stage.Fields.Length == 0, 15);
            foreach (object wait in Walk("afterwards", speed, main, from, to)) yield return wait;
            main.Stats.AdditionalCMD.BaseValue -= 60;
            raised = false;
            double open = (double)speed["openGround"], slow = (double)speed["insideAndFree"];
            Expect(open > 0 && Math.Abs(slow / open - 0.5) < 0.06 && Math.Abs((double)speed["afterwards"] / open - 1) < 0.06 && !(bool)speed["heldMeanwhile"], "the ground did not halve the speed of a free creature, or not only while the field lasted");

            // BT09: being invisible helps only the one that is held.
            main.Position = stage.Centre;
            foe.Position = stage.Centre - stage.Away * 1.5f;
            foe.Stats.AdditionalCMD.BaseValue += 60;
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            yield return NextPulse(stage, 10);
            yield return GameFrames(3);
            var unseen = new JObject { ["held"] = OnUnit(main, stage.Held) != null, ["heldBefore"] = LastDefense(main), ["freeBefore"] = LastDefense(foe) };
            row["invisible"] = unseen;
            var veil = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>("525f980cb29bc2240b93e953974cb325");
            tentacles.Own("main character's invisibility", () => main.Buffs.RemoveFact(veil));
            foreach (UnitEntityData unit in new[] { main, foe }) unit.Descriptor.AddBuff(veil, unit, TimeSpan.FromMinutes(5));
            unseen["conditions"] = new JArray(main.Descriptor.State.HasCondition(UnitCondition.Invisible), foe.Descriptor.State.HasCondition(UnitCondition.Invisible));
            yield return NextPulse(stage, 10);
            yield return GameFrames(3);
            unseen["heldAfter"] = LastDefense(main);
            unseen["freeAfter"] = LastDefense(foe);
            foreach (UnitEntityData unit in new[] { main, foe }) unit.Buffs.RemoveFact(veil);
            Expect((bool)unseen["held"] && unseen["conditions"].All(value => (bool)value) && (int)unseen["heldAfter"] == (int)unseen["heldBefore"] + 2 && (int)unseen["freeAfter"] == (int)unseen["freeBefore"],
                "invisibility did not give a held creature +2, or gave something to a free one");

            // BT12: an outsider of this mod whose Escape Artist differs from its Mobility. The difference counts once.
            Type profile = Product("KingmakerGunslinger.Summoning.OutsiderEscapeArtist");
            PropertyInfo adjustment = profile.GetProperty("RankAdjustment", Any);
            var kinds = ResourcesLibrary.GetBlueprints<BlueprintFeature>().Where(value => value != null && value.ComponentsArray != null).SelectMany(value => value.ComponentsArray).Where(value => value != null && value.GetType() == profile)
                .Select(value => (BlueprintUnit)Member(value, "OwningBlueprint")).Where(value => value != null && value.Prefab != null).Distinct().OrderBy(value => value.name, StringComparer.Ordinal).ToArray();
            row["outsiderKinds"] = kinds.Length;
            JObject told = null;
            foreach (BlueprintUnit kind in kinds.Take(10))
            {
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(kind, stage.Centre + stage.Away * 2.2f, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                if (unit == null) continue;
                spawned.Add(unit);
                unit.IsBrainActive = false;
                unit.Descriptor.State.Immortality.Retain();
                unit.Stats.HitPoints.BaseValue = 300;
                yield return Running(kind.name, () => unit.IsInState, 20);
                object part = unit.Descriptor.Progression.Features.Enumerable.SelectMany(value => value.Components).FirstOrDefault(value => value != null && value.GetType() == profile);
                int difference = part == null ? 0 : (int)adjustment.GetValue(part, null);
                if (difference != 0)
                {
                    unit.Stats.AdditionalCMB.BaseValue -= 60; // so Mobility is the better method
                    yield return NextPulse(stage, 20);
                    yield return GameFrames(5);
                }
                if (difference == 0 || OnUnit(unit, stage.Held) == null) { unit.Position = stage.Centre - stage.Away * 12f; continue; }
                int mobility = unit.Stats.SkillMobility.ModifiedValue;
                Ready(unit);
                TentacleTrace.EscapeSeeds.Clear();
                TentacleTrace.EscapeSeeds.Enqueue(Seed(11));
                var escape = new UnitUseAbility(unit.Descriptor.Abilities.GetAbility(stage.BreakFree).Data, new TargetWrapper(unit));
                unit.Commands.Run(escape);
                yield return Running("the outsider's escape", () => escape.IsFinished, 20);
                JToken rolled = TentacleTrace.Events.LastOrDefault(value => (string)value["event"] == "break-free" && (string)value["unit"] == unit.UniqueId);
                told = new JObject { ["blueprint"] = kind.name, ["mobility"] = mobility, ["difference"] = difference, ["attempt"] = rolled };
                row["outsider"] = told;
                Expect(rolled != null && (string)rolled["Method"] == "Mobility" && (int)rolled["MobilityBonus"] == mobility + difference && (int)rolled["Total"] == (int)rolled["Natural"] + mobility + difference && (int)rolled["Natural"] == 11,
                    "the outsider's adjustment was left out of the comparison or the roll, or counted twice");
                unit.Position = stage.Centre - stage.Away * 12f;
                break;
            }
            Expect(told != null, "no outsider with its own Escape Artist could be held");

            // BT14: in turns, a held fighter may attack and a held wizard may cast. Each pays for that alone and is still held.
            var haste = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("486eaff58293f6441a5c2759c4872f98");
            stage.Book.AddKnown(3, haste, true);
            stage.Book.Rest();
            Expect(stage.Book.Memorize(new AbilityData(haste, stage.Book)), "the fixture spell could not be prepared");
            Wield(main, new ItemEntityWeapon(PlainWeapon("StandardLongsword", false)), null);
            foreach (object wait in Renew(stage)) yield return wait;
            tentaclePost = null;
            stage.Caster.Position = stage.Centre + stage.Away * 2.2f;
            yield return Running("the wizard to be caught", () => OnUnit(stage.Caster, stage.Held) != null, 10);
            Expect(OnUnit(main, stage.Held) != null && OnUnit(foe, stage.Held) == null, "the fixture needs both allies held and the foe free");
            int attempts = TraceCount("break-free", main) + TraceCount("break-free", stage.Caster);
            var turns = new JObject();
            row["inTurns"] = turns;
            JoinTentacleFight(stage, true);
            foreach (object wait in TentacleTurn(stage.Combat, main)) yield return wait;
            // Exercise the turn-based guard with a live switch, even though this scene normally opts out.
            var repeat = main.Descriptor.ActivatableAbilities.Enumerable.First(value => ReferenceEquals(value.Blueprint, stage.Keep));
            repeat.IsOn = true;
            yield return GameFrames(30);
            turns["autoArmed"] = repeat.IsOn;
            turns["fighterBefore"] = Budget(main);
            Expect(repeat.IsOn && (bool)turns["fighterBefore"]["hasStandard"], "the real-time switch took the fighter's turn");
            var attack = new UnitAttack(foe);
            main.Commands.Run(attack);
            yield return Until("the held fighter's attack", () => attack.IsFinished, 20);
            yield return GameFrames(20);
            turns["attack"] = new JObject { ["result"] = attack.Result.ToString(), ["struck"] = attack.LastExecutedAttack != null, ["budget"] = Budget(main), ["held"] = OnUnit(main, stage.Held) != null };
            foreach (object wait in TentacleTurn(stage.Combat, stage.Caster)) yield return wait;
            yield return GameFrames(30);
            turns["wizardBefore"] = Budget(stage.Caster);
            SpellSlot slot = stage.Book.GetMemorizedSpells(3).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, haste));
            TentacleTrace.ConcentrationSeeds.Clear();
            TentacleTrace.ConcentrationSeeds.Enqueue(Seed(19));
            var cast = new UnitUseAbility(slot.Spell, new TargetWrapper(stage.Caster));
            stage.Caster.Commands.Run(cast);
            yield return Until("the held wizard's spell", () => cast.IsFinished && (cast.ExecutionProcess == null || cast.ExecutionProcess.IsEnded), 20);
            yield return GameFrames(20);
            turns["spell"] = new JObject { ["result"] = cast.Result.ToString(), ["slotSpent"] = !slot.Available, ["budget"] = Budget(stage.Caster), ["held"] = OnUnit(stage.Caster, stage.Held) != null };
            turns["escapesMade"] = TraceCount("break-free", main) + TraceCount("break-free", stage.Caster) - attempts;
            Expect((bool)turns["fighterBefore"]["hasStandard"] && (bool)turns["attack"]["struck"] && !(bool)turns["attack"]["budget"]["hasStandard"] && (bool)turns["attack"]["held"], "a held fighter could not attack in its turn, or paid something else for it");
            Expect((bool)turns["wizardBefore"]["hasStandard"] && cast.Result == UnitUseAbility.ResultType.Success && (bool)turns["spell"]["slotSpent"] && !(bool)turns["spell"]["budget"]["hasStandard"] && (bool)turns["spell"]["held"], "a held wizard could not cast in its turn, or paid something else for it");
            Expect((int)turns["escapesMade"] == 0, "somebody was made to struggle");
            repeat.IsOn = false;
            JoinTentacleFight(stage, false);

            // BT01: strength and maneuver training change nothing. Two more caster levels change all three numbers.
            var numbers = new JObject();
            row["numbers"] = numbers;
            tentaclePost = stage.Centre + stage.Away * 9.5f;
            stage.Caster.Position = tentaclePost.Value;
            stage.Caster.Stats.Strength.BaseValue += 30;
            stage.Caster.Stats.AdditionalCMB.BaseValue += 20;
            stage.Caster.Stats.AdditionalCMD.BaseValue += 20;
            foreach (int level in new[] { 7, 9 })
            {
                while (stage.Book.CasterLevel < level) stage.Book.AddCasterLevel();
                foreach (object wait in Renew(stage)) yield return wait;
                yield return NextPulse(stage, 10);
                yield return GameFrames(3);
                Ready(main);
                TentacleTrace.EscapeSeeds.Clear();
                TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
                UnitUseAbility escape = ClickBreakFree(stage, main);
                yield return Running("the escape at level " + level, () => escape.IsFinished, 20);
                var seen = new JObject { ["catch"] = LoggedBonus("grab", main), ["maintain"] = LoggedBonus("tighten around", main), ["escapeDefense"] = TentacleTrace.Events.Last(value => (string)value["event"] == "break-free")["Defense"] };
                numbers["casterLevel" + level] = seen;
                Expect((int)seen["catch"] == level + 5 && (int)seen["maintain"] == level + 10 && (int)seen["escapeDefense"] == level + 15, "the numbers at caster level " + level + " are wrong");
            }
        }

        /// <summary>Whether the tentacles take the room's baked light as it is (BlendProbes) or corrected (CustomProvided).</summary>
        private static string SkinLight()
        {
            return UnityEngine.Object.FindObjectsOfType<MeshRenderer>().First(value => value.sharedMaterial != null &&
                value.sharedMaterial.name.StartsWith("KMG_BlackTentacles_Material", StringComparison.Ordinal)).lightProbeUsage.ToString();
        }

        /// <summary>BT34: the field across the steps of an indoor hall, filmed.</summary>
        private IEnumerable<object> TentacleSteps(TentacleStage stage)
        {
            var row = new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea.name };
            Record["steps"] = row;
            CameraRig rig = Game.Instance.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            tentacles.Own("camera", () => rig.ScrollToImmediately(cameraBefore));
            ScreenRecorder film = null;
            tentacles.Own("recorder", () => { if (film != null) film.End(); });
            float height;
            stage.Centre = UnevenGround(stage, out height);
            row["heightMeters"] = Math.Round(height, 2);
            stage.Main.Position = stage.Centre;
            stage.Foe.Position = stage.Centre - stage.Away * 2.5f;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 60;
            tentaclePost = stage.Centre + stage.Away * 9.5f;
            film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), rig, stage.Centre);
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            yield return GameFrames(100);
            film.End();
            film = null;
            row["skinLight"] = SkinLight();
            Expect((string)row["skinLight"] == "CustomProvided", "the moonlit room's blue light reached the skin unchanged");
            row["allyHeld"] = OnUnit(stage.Main, stage.Held) != null;
            Expect(height > 0.3f && (bool)row["allyHeld"], "the hall has no steps within reach, or the ally on them was not caught");
        }
    }
}
