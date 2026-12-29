using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>One wizard with Black Tentacles, the party's main character and one enemy, for the combat scenes.</summary>
        private sealed class TentacleStage
        {
            internal Type Runtime;
            internal BlueprintAbility Spell, BreakFree, Dismiss;
            internal BlueprintActivatableAbility Keep;
            internal BlueprintBuff Held, Terrain, Control;
            internal UnitEntityData Main, Caster, Foe;
            internal Spellbook Book;
            internal Vector3 Centre, Away;
            internal CombatController Combat;

            internal AreaEffectEntityData[] Fields { get { return (AreaEffectEntityData[])Runtime.GetMethod("ActiveAreas", Any).Invoke(null, null); } }
            internal object State(AreaEffectEntityData area) { return Runtime.GetMethod("FieldOf", Any).Invoke(null, new object[] { area }); }
        }

        private IEnumerator<object> BlackTentaclesCombat()
        {
            switch (Id("scene"))
            {
                case "hands": return TentacleScene(TentacleHands);
                case "pistol-strikes":
                case "strikes": return TentacleScene(TentacleStrikes);
                case "automatic": return TentacleScene(TentacleAutomatic);
                case "ranged": return TentacleScene(TentacleRanged);
                case "mounted-save": return MountedPersistence(false);
                case "mounted-loaded": return MountedPersistence(true);
                case "mounted-turn":
                case "mounted-real":
                case "mounted-both":
                case "mounted-rider":
                case "mounted-unmounted":
                case "mounted-delay":
                case "mounted-ordinary":
                case "mounted-spent":
                case "mounted-held":
                case "mounted-held-attack":
                case "mounted-held-approach":
                case "mounted-held-real":
                case "mounted-arrival":
                case "mounted-switch": return TentacleScene(TentacleMounted);
                case "dismissal": return TentacleScene(TentacleDismissal);
                case "defences": return TentacleScene(TentacleDefences);
                case "timing": return TentacleScene(TentacleTiming);
                case "nested": return TentacleScene(TentacleNested);
                case "hand-edits": return TentacleScene(TentacleHandEdits);
                case "access": return TentacleAccess();
                case "acquisition": return TentacleAcquisition();
                case "scenery": return TentacleScenery();
                case "remainder": return TentacleOutdoors(TentacleRemainder);
                case "load": return TentacleScene(TentacleLoad);
                case "choices": return TentacleScene(TentacleChoices);
                case "steps": return TentacleScene(TentacleSteps);
                case "collision": return TentacleScene(TentacleCollision);
                case "overlap": return TentacleScene(TentacleOverlap);
                case "metamagic": return TentacleScene(TentacleMetamagic);
                case "attacks": return TentacleScene(TentacleAttacks);
                case "coincident": return TentacleScene(TentacleCoincident);
                case "reach": return TentacleOutdoors(TentacleReach);
                case "manticore":
                case "manticore-cotw":
                case "manticore-standard": return TentacleScene(TentacleManticore);
                case "crowd": return TentacleScene(TentacleCrowd);
                case "numbers": return TentacleScene(TentacleNumbers);
                case "orders": return TentacleScene(TentacleOrders);
                case "restraints": return TentacleScene(TentacleRestraints);
                case "retry": return TentacleScene(TentacleRetry);
                case "effects": return TentacleScene(TentacleEffects);
                case "shared-expanded":
                case "shared": return TentacleScene(TentacleShared);
                case "icons": return TentacleScene(TentacleIcons);
                case "highlight": return TentacleScene(TentacleHighlight);
                case "persist-written": return TentaclePersistWritten();
                case "persist-empty": return TentaclePersistEmpty();
                case "persist-empty-loaded": return TentaclePersistEmptyLoaded();
                case "persist-dispelled": return TentaclePersistDispelled();
                case "persist-routes": return TentaclePersistRoutes();
                case "persist-orphan": return TentaclePersistOrphan();
                case "persist-orphan-loaded": return TentaclePersistOrphanLoaded();
                case "market": return TentacleMarket();
                case "persist-setup": return TentaclePersistSetup();
                case "persist-after-save": return TentaclePersistAfterSave();
                case "persist-loaded": return TentaclePersistLoaded();
                case "persist-travel": return TentaclePersistTravel();
                default: throw new InvalidOperationException("unknown Black Tentacles scene " + Id("scene"));
            }
        }

        // For scenes requiring manual play, opt out on the controlled actor's own switch once per hold.
        // This leaves enemy decisions, the product blueprint, scheduling and costs alone.
        private static void ChooseManualEscape(BlueprintActivatableAbility toggle)
        {
            TentacleTrace.OnNewHold = (id, row) =>
            {
                UnitEntityData unit = Game.Instance.State.Units.FirstOrDefault(value => value != null && value.UniqueId == id);
                if (unit == null || !unit.IsDirectlyControllable) return;
                ActivatableAbility fact = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value => ReferenceEquals(value.Blueprint, toggle));
                if (fact == null) return;
                row["autoBeforeManualChoice"] = fact.IsOn;
                fact.IsOn = false;
                row["autoAfterManualChoice"] = fact.IsOn;
            };
        }

        private IEnumerator<object> TentacleScene(Func<TentacleStage, IEnumerable<object>> scene)
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            Type runtime = Product(TentacleRuntime);
            object set = runtime.GetProperty("Blueprints", Any).GetValue(null, null);
            Expect(set != null, "Black Tentacles is not registered");
            if (set == null) yield break;
            var stage = new TentacleStage
            {
                Runtime = runtime, Spell = (BlueprintAbility)Member(set, "Spell"), BreakFree = (BlueprintAbility)Member(set, "BreakFree"),
                Dismiss = (BlueprintAbility)Member(set, "Dismiss"), Keep = (BlueprintActivatableAbility)Member(set, "KeepStruggling"),
                Held = (BlueprintBuff)Member(set, "Held"), Terrain = (BlueprintBuff)Member(set, "Terrain"), Control = (BlueprintBuff)Member(set, "Control"),
                Main = game.Player.MainCharacter.Value, Combat = game.TurnBasedCombatController
            };
            UnitEntityData main = stage.Main;
            var mode = SettingsRoot.Instance.EnableTurnBasedMode;
            bool wasTurnBased = mode.CurrentValue;
            Vector3 mainBefore = main.Position;
            int capacity = main.Stats.HitPoints.BaseValue, damage = main.Damage;
            ItemEntity primary = main.Body.PrimaryHand.MaybeItem, secondary = main.Body.SecondaryHand.MaybeItem;
            UnitEntityData[] brains = game.State.Units.Where(unit => unit != null && unit.IsBrainActive).ToArray();
            tentacles.Own("main character", () =>
            {
                main.Commands.InterruptAll(true);
                main.Position = mainBefore;
                main.Stats.HitPoints.BaseValue = capacity;
                main.Damage = damage;
                ClearCooldowns(main);
                Wield(main, primary, secondary);
                if (main.Stats.HitPoints.BaseValue != capacity || main.Damage != damage || !ReferenceEquals(main.Body.PrimaryHand.MaybeItem, primary) ||
                    !ReferenceEquals(main.Body.SecondaryHand.MaybeItem, secondary)) throw new InvalidOperationException("the main character did not return to its own state");
            });
            tentacles.Own("silenced brains", () => { foreach (UnitEntityData unit in brains) unit.IsBrainActive = true; });
            tentacles.Own("turn-based mode", () =>
            {
                mode.CurrentValue = wasTurnBased;
                stage.Combat.Activate();
            });
            tentacles.Own("spawned actors", () =>
            {
                foreach (UnitEntityData unit in spawned.ToArray())
                {
                    spawned.Remove(unit);
                    observer.Units.Remove(unit);
                    RemoveWitness(unit);
                }
            });
            tentacles.Own("combat", () =>
            {
                foreach (UnitEntityData unit in spawned.Concat(new[] { main })) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
            });
            tentacles.Own("fields", () =>
            {
                foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
                runtime.GetMethod("Tick", Any).Invoke(null, null);
            });
            tentacles.Own("trace hooks", () =>
            {
                TentacleTrace.Remove();
                if (TentacleTrace.HooksLeft != 0) throw new InvalidOperationException(TentacleTrace.HooksLeft + " trace hooks are still installed");
            });
            TentacleTrace.Install(runtime, strikes: Id("scene") == "strikes" || Id("scene") == "pistol-strikes");
            bool mounted = Id("scene").StartsWith("mounted-", StringComparison.Ordinal);
            if (Id("scene") != "automatic" && !mounted) ChooseManualEscape(stage.Keep);
            Record["trace"] = TentacleTrace.Events;
            // Every die a scene does not choose itself is a ten, and a squeeze during a cast never loses the spell by chance.
            TentacleTrace.SteadyFieldSeed = Seed(10);
            TentacleTrace.DamageCheckSeed = Seed(19);
            bool mainBrain = main.IsBrainActive;
            SilenceOthers();
            if (mounted) main.IsBrainActive = mainBrain;
            JObject place = TentacleGround(main.Position, out stage.Centre, out stage.Away);
            Record["ground"] = place;
            main.Position = stage.Centre;
            main.Stats.HitPoints.BaseValue = 300;
            stage.Caster = SpawnFriendly("TentacleWizard", stage.Centre + stage.Away * 7.6f);
            // A real enemy joins combat on sight, even before JoinTentacleFight. KMC's
            // exploration admission must have happened before that enemy exists.
            if (!mounted) SpawnTentacleFoe(stage);
            stage.Caster.Stats.HitPoints.BaseValue = 300;
            stage.Caster.IsBrainActive = false;
            tentacleWizard = stage.Caster;
            tentaclePost = stage.Centre + stage.Away * 9.5f;
            stage.Caster.Descriptor.CustomName = "Wizard";
            BlueprintRoot.Instance.UITutorials.TBMStarted.Lock?.Unlock();
            foreach (var hint in UnityEngine.Object.FindObjectsOfType<Kingmaker.UI.Tooltip.TutorialWindow>()) if (hint.isActiveAndEnabled) hint.CloseWindow();
            yield return Until("the spawned units to enter the area", () => stage.Caster.IsInState && (mounted || stage.Foe.IsInState), 20);

            stage.Caster.Descriptor.Stats.Intelligence.BaseValue = 20;
            var wizard = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
            Level(stage.Caster, wizard, null, 7);
            stage.Book = stage.Caster.Descriptor.DemandSpellbook(wizard);
            for (int raised = 0; stage.Book.CasterLevel < 7 && raised < 7; raised++) stage.Book.AddCasterLevel();
            stage.Book.AddKnown(4, stage.Spell, true);
            stage.Book.Rest();
            Expect(stage.Book.Memorize(new AbilityData(stage.Spell, stage.Book)), "Black Tentacles could not be prepared");
            stage.Book.Rest();
            Record["ids"] = new JObject { ["caster"] = stage.Caster.UniqueId, ["ally"] = main.UniqueId, ["hostile"] = stage.Foe?.UniqueId };
            if (!mounted) JoinTentacleFight(stage, false);
            foreach (object wait in scene(stage)) yield return wait;
        }

        private void SpawnTentacleFoe(TentacleStage stage)
        {
            stage.Foe = SpawnHostile(stage.Main, stage.Centre - stage.Away * 1.5f);
            stage.Foe.Stats.HitPoints.BaseValue = 300;
            stage.Foe.IsBrainActive = false;
            stage.Foe.Descriptor.CustomName = "Foe";
        }

        private static void Wield(UnitEntityData unit, ItemEntity primary, ItemEntity secondary)
        {
            if (unit.Body.SecondaryHand.HasItem) unit.Body.SecondaryHand.RemoveItem();
            if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem();
            if (primary != null) unit.Body.PrimaryHand.InsertItem(primary);
            if (secondary != null) unit.Body.SecondaryHand.InsertItem(secondary);
        }

        private static void JoinTentacleFight(TentacleStage stage, bool turnBased, bool alreadyInTurns = false)
        {
            var mode = SettingsRoot.Instance.EnableTurnBasedMode;
            if (!alreadyInTurns)
            {
                mode.CurrentValue = false;
                stage.Combat.Activate();
            }
            foreach (UnitEntityData unit in new[] { stage.Caster, stage.Foe, stage.Main }) unit.JoinCombat();
            foreach (UnitEntityData unit in new[] { stage.Caster, stage.Main })
            {
                if (!unit.Memory.Contains(stage.Foe)) unit.Memory.Add(stage.Foe);
                if (!stage.Foe.Memory.Contains(unit)) stage.Foe.Memory.Add(unit);
            }
            // UnitCombatJoinController compares the party flag before and after
            // updating it. In a native turn-based start let that controller see
            // the transition and publish it to KMC and the game's turn controller.
            if (!alreadyInTurns)
            {
                Game.Instance.Player.UpdateIsInCombat();
                if (turnBased) { mode.CurrentValue = true; stage.Combat.Activate(); }
            }
            foreach (var hint in Resources.FindObjectsOfTypeAll<Kingmaker.UI.Tooltip.TutorialWindow>()) hint.gameObject.SetActive(false);
        }

        private UnitEntityData tentacleWizard;
        private Vector3? tentaclePost;

        private static void ClearCooldowns(UnitEntityData unit)
        {
            var cooldown = unit.CombatState.Cooldown;
            cooldown.Initiative = cooldown.StandardAction = cooldown.MoveAction = cooldown.SwiftAction = 0f;
        }

        private static void Ready(UnitEntityData unit) { unit.Commands.InterruptAll(true); ClearCooldowns(unit); }

        /// <summary>Conditions below run in real time, so nothing may leave the game paused.</summary>
        private object Running(string name, Func<bool> condition, double seconds)
        {
            return Until(name, () =>
            {
                Game.Instance.IsPaused = false;
                // An idle wizard follows the party, and would walk into its own field.
                if (tentaclePost.HasValue && Vector3.Distance(tentacleWizard.Position, tentaclePost.Value) > 0.3f) tentacleWizard.Position = tentaclePost.Value;
                return condition();
            }, seconds);
        }

        private IEnumerable<object> CastTentacles(TentacleStage stage, Vector3 point, int natural)
        {
            int fields = stage.Fields.Length;
            stage.Book.Rest();
            SpellSlot slot = stage.Book.GetMemorizedSpells(4).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, stage.Spell));
            Ready(stage.Caster);
            TentacleTrace.FieldSeeds.Enqueue(Seed(natural));
            var casting = new UnitUseAbility(slot.Spell, new TargetWrapper(point));
            stage.Caster.Commands.Run(casting);
            yield return Running("the cast", () => casting.IsFinished && (casting.ExecutionProcess == null || casting.ExecutionProcess.IsEnded), 40);
            yield return GameFrames(10);
            Expect(casting.Result == UnitCommand.ResultType.Success && stage.Fields.Length == fields + 1, "a fixture cast failed: " + casting.Result);
        }

        private static BlueprintItemWeapon PlainWeapon(string typeName, bool twoHanded)
        {
            return ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value != null && value.Type != null && value.IsTwoHanded == twoHanded &&
                    !value.IsMagic && !value.Double && string.Equals(value.name, typeName, StringComparison.Ordinal))
                .OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
        }

        /// <summary>One ordered attack: what it planned, whether a blow was struck, and what it cost.</summary>
        private IEnumerable<object> OrderAttack(string label, JObject into, UnitEntityData attacker, UnitEntityData target)
        {
            Ready(attacker);
            var row = new JObject { ["holdsInTwoHands"] = attacker.Body.PrimaryHand.MaybeWeapon != null && attacker.Body.PrimaryHand.MaybeWeapon.HoldInTwoHands };
            into[label] = row;
            int messages = TentacleTrace.Messages.Count;
            var attack = new UnitAttack(target) { ForceFullAttack = true };
            attacker.Commands.Run(attack);
            yield return Running(label, () => attack.IsFinished, 20);
            var planned = (List<AttackHandInfo>)typeof(UnitAttack).GetField("m_AllAttacks", Any).GetValue(attack);
            row["planned"] = new JArray(planned.Select(value => (object)((value.Hand is Kingmaker.Items.Slots.HandSlot hand ? hand.IsPrimaryHand ? "main:" : "off:" : "limb:") +
                value.Weapon.Blueprint.name)).ToArray());
            row["result"] = attack.Result.ToString();
            row["struck"] = attack.LastExecutedAttack != null;
            row["standardCooldown"] = Math.Round(attacker.CombatState.Cooldown.StandardAction, 2);
            row["messages"] = new JArray(TentacleTrace.Messages.Skip(messages).Cast<object>().ToArray());
        }

        /// <summary>BT09 and BT10, with BT06's caster in its own field. Real time; weapons and dice are chosen, commands are ordinary.</summary>
        private IEnumerable<object> TentacleHands(TentacleStage stage)
        {
            UnitEntityData main = stage.Main;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 30;
            var row = new JObject();
            Record["hands"] = row;
            var greatsword = new ItemEntityWeapon(PlainWeapon("StandardGreatsword", true));
            var longsword = new ItemEntityWeapon(PlainWeapon("StandardLongsword", false));
            var shortsword = new ItemEntityWeapon(PlainWeapon("StandardShortsword", false));
            Wield(main, longsword, null);
            foreach (object wait in OrderAttack("freeLongsword", row, main, stage.Foe)) yield return wait;

            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            Expect(OnUnit(main, stage.Held) != null && OnUnit(stage.Foe, stage.Held) == null, "the fixture needs the ally held and the foe free");
            foreach (object wait in OrderAttack("heldLongsword", row, main, stage.Foe)) yield return wait;
            Wield(main, longsword, shortsword);
            foreach (object wait in OrderAttack("heldTwoWeapons", row, main, stage.Foe)) yield return wait;
            Wield(main, greatsword, null);
            foreach (object wait in OrderAttack("heldGreatsword", row, main, stage.Foe)) yield return wait;

            Expect((bool)row["freeLongsword"]["holdsInTwoHands"] && (bool)row["freeLongsword"]["struck"], "a free creature should grip a longsword in both hands and strike");
            Expect(!(bool)row["heldLongsword"]["holdsInTwoHands"] && (bool)row["heldLongsword"]["struck"], "a held creature should still strike with a longsword in one hand");
            Expect((bool)row["heldTwoWeapons"]["struck"] && row["heldTwoWeapons"]["planned"].All(value => ((string)value).StartsWith("main:", StringComparison.Ordinal)),
                "a held creature used its second weapon");
            Expect(!(bool)row["heldGreatsword"]["struck"] && (double)row["heldGreatsword"]["standardCooldown"] == 0 &&
                row["heldGreatsword"]["messages"].Any(value => ((string)value).IndexOf("two-handed", StringComparison.Ordinal) >= 0),
                "a held creature used a greatsword, or the refusal cost something or said nothing");

            // The caster walks into its own field and is caught like anyone else.
            var casting = new JObject();
            Record["concentration"] = casting;
            TentacleTrace.FieldSeeds.Clear();
            Ready(stage.Caster);
            tentaclePost = null;
            stage.Caster.Position = stage.Centre + stage.Away * 2f;
            yield return Running("the caster to be caught", () => OnUnit(stage.Caster, stage.Held) != null, 15);
            casting["casterHeldByItsOwnField"] = true;
            var haste = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("486eaff58293f6441a5c2759c4872f98");
            var missile = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("4ac47ddb9fa1eaf43a1b6809980cfbd2");
            Expect(haste != null && missile != null, "the fixture spells were not found");
            if (haste == null || missile == null) yield break;
            stage.Book.AddKnown(3, haste, true);
            stage.Book.AddKnown(1, missile, true);
            stage.Book.Rest();
            Expect(stage.Book.Memorize(new AbilityData(haste, stage.Book)) && stage.Book.Memorize(new AbilityData(missile, stage.Book)), "the fixture spells could not be prepared");
            foreach (object[] attempt in new[] { new object[] { "hasteFails", haste, 3, 12, false }, new object[] { "hasteSucceeds", haste, 3, 13, true }, new object[] { "missileSucceeds", missile, 1, 11, true } })
            {
                string label = (string)attempt[0];
                var blueprint = (BlueprintAbility)attempt[1];
                stage.Book.Rest();
                Ready(stage.Caster);
                SpellSlot slot = stage.Book.GetMemorizedSpells((int)attempt[2]).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, blueprint));
                int seen = TentacleTrace.Events.Count;
                int difficulty = 22 + (int)attempt[2];
                Expect(OnUnit(stage.Caster, stage.Held) != null, label + ": the fixture needs the caster held");
                TentacleTrace.ConcentrationSeeds.Enqueue(Seed((int)attempt[3]));
                var command = new UnitUseAbility(slot.Spell, new TargetWrapper(ReferenceEquals(blueprint, haste) ? stage.Caster : stage.Foe));
                stage.Caster.Commands.Run(command);
                yield return Running(label, () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 30);
                // A squeeze during the cast brings the engine's own check for damage, at another difficulty.
                JToken[] all = TentacleTrace.Events.Skip(seen).Where(value => (string)value["event"] == "concentration").ToArray();
                JToken check = all.LastOrDefault(value => (int)value["DC"] == difficulty);
                var result = new JObject
                {
                    ["result"] = command.Result.ToString(), ["checks"] = all.Count(value => (int)value["DC"] == difficulty), ["check"] = check, ["checksForDamage"] = all.Count(value => (int)value["DC"] != difficulty),
                    ["slotSpent"] = !slot.Available, ["standardCooldown"] = Math.Round(stage.Caster.CombatState.Cooldown.StandardAction, 2), ["stillHeld"] = OnUnit(stage.Caster, stage.Held) != null
                };
                casting[label] = result;
                Expect((int)result["checks"] == 1 && check != null && (bool)check["Success"] == (bool)attempt[4],
                    label + ": not one check at DC " + difficulty + " with the expected outcome");
                Expect((command.Result == UnitCommand.ResultType.Success) == (bool)attempt[4] && !slot.Available, label + ": the cast or its slot did not follow the check");
            }

            // Free again, nothing of the restriction is left and no check is asked for.
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the field's end", () => stage.Fields.Length == 0, 15);
            Wield(main, greatsword, null);
            foreach (object wait in OrderAttack("greatswordAfterwards", row, main, stage.Foe)) yield return wait;
            Expect((bool)row["greatswordAfterwards"]["struck"], "the greatsword is still refused after the field ended");
            int before = TraceCount("concentration", stage.Caster);
            stage.Book.Rest();
            Ready(stage.Caster);
            var last = new UnitUseAbility(stage.Book.GetMemorizedSpells(1).First(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, missile)).Spell, new TargetWrapper(stage.Foe));
            stage.Caster.Commands.Run(last);
            yield return Running("a free cast", () => last.IsFinished, 30);
            casting["checksWhenFree"] = TraceCount("concentration", stage.Caster) - before;
            Expect((int)casting["checksWhenFree"] == 0 && last.Result == UnitCommand.ResultType.Success, "a free caster was asked to concentrate");
        }

        private static JObject Attempts(UnitEntityData unit)
        {
            JToken[] rows = TentacleTrace.Events.Where(value => (string)value["event"] == "break-free" && (string)value["unit"] == unit.UniqueId).ToArray();
            return new JObject { ["times"] = new JArray(rows.Select(value => value["gameSeconds"]).ToArray()), ["success"] = new JArray(rows.Select(value => value["Success"]).ToArray()) };
        }

        /// <summary>BT15. Default escape, player opt-out and orders in real time, then an enemy in real time and in turns.</summary>
        private IEnumerable<object> TentacleAutomatic(TentacleStage stage)
        {
            UnitEntityData main = stage.Main, foe = stage.Foe;
            var row = new JObject();
            Record["automatic"] = row;
            foe.Stats.AdditionalCMD.BaseValue += 30;
            // Native combat preparation clears cooldowns before assigning initiative.
            // Observe the real budget at application, including an already spent
            // standard while the player is inspecting the new switch.
            yield return Running("the opening initiative roll", () => main.CombatState.Prepared, 15);
            TentacleTrace.OnNewHold = (id, grab) =>
            {
                if (id == main.UniqueId) row["atFirstGrab"] = Budget(main);
            };
            // Tens hold the ally through two rounds; after that the tentacles miss whatever has broken free.
            main.CombatState.Cooldown.StandardAction = 60f; // inspect the switch before an action is available
            foreach (object wait in CastTentacles(stage, stage.Centre, 10)) yield return wait;
            TentacleTrace.OnNewHold = null;
            Expect(row["atFirstGrab"] != null && !(bool)row["atFirstGrab"]["hasStandard"] &&
                (double)row["atFirstGrab"]["standardCooldown"] > 0, "the opening standard was available at the grab");
            foreach (int natural in new[] { 10, 10, 2, 2, 2, 2 }) TentacleTrace.FieldSeeds.Enqueue(Seed(natural));
            Expect(OnUnit(main, stage.Held) != null, "the fixture needs the ally held");
            ActivatableAbility keep = main.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value => ReferenceEquals(value.Blueprint, stage.Keep));
            Expect(keep != null, "the switch was not granted");
            if (keep == null) yield break;
            row["onAtFirstGrab"] = keep.IsOn;
            Expect(keep.IsOn && TraceCount("break-free", main) == 0, "escape was off by default or spent an unavailable action");
            new MechanicActionBarSlotActivableAbility { Unit = main, ActivatableAbility = keep }.OnClick();
            Ready(main);
            main.IsBrainActive = false;
            yield return Running("two seconds after opting out", WaitSeconds(2), 20);
            row["attemptsWithTheSwitchOff"] = TraceCount("break-free", main);
            Expect(!keep.IsOn && main.HasStandardAction(), "the player's opt-out did not stick");
            // An order the player gave comes first, even with the switch on.
            Wield(main, new ItemEntityWeapon(PlainWeapon("StandardLongsword", false)), null);
            var attack = new UnitAttack(foe);
            main.Commands.Run(attack);
            foreach (int natural in new[] { 2, 20 }) TentacleTrace.EscapeSeeds.Enqueue(Seed(natural));
            new MechanicActionBarSlotActivableAbility { Unit = main, ActivatableAbility = keep }.OnClick();
            row["switchIsOn"] = keep.IsOn;
            yield return Running("the ordered attack", () => attack.IsFinished, 20);
            row["orderedAttack"] = new JObject { ["result"] = attack.Result.ToString(), ["struck"] = attack.LastExecutedAttack != null, ["attemptsDuringIt"] = TraceCount("break-free", main) };
            yield return Running("the automatic escape", () => TraceCount("break-free", main) >= 2, 40);
            yield return GameFrames(30);
            row["ally"] = Attempts(main);
            row["heldAfterwards"] = OnUnit(main, stage.Held) != null;
            row["switchLeft"] = main.Descriptor.ActivatableAbilities.Enumerable.Any(value => ReferenceEquals(value.Blueprint, stage.Keep));
            yield return Running("seven quiet seconds", WaitSeconds(7), 40);
            row["attemptsAfterEscaping"] = TraceCount("break-free", main) - 2;
            double[] times = row["ally"]["times"].Select(value => (double)value).ToArray();
            Expect((int)row["attemptsWithTheSwitchOff"] == 0 && (bool)row["switchIsOn"], "the switch did nothing, or was not needed");
            Expect((bool)row["orderedAttack"]["struck"] && (int)row["orderedAttack"]["attemptsDuringIt"] == 0, "the automatic escape overruled the player's attack");
            Expect(times.Length == 2 && times[1] - times[0] >= 5.5 && times[1] - times[0] < 8, "the automatic attempts were not paid one by one");
            Expect(!(bool)row["heldAfterwards"] && !(bool)row["switchLeft"] && (int)row["attemptsAfterEscaping"] == 0, "the switch outlived the hold");

            // A fresh hold must try on its own without a click.
            yield return FieldsEnd(stage);
            Ready(main);
            TentacleTrace.FieldSeeds.Clear();
            TentacleTrace.EscapeSeeds.Clear();
            TentacleTrace.EscapeSeeds.Enqueue(Seed(2));
            int previous = TraceCount("break-free", main), firstEvent = TentacleTrace.Events.Count;
            TentacleTrace.WatchedUnit = main;
            TentacleTrace.WatchedAbility = stage.BreakFree;
            foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
            yield return Running("a new hold with no input", () => TraceCount("break-free", main) > previous, 10);
            yield return GameFrames(5);
            row["withoutClick"] = TraceCount("break-free", main) - previous;
            TentacleTrace.WatchedUnit = null;
            TentacleTrace.WatchedAbility = null;
            var fresh = TentacleTrace.Events.Skip(firstEvent).Where(value => (string)value["unit"] == main.UniqueId).ToArray();
            var grabs = fresh.Where(value => (string)value["event"] == "grab" && (bool)value["applied"]).ToArray();
            var attempts = fresh.Where(value => (string)value["event"] == "break-free").ToArray();
            var paid = fresh.Where(value => (string)value["event"] == "command" && (string)value["moment"] == "paid").ToArray();
            row["paymentsWithoutClick"] = paid.Length;
            Expect(grabs.Length == 1 && attempts.Length == 1 && (bool)attempts[0]["resolved"] &&
                (int)attempts[0]["Generation"] == (int)grabs[0]["generation"] && paid.Length == 1 &&
                (double)paid[0]["standardCooldown"] > 0 && main.CombatState.Cooldown.StandardAction > 0,
                "the fresh hold must resolve one automatic attempt and charge exactly one standard action");

            // A real enemy with its own brain and a two-handed weapon, held where it can reach nobody.
            foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
            yield return Running("the first field's end", () => stage.Fields.Length == 0, 15);
            TentacleTrace.FieldSeeds.Clear();
            foe.Position = stage.Centre - stage.Away * 9f;
            main.Position = stage.Centre + stage.Away * 9f;
            foreach (bool turnBased in new[] { false, true })
            {
                string label = turnBased ? "enemyInTurns" : "enemyInRealTime";
                UnitEntityData enemy = SpawnBandit(stage, stage.Centre, label);
                yield return Running("the enemy to enter", () => enemy.IsInState, 20);
                enemy.Stats.HitPoints.BaseValue = 300;
                var seen = new JObject { ["blueprint"] = enemy.Blueprint.name, ["brainActions"] = enemy.Brain.AvailableActions.Count, ["weapon"] = enemy.Body.PrimaryHand.MaybeWeapon?.Blueprint.name };
                row[label] = seen;
                foreach (object wait in CastTentacles(stage, stage.Centre, 19)) yield return wait;
                for (int i = 0; i < 6; i++) TentacleTrace.FieldSeeds.Enqueue(Seed(19));
                seen["held"] = OnUnit(enemy, stage.Held) != null;
                enemy.JoinCombat();
                if (!enemy.Memory.Contains(main)) enemy.Memory.Add(main);
                if (!main.Memory.Contains(enemy)) main.Memory.Add(enemy);
                Ready(enemy);
                foreach (int natural in new[] { 2, 2 }) TentacleTrace.EscapeSeeds.Enqueue(Seed(natural));
                if (turnBased) JoinTentacleFight(stage, true);
                enemy.IsBrainActive = true;
                yield return Running(label, () =>
                {
                    if (turnBased)
                    {
                        TurnController turn = stage.Combat.CurrentTurn;
                        if (turn != null && !ReferenceEquals(turn.Unit, enemy) && !stage.Combat.WaitingForUI.Value &&
                            (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting)) turn.ForceToEnd(true);
                    }
                    return TraceCount("break-free", enemy) >= 1;
                }, 60);
                yield return GameFrames(20);
                seen["startedByItsOwnBrain"] = TentacleTrace.Events.Count(value => (string)value["event"] == "struggle-without-a-click" && (string)value["unit"] == enemy.UniqueId && (bool)value["hasStandard"]);
                seen["budget"] = Budget(enemy);
                yield return Running("two more seconds", WaitSeconds(turnBased ? 0.1 : 2), 20);
                seen["attempts"] = Attempts(enemy);
                Expect((bool)seen["held"] && (int)seen["brainActions"] > 0, label + ": the enemy was not a held creature with its own brain");
                Expect((int)seen["startedByItsOwnBrain"] == 1 && !(bool)seen["budget"]["hasStandard"] && TraceCount("break-free", enemy) == 1, label + ": the enemy did not pay for exactly one attempt");
                enemy.IsBrainActive = false;
                enemy.Commands.InterruptAll(true);
                enemy.CombatState.LeaveCombat();
                JoinTentacleFight(stage, false);
                foreach (AreaEffectEntityData area in stage.Fields) area.ForceEnd();
                yield return Running("the field's end", () => stage.Fields.Length == 0, 15);
                TentacleTrace.FieldSeeds.Clear();
                TentacleTrace.EscapeSeeds.Clear();
                enemy.Position = stage.Centre - stage.Away * 10f;
            }
        }

        // Match the stranded bandit's own brain, but offer a useful one-handed
        // attack. The fixture gives this enemy neither an attack nor an escape order.
        private IEnumerable<object> TentacleRanged(TentacleStage stage)
        {
            var results = new JObject();
            Record["ranged"] = results;
            stage.Foe.Position = stage.Centre - stage.Away * 11f;
            stage.Main.Position = stage.Centre - stage.Away * 4.2f;
            var witness = OwnWitness();
            var ranged = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(w => w != null && w.Type != null &&
                w.IsRanged && !w.IsTwoHanded && !w.IsMagic && w.name.StartsWith("Standard", StringComparison.Ordinal))
                .OrderByDescending(w => w.Type.AttackRange.Value).ThenBy(w => w.name, StringComparer.Ordinal).ToArray();
            var thrown = ranged.First();
            Record["weaponRangesFeet"] = new JArray(ranged.Select(w => new JObject
                { ["name"] = w.name, ["range"] = w.Type.AttackRange.Value }));
            foreach (bool turns in new[] { false, true })
            {
                string label = turns ? "turns" : "realTime";
                var enemy = SpawnBandit(stage, stage.Centre, label);
                yield return Running("the bandit to enter", () => enemy.IsInState, 20);
                enemy.Stats.HitPoints.BaseValue = 300;
                Wield(enemy, new ItemEntityWeapon(thrown), null);
                TentacleTrace.FieldSeeds.Clear();
                foreach (object wait in CastTentacles(stage, stage.Centre, 20)) yield return wait;
                TentacleTrace.SteadyFieldSeed = Seed(20);
                enemy.JoinCombat();
                if (!enemy.Memory.Contains(stage.Main)) enemy.Memory.Add(stage.Main);
                if (!stage.Main.Memory.Contains(enemy)) stage.Main.Memory.Add(enemy);
                Ready(enemy);
                var equipped = enemy.Body.PrimaryHand.MaybeWeapon;
                float distance = Vector3.Distance(stage.Main.Position, enemy.Position);
                if (equipped == null || equipped.Blueprint != thrown || equipped.AttackRange.Meters < distance || distance <= 3f)
                    throw new InvalidOperationException("the bandit needs a legal ranged target in reach");
                var events = new JArray();
                var row = new JObject
                {
                    ["enemy"] = enemy.UniqueId, ["blueprint"] = enemy.Blueprint.name, ["weapon"] = thrown.name,
                    ["rangeMetres"] = equipped.AttackRange.Meters, ["targetMetres"] = distance,
                    ["actions"] = new JArray(enemy.Brain.AvailableActions.Select(a => a.GetType().Name)),
                    ["brainActions"] = enemy.Brain.AvailableActions.Count, ["before"] = Budget(enemy),
                    ["held"] = OnUnit(enemy, stage.Held) != null, ["orders"] = events
                };
                results[label] = row;
                witness.Clear();
                UnitCommand paid = null;
                Action<string, UnitCommand> observe = (moment, command) =>
                {
                    if (!(command is UnitAttack) || command is UnitAttackOfOpportunity || command.Executor != enemy) return;
                    if (moment == "paid") paid = command;
                    events.Add(new JObject
                    {
                        ["moment"] = moment, ["frame"] = Time.frameCount, ["ai"] = command.AiAction?.GetType().Name,
                        ["player"] = command.CreatedByPlayer, ["held"] = OnUnit(enemy, stage.Held) != null,
                        ["command"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command),
                        ["budget"] = Budget(enemy)
                    });
                };
                TentacleTrace.ObserveCommand = observe;
                using (new TentacleCommandListener(c => observe("start", c), c => observe("end", c)))
                {
                    if (turns) JoinTentacleFight(stage, true);
                    enemy.IsBrainActive = true;
                    yield return Running("the bandit's own decision", () =>
                    {
                        var turn = stage.Combat.CurrentTurn;
                        if (turns && turn != null && turn.Unit != enemy && !stage.Combat.WaitingForUI.Value &&
                            (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting))
                            turn.ForceToEnd(true);
                        return TraceCount("break-free", enemy) > 0 || paid != null &&
                            witness.Attacks.Any(a => a.Initiator == enemy && !a.IsAttackOfOpportunity);
                    }, 45);
                    enemy.IsBrainActive = false;
                }
                TentacleTrace.ObserveCommand = null;
                var strike = witness.Attacks.FirstOrDefault(a => a.Initiator == enemy && !a.IsAttackOfOpportunity);
                row["escapes"] = TraceCount("break-free", enemy);
                row["stillHeld"] = OnUnit(enemy, stage.Held) != null;
                row["struckWith"] = strike?.Weapon?.Blueprint?.name;
                row["range"] = strike == null ? 0f : Vector3.Distance(enemy.Position, strike.Target.Position);
                row["after"] = Budget(enemy);
                Expect((bool)row["held"] && (bool)row["stillHeld"] && (int)row["brainActions"] > 0 &&
                    (int)row["escapes"] == 0 && strike?.Weapon?.Blueprint == thrown && (float)row["range"] > 3f &&
                    paid != null && !paid.CreatedByPlayer && paid.Target?.Unit == strike.Target &&
                    events.Count(e => (string)e["moment"] == "paid" && (bool)e["held"] && !(bool)e["budget"]["hasStandard"]) == 1,
                    label + ": a held enemy with a legal throw did not attack and pay for it");
                enemy.Commands.InterruptAll(true);
                enemy.CombatState.LeaveCombat();
                JoinTentacleFight(stage, false);
                yield return FieldsEnd(stage);
                enemy.Position = stage.Centre - stage.Away * 10f;
            }
        }

        private Func<bool> WaitSeconds(double seconds)
        {
            double end = Now() + seconds;
            return () => Now() >= end;
        }

        /// <summary>An ordinary bandit from the game's own data: its blueprint, its brain and, if it has one, a two-handed weapon.</summary>
        private UnitEntityData SpawnBandit(TentacleStage stage, Vector3 position, string label)
        {
            foreach (BlueprintUnit blueprint in ResourcesLibrary.GetBlueprints<BlueprintUnit>().Where(value => value != null && value.Brain != null && value.Brain.Actions != null &&
                    value.Brain.Actions.Length > 0 && value.name.IndexOf("Bandit", StringComparison.Ordinal) >= 0 && value.Body.PrimaryHand is BlueprintItemWeapon weapon && weapon.IsMelee)
                .OrderByDescending(value => ((BlueprintItemWeapon)value.Body.PrimaryHand).IsTwoHanded).ThenBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).Take(20))
            {
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(blueprint, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                if (unit == null) continue;
                if (!unit.IsEnemy(stage.Main)) { Unqueue(unit); unit.Dispose(); continue; }
                spawned.Add(unit);
                unit.IsBrainActive = false;
                unit.Descriptor.State.Immortality.Retain();
                return unit;
            }
            throw new InvalidOperationException("no ordinary hostile bandit was found for " + label);
        }

        /// <summary>BT25's dismissal. Two overlapping fields of one caster, in turn-based combat for the cost, with an order that goes stale.</summary>
        private IEnumerable<object> TentacleDismissal(TentacleStage stage)
        {
            var row = new JObject();
            Record["dismissal"] = row;
            stage.Foe.Stats.AdditionalCMD.BaseValue += 40;
            stage.Main.Stats.AdditionalCMD.BaseValue += 40;
            tentacles.Own("main character's defense", () => stage.Main.Stats.AdditionalCMD.BaseValue -= 40);
            row["controlBefore"] = OnUnit(stage.Caster, stage.Control) != null;
            Vector3 east = stage.Centre + stage.Away * 2f, west = stage.Centre - stage.Away * 2f;
            foreach (object wait in CastTentacles(stage, west, 5)) yield return wait;
            AreaEffectEntityData first = stage.Fields.Single();
            row["controlAfterOneCast"] = TimeLeft(OnUnit(stage.Caster, stage.Control));
            yield return Running("three seconds", WaitSeconds(3), 20);
            foreach (object wait in CastTentacles(stage, east, 5)) yield return wait;
            AreaEffectEntityData second = stage.Fields.Single(value => !ReferenceEquals(value, first));
            row["controlAfterTwoCasts"] = TimeLeft(OnUnit(stage.Caster, stage.Control));
            row["controlStatuses"] = stage.Caster.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Control));
            Ability dismiss = stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss);
            Expect(dismiss != null && stage.Caster.Descriptor.Abilities.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Dismiss)) == 1, "Dismiss was not granted once");
            if (dismiss == null) yield break;
            var data = new AbilityData(dismiss);
            row["canTarget"] = new JObject
            {
                ["insideBoth"] = data.CanTarget(new TargetWrapper(stage.Centre)), ["outside"] = data.CanTarget(new TargetWrapper(stage.Centre + stage.Away * 15f)),
                ["anotherCastersAbility"] = stage.Main.Descriptor.Abilities.GetAbility(stage.Dismiss) != null
            };

            // In turns: pointing nearer to the second centre ends that one, for one standard action.
            JoinTentacleFight(stage, true);
            foreach (object wait in TentacleTurn(stage.Combat, stage.Caster)) yield return wait;
            var act = new JObject { ["before"] = Budget(stage.Caster) };
            row["chosen"] = act;
            var command = new UnitUseAbility(data, new TargetWrapper(stage.Centre + stage.Away * 0.5f));
            act["provokes"] = data.ProvokeAttackOfOpportunity;
            stage.Caster.Commands.Run(command);
            yield return Until("the dismissal", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 30);
            yield return GameFrames(20);
            act["result"] = command.Result.ToString();
            act["after"] = Budget(stage.Caster);
            act["nearerFieldEnded"] = second.IsEnded || second.Destroyed;
            act["otherFieldLives"] = !first.IsEnded && !first.Destroyed && stage.Fields.Contains(first);
            act["terrainStatusesOnTheAlly"] = stage.Main.Buffs.Enumerable.Count(value => ReferenceEquals(value.Blueprint, stage.Terrain));
            act["control"] = TimeLeft(OnUnit(stage.Caster, stage.Control));
            Expect((bool)act["nearerFieldEnded"] && (bool)act["otherFieldLives"], "the dismissal did not end exactly the field it pointed at");
            Expect((bool)act["before"]["hasStandard"] && !(bool)act["after"]["hasStandard"] && !(bool)act["provokes"], "the dismissal did not cost one standard action, or provoked");
            Expect((int)act["terrainStatusesOnTheAlly"] == 1, "the other field's terrain did not stay alone");

            // Real time again: an order aimed at a field that ends before it acts must leave the other one alone.
            JoinTentacleFight(stage, false);
            foreach (object wait in CastTentacles(stage, west + stage.Away * 0.3f, 5)) yield return wait;
            AreaEffectEntityData twin = stage.Fields.Single(value => !ReferenceEquals(value, first));
            Ready(stage.Caster);
            var stale = new JObject();
            row["stale"] = stale;
            var late = new UnitUseAbility(new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss)), new TargetWrapper(west));
            stage.Caster.Commands.Run(late);
            yield return Running("the order to start", () => late.IsStarted || late.IsFinished, 15);
            // Two fields on practically one spot share the ground around it. Whichever this order was aimed at ends early.
            var aimedAt = (AreaEffectEntityData)Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl").GetMethod("DismissalAt", Any, null, new[] { typeof(UnitEntityData), typeof(Vector3) }, null)
                .Invoke(null, new object[] { stage.Caster, west });
            stale["sharingTheSpot"] = stage.Fields.Length;
            stale["aimedAt"] = ReferenceEquals(aimedAt, first) ? "the older" : ReferenceEquals(aimedAt, twin) ? "the newer" : "neither";
            AreaEffectEntityData spared = ReferenceEquals(aimedAt, first) ? twin : first;
            Expect(!late.IsActed && aimedAt != null, "the fixture needs the order aimed at one of the two fields and not yet carried out");
            aimedAt.ForceEnd();
            yield return Running("the stale dismissal", () => late.IsFinished, 30);
            yield return GameFrames(20);
            stale["result"] = late.Result.ToString();
            stale["standardCooldown"] = Math.Round(stage.Caster.CombatState.Cooldown.StandardAction, 2);
            stale["otherFieldLives"] = !spared.IsEnded && !spared.Destroyed && stage.Fields.Length == 1;
            Expect(late.Result != UnitCommand.ResultType.Success && (bool)stale["otherFieldLives"] && (double)stale["standardCooldown"] == 0, "a stale dismissal ended a field it was not aimed at, or cost an action");

            // The last field: everything the caster was given goes with it.
            Ready(stage.Caster);
            var end = new UnitUseAbility(new AbilityData(stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss)), new TargetWrapper(west));
            stage.Caster.Commands.Run(end);
            yield return Running("the last dismissal", () => end.IsFinished && (end.ExecutionProcess == null || end.ExecutionProcess.IsEnded), 30);
            yield return GameFrames(30);
            row["afterTheLast"] = new JObject
            {
                ["fields"] = stage.Fields.Length, ["control"] = OnUnit(stage.Caster, stage.Control) != null, ["ability"] = stage.Caster.Descriptor.Abilities.GetAbility(stage.Dismiss) != null,
                ["terrain"] = OnUnit(stage.Main, stage.Terrain) != null
            };
            Expect((int)row["afterTheLast"]["fields"] == 0 && !(bool)row["afterTheLast"]["control"] && !(bool)row["afterTheLast"]["ability"] && !(bool)row["afterTheLast"]["terrain"],
                "the last dismissal left something behind");
            Expect((int)row["controlStatuses"] == 1 && !(bool)row["controlBefore"] && (bool)row["canTarget"]["insideBoth"] && !(bool)row["canTarget"]["outside"] &&
                !(bool)row["canTarget"]["anotherCastersAbility"], "the dismissal control was offered wrongly");
        }
    }
}
