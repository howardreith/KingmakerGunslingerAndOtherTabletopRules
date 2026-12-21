using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> TentacleOutdoors(Func<TentacleStage, IEnumerable<object>> cases)
        {
            Game game = Game.Instance;
            BlueprintAreaEnterPoint away = Blueprint<Kingmaker.Globalmap.Blueprints.BlueprintLocation>("away").AreaEntrance;
            game.LoadArea(away, AutoSaveMode.None);
            yield return Until("the outdoor area", () => !LoadingProcess.Instance.IsLoadingInProcess && game.CurrentlyLoadedArea == away.Area, 150);
            yield return GameFrames(30);
            IEnumerator<object> scene = TentacleScene(cases);
            while (scene.MoveNext()) yield return scene.Current;
        }

        /// <summary>The rules no other scene shows, on open ground with nobody else near.</summary>
        private IEnumerable<object> TentacleRemainder(TentacleStage stage)
        {
            Game game = Game.Instance;
            UnitEntityData main = stage.Main, foe = stage.Foe;
            var row = new JObject();
            Record["remainder"] = row;
            Vector3 outside = stage.Centre - stage.Away * 11f;
            main.Position = outside;
            foe.Position = outside - stage.Away * 1.5f;

            // BT04: a field cast on nobody keeps its die for whoever comes first.
            foreach (object wait in CastTentacles(stage, stage.Centre, 13)) yield return wait;
            int checks = TraceCount("check", null);
            main.Position = stage.Centre;
            yield return Running("the first entrant", () => TraceCount("check", main) > 0, 5);
            JToken entry = TentacleTrace.Events.Last(value => (string)value["event"] == "check");
            row["emptyCast"] = new JObject { ["checksAtTheCast"] = checks, ["dice"] = TraceCount("field-die", null), ["entrantDie"] = entry["dieUsed"], ["round"] = entry["round"] };
            Expect(checks == 0 && TraceCount("field-die", null) == 1 && (int)entry["dieUsed"] == 13 && (int)entry["round"] == 0, "an empty field did not keep its die for the first entrant");

            // BT03 and BT09: being unable to move does not make the next round succeed. A natural 1 lets go.
            Expect(OnUnit(main, stage.Held) != null, "the fixture needs the ally held");
            yield return NextPulse(stage, 1);
            yield return GameFrames(3);
            row["naturalOne"] = new JObject { ["held"] = OnUnit(main, stage.Held) != null, ["reason"] = TentacleTrace.Events.Last(value => (string)value["event"] == "release")["reason"] };
            Expect(!(bool)row["naturalOne"]["held"] && (string)row["naturalOne"]["reason"] == "MaintenanceFailed", "a natural 1 kept the hold");

            // BT18: the edge, measured with the creature's own body, and a wall.
            var edge = new JArray();
            row["edge"] = edge;
            float reach = stage.Fields[0].Blueprint.Size.Meters + main.View.Corpulence;
            foreach (float offset in new[] { -0.15f, 0.15f })
            {
                main.Position = outside;
                yield return GameFrames(5);
                main.Position = stage.Centre + stage.Away * (reach + offset);
                yield return GameFrames(5);
                edge.Add(new JObject { ["metersPastTheEdge"] = Math.Round(offset, 2), ["terrain"] = OnUnit(main, stage.Terrain) != null });
            }
            Expect((bool)edge[0]["terrain"] && !(bool)edge[1]["terrain"], "the edge is not where the radius and the body put it");
            Vector3? behind = null, corner = null;
            for (int ring = 0; ring < 14 && !behind.HasValue; ring++)
                for (int spoke = 0; spoke < 36 && !behind.HasValue; spoke++)
                {
                    Vector3 point = stage.Centre + Quaternion.Euler(0, spoke * 10f, 0) * Vector3.forward * (4f + ring * 2f);
                    for (int ray = 0; ray < 12 && !behind.HasValue; ray++)
                    {
                        Vector3 other = point + Quaternion.Euler(0, ray * 30f, 0) * Vector3.forward * 4f;
                        var here = new object[] { point, 0f };
                        var there = new object[] { other, 0f };
                        var floor = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesGround").GetMethod("Floor", Any);
                        if (!(bool)floor.Invoke(null, here) || !(bool)floor.Invoke(null, there)) continue;
                        point.y = (float)here[1];
                        other.y = (float)there[1];
                        if (Math.Abs(point.y - other.y) > 1f || LineOfSightGeometry.Instance.HasObstacle(stage.Centre, point) || !LineOfSightGeometry.Instance.HasObstacle(point, other)) continue;
                        corner = point;
                        behind = other;
                    }
                }
            row["wallFound"] = behind.HasValue;
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the field's end", () => stage.Fields.Length == 0, 15);
            main.Position = outside;
            if (behind.HasValue)
            {
                foreach (object wait in CastTentacles(stage, corner.Value, 20)) yield return wait;
                main.Position = behind.Value;
                yield return GameFrames(10);
                row["behindTheWall"] = new JObject { ["meters"] = Math.Round(Vector3.Distance(corner.Value, behind.Value), 2), ["terrain"] = OnUnit(main, stage.Terrain) != null, ["held"] = OnUnit(main, stage.Held) != null };
                Expect(!(bool)row["behindTheWall"]["terrain"] && !(bool)row["behindTheWall"]["held"], "the tentacles reached through a wall");
                main.Position = outside;
                foreach (object wait in Renew(stage)) yield return wait;
            }
            else foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;

            // BT06: a summoned creature of the party is treated like anyone else.
            BlueprintUnit wolf = ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(value => value != null && value.name.IndexOf("Wolf", StringComparison.Ordinal) >= 0 && value.name.IndexOf("Summon", StringComparison.Ordinal) >= 0)
                .OrderBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            UnitEntityData summoned = wolf == null ? null : Rulebook.Trigger(new RuleSummonUnit(main, wolf, stage.Centre + stage.Away * 2f, new Rounds(20), 5)).SummonedUnit;
            if (summoned != null)
            {
                spawned.Add(summoned);
                summoned.IsBrainActive = false;
                summoned.Stats.HitPoints.BaseValue = 300;
                yield return NextPulse(stage, 15);
                yield return GameFrames(3);
                UnitEntityData owner;
                row["summon"] = new JObject { ["blueprint"] = wolf.name, ["isSummoned"] = summoned.IsSummoned(out owner), ["held"] = OnUnit(summoned, stage.Held) != null, ["dealt"] = Dealt(summoned) };
                Expect((bool)row["summon"]["isSummoned"] && (bool)row["summon"]["held"] && (int)row["summon"]["dealt"] >= 5, "a summoned creature was not caught");
                summoned.Position = outside - stage.Away * 4f;
            }
            else Expect(false, "no summoned wolf was available");

            // BT11 and BT14: an armed enemy stands beside the held creature. The escape costs its action and draws no blow; waiting costs nothing.
            Wield(foe, new ItemEntityWeapon(PlainWeapon("StandardLongsword", false)), null);
            main.Position = stage.Centre;
            foe.Position = stage.Centre - stage.Away * 1.5f;
            foe.Stats.AdditionalCMD.BaseValue += 60;
            foreach (object wait in Renew(stage)) yield return wait;
            Expect(OnUnit(main, stage.Held) != null, "the fixture needs the ally held beside the enemy");
            JoinTentacleFight(stage, true);
            foreach (object wait in TentacleTurn(stage.Combat, main)) yield return wait;
            yield return GameFrames(30);
            var paid = new JObject { ["spentByWaiting"] = !main.HasStandardAction(), ["enemyEngages"] = foe.CombatState.EngagedUnits.Contains(main) || main.CombatState.EngagedBy.Contains(foe), ["blowsLeftBefore"] = foe.CombatState.AttackOfOpportunityCount, ["health"] = main.HPLeft };
            row["besideAnEnemy"] = paid;
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            UnitUseAbility escape = ClickBreakFree(stage, main);
            paid["provokes"] = escape.Spell.ProvokeAttackOfOpportunity;
            yield return Until("the escape beside an enemy", () => escape.IsFinished, 20);
            yield return GameFrames(60);
            paid["blowsLeftAfter"] = foe.CombatState.AttackOfOpportunityCount;
            paid["healthAfter"] = main.HPLeft;
            paid["standardLeft"] = main.HasStandardAction();
            Expect((bool)paid["enemyEngages"] && !(bool)paid["spentByWaiting"] && !(bool)paid["provokes"] && (int)paid["blowsLeftBefore"] == (int)paid["blowsLeftAfter"] && (int)paid["health"] == (int)paid["healthAfter"] && !(bool)paid["standardLeft"],
                "the escape provoked, cost more than its action, or was charged for waiting");

            // BT19: the fight ends while a round is still held for the caster's turn. It opens at once, in its own window.
            JoinTentacleFight(stage, true);
            object field = stage.State(stage.Fields[0]);
            long next = (long)TentacleTrace.Read(field, "NextPulse");
            int before = TraceCount("field-die", null);
            yield return Running("a held round", () =>
            {
                var turn = stage.Combat.CurrentTurn;
                if ((bool)TentacleTrace.Read(field, "Withheld")) return true;
                if (turn != null && !stage.Combat.WaitingForUI.Value && (turn.Status == TurnBased.Controllers.TurnController.TurnStatus.Preparing || turn.Status == TurnBased.Controllers.TurnController.TurnStatus.Acting)) turn.ForceToEnd(true);
                if (turn == null || !ReferenceEquals(turn.Unit, stage.Caster)) stage.Caster.CombatState.Cooldown.StandardAction = Math.Max(stage.Caster.CombatState.Cooldown.StandardAction, (float)((next - game.TimeController.GameTime.Ticks) / 1e7) + 3f);
                return stage.Fields.Length == 0;
            }, 60);
            bool waiting = stage.Fields.Length == 1 && (bool)TentacleTrace.Read(field, "Withheld");
            long atEnd = game.TimeController.GameTime.Ticks;
            int atEndDice = TraceCount("field-die", null);
            foreach (UnitEntityData unit in new[] { stage.Caster, foe, main }) unit.CombatState.LeaveCombat();
            game.Player.UpdateIsInCombat();
            yield return Running("the round after the fight", () => TraceCount("field-die", null) > atEndDice, 10);
            JToken late = TentacleTrace.Events.Last(value => (string)value["event"] == "field-die");
            row["fightEnds"] = new JObject { ["roundWasHeld"] = waiting, ["msFromTheEndToTheDie"] = Math.Round((double)late["gameSeconds"] * 1000 - atEnd / 10000.0), ["dice"] = TraceCount("field-die", null) - before };
            Expect(waiting && Math.Abs((double)row["fightEnds"]["msFromTheEndToTheDie"]) < 100, "the held round was not resolved as the fight ended");
            JoinTentacleFight(stage, false);

            // BT12: a trained tumbler uses Mobility, where a natural 1 can still succeed. The engine rolls that one check.
            foreach (object wait in Renew(stage)) yield return wait;
            int trained = main.Stats.SkillMobility.BaseValue;
            tentacles.Own("main character's Mobility", () => main.Stats.SkillMobility.BaseValue = trained);
            main.Stats.SkillMobility.BaseValue = trained + 30;
            Ready(main);
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(1));
            escape = ClickBreakFree(stage, main);
            yield return Running("the Mobility escape", () => escape.IsFinished, 20);
            row["mobility"] = TentacleTrace.Events.Last(value => (string)value["event"] == "break-free");
            Expect((string)row["mobility"]["Method"] == "Mobility" && (bool)row["mobility"]["Success"] && (int)row["mobility"]["Natural"] + (int)row["mobility"]["MobilityBonus"] == (int)row["mobility"]["Total"], "the better skill was not used, or its total was wrong");

            // BT10: a scroll and a spell-like ability need the check, a potion does not.
            var casts = new JObject();
            row["concentration"] = casts;
            tentaclePost = null;
            stage.Caster.Position = stage.Centre + stage.Away * 2f;
            yield return Running("the caster to be caught", () => OnUnit(stage.Caster, stage.Held) != null, 15);
            Func<UsableItemType, BlueprintItemEquipmentUsable> item = type => ResourcesLibrary.GetBlueprints<BlueprintItemEquipmentUsable>().Where(value => value != null && value.Type == type && value.Ability != null && value.Ability.CanTargetSelf &&
                    value.Ability.StickyTouch == null && value.SpellLevel == 1 && (type == UsableItemType.Potion || ResourcesLibrary.TryGetBlueprint<BlueprintSpellList>("ba0401fdeb4062f40a7aa95b6f07fe89").Contains(value.Ability)))
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            BlueprintAbility like = ResourcesLibrary.GetBlueprints<BlueprintAbility>().Where(value => value != null && value.Type == AbilityType.SpellLike && value.CanTargetSelf && value.Range == AbilityRange.Personal && value.Parent == null && !value.HasVariants &&
                    value.ComponentsArray.Length <= 3 && value.ComponentsArray.All(part => !(part is Kingmaker.UnitLogic.Abilities.Components.Base.IAbilityCasterChecker) && part.GetType().Name.IndexOf("Resource", StringComparison.Ordinal) < 0))
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            foreach (string kind in new[] { "scroll", "potion", "spellLike" })
            {
                Ready(stage.Caster);
                Expect(OnUnit(stage.Caster, stage.Held) != null, kind + ": the fixture needs the caster held");
                AbilityData data;
                if (kind == "spellLike")
                {
                    if (like == null) { Expect(false, "no plain spell-like ability was found"); continue; }
                    data = new AbilityData(stage.Caster.Descriptor.AddFact<Ability>(like));
                }
                else
                {
                    BlueprintItemEquipmentUsable blueprint = item(kind == "scroll" ? UsableItemType.Scroll : UsableItemType.Potion);
                    if (blueprint == null) { Expect(false, "no plain " + kind + " was found"); continue; }
                    var held = new ItemEntityUsable(blueprint);
                    held.Identify();
                    stage.Caster.Body.QuickSlots.First().InsertItem(held);
                    data = held.Ability.Data;
                }
                int seen = TraceCount("concentration", stage.Caster), events = TentacleTrace.Events.Count;
                TentacleTrace.ConcentrationSeeds.Clear();
                TentacleTrace.ConcentrationSeeds.Enqueue(Seed(19));
                var use = new UnitUseAbility(data, new TargetWrapper(stage.Caster));
                stage.Caster.Commands.Run(use);
                yield return Running("the " + kind, () => use.IsFinished, 20);
                JToken[] asked = TentacleTrace.Events.Skip(events).Where(value => (string)value["event"] == "concentration" && (int)value["DC"] >= 22).ToArray();
                casts[kind] = new JObject { ["ability"] = data.Blueprint.name, ["result"] = use.Result.ToString(), ["checks"] = asked.Length, ["DC"] = asked.Length == 0 ? null : asked[0]["DC"], ["spellLevel"] = data.SpellLevel };
                // The engine gives a spell-like ability without a list its own effective level.
                int level = Rulebook.Trigger(new RuleCalculateAbilityParams(stage.Caster, data)).Result.SpellLevel;
                casts[kind]["effectiveLevel"] = level;
                Expect(asked.Length == (kind == "potion" ? 0 : 1) && (kind == "potion" || (int)asked[0]["DC"] == 22 + level), kind + ": the wrong number of grapple checks, or the wrong difficulty");
                if (kind != "spellLike" && stage.Caster.Body.QuickSlots.First().HasItem) stage.Caster.Body.QuickSlots.First().RemoveItem();
            }

            // BT21: another caster's field on the same spot. The stronger governs, and neither caster can dismiss the other's.
            stage.Caster.Position = stage.Centre + stage.Away * 9.5f;
            tentaclePost = stage.Caster.Position;
            main.Stats.SkillMobility.BaseValue = trained;
            foreach (object wait in Renew(stage)) yield return wait;
            AreaEffectEntityData own = stage.Fields.Single();
            Ability lent = foe.Descriptor.AddFact<Ability>(stage.Spell);
            int at = TentacleTrace.Events.Count;
            Rulebook.Trigger(new RuleCastSpell(new AbilityData(lent), new TargetWrapper(stage.Centre)));
            yield return Running("the other caster's field", () => stage.Fields.Length == 2 && stage.Fields.All(value => (int)TentacleTrace.Read(stage.State(value), "Round") >= 0), 10);
            yield return GameFrames(5);
            AreaEffectEntityData theirs = stage.Fields.Single(value => !ReferenceEquals(value, own));
            var control = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl").GetMethod("DismissalAt", Any, null, new[] { typeof(UnitEntityData), typeof(Vector3) }, null);
            row["twoCasters"] = new JObject
            {
                ["levels"] = new JArray((int)TentacleTrace.Read(stage.State(own), "CasterLevel"), (int)TentacleTrace.Read(stage.State(theirs), "CasterLevel")), ["holder"] = OnUnit(main, stage.Held)?.SourceAreaEffectId == own.UniqueId ? "the stronger" : "the weaker",
                ["checksByTheWeaker"] = TentacleTrace.Events.Skip(at).Count(value => (string)value["event"] == "check" && (string)value["unit"] == main.UniqueId && (string)value["field"] == theirs.UniqueId),
                ["wizardDismisses"] = ReferenceEquals(control.Invoke(null, new object[] { stage.Caster, stage.Centre }), own), ["foeDismisses"] = ReferenceEquals(control.Invoke(null, new object[] { foe, stage.Centre }), theirs)
            };
            Expect((string)row["twoCasters"]["holder"] == "the stronger" && (int)row["twoCasters"]["checksByTheWeaker"] == 0 && (bool)row["twoCasters"]["wizardDismisses"] && (bool)row["twoCasters"]["foeDismisses"], "two casters' fields were mixed up");

            // BT26: a creature taken out of play is let go, and only that creature. First one of the area's own, then a party member.
            var removed = new JObject();
            row["removed"] = removed;
            summoned.Position = stage.Centre + stage.Away * 2f;
            yield return NextPulse(stage, 15);
            yield return GameFrames(3);
            foreach (UnitEntityData unit in new[] { summoned, main })
            {
                UnitEntityData other = ReferenceEquals(unit, main) ? summoned : main;
                bool before1 = OnUnit(unit, stage.Held) != null, before2 = OnUnit(other, stage.Held) != null;
                unit.IsInGame = false;
                stage.Runtime.GetMethod("Tick", Any).Invoke(null, null);
                JObject gone = new JObject { ["heldBefore"] = before1, ["held"] = OnUnit(unit, stage.Held) != null, ["terrain"] = OnUnit(unit, stage.Terrain) != null, ["otherHeldBefore"] = before2, ["otherHeld"] = OnUnit(other, stage.Held) != null, ["fields"] = stage.Fields.Length };
                unit.IsInGame = true;
                removed[ReferenceEquals(unit, main) ? "partyMember" : "ofTheArea"] = gone;
                Expect((bool)gone["heldBefore"] && !(bool)gone["held"] && !(bool)gone["terrain"] && (bool)gone["otherHeld"] == (bool)gone["otherHeldBefore"] && (int)gone["fields"] == 2, "a creature that was taken away kept its hold, or another lost its own");
                yield return GameFrames(10);
            }

            // BT32: the words a player reads.
            object set = stage.Runtime.GetProperty("Blueprints", Any).GetValue(null, null);
            var texts = new JObject();
            row["texts"] = texts;
            foreach (string name in new[] { "Spell", "BreakFree", "KeepStruggling", "Dismiss", "Held", "Control", "Terrain" })
            {
                var fact = (Kingmaker.Blueprints.Facts.BlueprintUnitFact)Member(set, name);
                texts[name] = fact.Name + ": " + fact.Description;
            }

            // BT18. Grant the real effect while already held and slowed, then remove it on the same tile.
            foreach (object wait in Renew(stage)) yield return wait;
            var heldBeforeFlight = OnUnit(main, stage.Held);
            int beforeFlight = TraceCount("check", main), firstDamage = main.Damage, firstDice = TraceCount("field-die", null);
            var changes = new JObject { ["heldBefore"] = heldBeforeFlight != null, ["terrainBefore"] = OnUnit(main, stage.Terrain) != null };
            row["terrainWhileHeld"] = changes;
            var carrier = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(
                (string)Product("KingmakerGunslinger.ElementalRaces.AerialObserverFlightContract").GetField("CarrierGuid", Any).GetValue(null));
            var grantedWings = main.Descriptor.AddBuff(carrier, main, TimeSpan.FromMinutes(5));
            Expect(grantedWings != null, "Wings of Air could not be applied");
            if (grantedWings == null) yield break;
            tentacles.Own("Wings of Air", () => { if (ReferenceEquals(OnUnit(main, carrier), grantedWings)) grantedWings.Remove(); });
            yield return GameFrames(5);
            changes["active"] = grantedWings.IsTurnedOn && !grantedWings.IsSuppressed;
            changes["terrainDuring"] = OnUnit(main, stage.Terrain) != null;
            changes["sameHoldDuring"] = ReferenceEquals(heldBeforeFlight, OnUnit(main, stage.Held));
            grantedWings.Remove();
            yield return GameFrames(5);
            changes["terrainAfter"] = OnUnit(main, stage.Terrain) != null;
            changes["sameHoldAfter"] = ReferenceEquals(heldBeforeFlight, OnUnit(main, stage.Held));
            changes["newChecks"] = TraceCount("check", main) - beforeFlight;
            changes["newDice"] = TraceCount("field-die", null) - firstDice;
            changes["newDamage"] = main.Damage - firstDamage;
            Expect((bool)changes["heldBefore"] && (bool)changes["terrainBefore"] && (bool)changes["active"] &&
                !(bool)changes["terrainDuring"] && (bool)changes["terrainAfter"] && (bool)changes["sameHoldDuring"] &&
                (bool)changes["sameHoldAfter"] && (int)changes["newChecks"] == 0 && (int)changes["newDice"] == 0 &&
                (int)changes["newDamage"] == 0, "changing flight in place changed the hold or failed to change the ground penalty");
        }
    }
}
