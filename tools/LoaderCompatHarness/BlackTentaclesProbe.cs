using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Records every shared die, check, grab, release and damage event, in order.
    /// It can also choose the native generator's seed just before a named roll, so the game's own dice path yields the
    /// natural the fixture wants. Manual scenes can opt out of repeated escape when the hold grants the switch.
    /// </summary>
    internal static partial class TentacleTrace
    {
        private const string Id = "kmg.loadercompat.blacktentacles";
        private const BindingFlags Own = BindingFlags.Static | BindingFlags.NonPublic;
        internal static readonly JArray Events = new JArray();
        internal static readonly Queue<int> FieldSeeds = new Queue<int>(), EscapeSeeds = new Queue<int>(), ConcentrationSeeds = new Queue<int>();
        /// <summary>The seed of every later field die once the queue is empty, for scenes that need a hold to last. Null leaves the dice to chance.</summary>
        internal static int? SteadyFieldSeed;
        /// <summary>The seed of the engine's own check when a squeeze falls into a cast. It is a different check, at another difficulty, and can lose the spell first.</summary>
        internal static int? DamageCheckSeed;
        /// <summary>Where the mouse is taken to point when the spell asks, whatever the real mouse of this machine does. Null leaves it alone.</summary>
        internal static Vector3? Aim;
        internal static readonly List<string> Messages = new List<string>();
        internal static Action<string, JObject> OnNewHold;
        internal static BlueprintBuff WatchedTerrain;
        private static HarmonyInstance harmony;
        private static readonly List<MethodInfo> Patched = new List<MethodInfo>();
        private static int defense;
        private static long predicted = -1, firstPredicted;

        /// <summary>Product methods that still carry this reader's hooks, read from the patcher itself.</summary>
        internal static int HooksLeft
        {
            get
            {
                HarmonyInstance reader = HarmonyInstance.Create(Id + ".reader");
                return Patched.Count(method => { Patches info = reader.GetPatchInfo(method); return info != null && info.Owners.Contains(Id); });
            }
        }

        /// <param name="stopAfter">A fault drill: throw after this many methods, leaving a partial installation.</param>
        internal static void Install(Type runtime, int stopAfter = int.MaxValue, bool strikes = false)
        {
            Events.Clear();
            FieldSeeds.Clear();
            SteadyFieldSeed = null;
            DamageCheckSeed = null;
            Aim = null;
            EscapeSeeds.Clear();
            ConcentrationSeeds.Clear();
            Messages.Clear();
            Patched.Clear();
            harmony = HarmonyInstance.Create(Id);
            Type world = runtime.GetNestedType("World", BindingFlags.NonPublic);
            Action<Type, string, string, string> patch = (type, method, before, after) =>
            {
                MethodInfo[] named = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(value => value.Name == method).ToArray();
                // The combat log has overloads; the reader wants the one this spell calls.
                MethodInfo target = named.Length > 1 ? named.Single(value => value.GetParameters().Length == 4 && value.GetParameters().All(one => one.ParameterType == typeof(string))) : named.FirstOrDefault();
                if (target == null) throw new MissingMethodException(type.FullName, method);
                if (Patched.Count >= stopAfter) throw new InvalidOperationException("deliberate setup fault after " + Patched.Count + " hooks");
                Patched.Add(target);
                harmony.Patch(target, before == null ? null : new HarmonyMethod(typeof(TentacleTrace).GetMethod(before, Own)),
                    after == null ? null : new HarmonyMethod(typeof(TentacleTrace).GetMethod(after, Own)));
            };
            predicted = -1;
            patch(world, "RollD20", "BeforeField", "AfterField");
            defenseInProgress = runtime.GetProperty("DefenseInProgress", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (defenseInProgress == null) throw new MissingMemberException(runtime.FullName, "DefenseInProgress");
            patch(runtime, "Defense", null, "AfterDefense");
            patch(typeof(Kingmaker.RuleSystem.Rules.RuleCalculateCMD), "OnTrigger", null, "AfterDefenseRule");
            patch(world, "Check", "BeforeCheck", "AfterCheck");
            patch(world, "Grab", null, "AfterGrab");
            patch(world, "Attach", "BeforeAttach", null);
            patch(world, "Tighten", null, "AfterTighten");
            patch(world, "Release", null, "AfterRelease");
            patch(world, "Damage", null, "AfterDamage");
            patch(runtime, "Struggle", "BeforeStruggle", "AfterStruggle");
            patch(world, "CasterTurn", null, "AfterCasterTurn");
            Type control = runtime.Assembly.GetType("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesControl", true);
            patch(control, "Concentrate", "BeforeConcentration", null);
            patch(control, "TryStruggle", "BeforeOwnStruggle", null);
            patch(typeof(Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage), "OnTrigger", null, "AfterDealt");
            patch(typeof(Kingmaker.RuleSystem.Rules.Abilities.RuleCheckConcentration), "OnTrigger", "BeforeAnyConcentration", "AfterConcentration");
            patch(runtime.Assembly.GetType("KingmakerGunslinger.Diagnostics.NativeCombatLog", true), "Publish", "BeforeMessage", null);
            patch(runtime.Assembly.GetType("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesPointer", true), "get_Chosen", "BeforeAim", null);
            patch(typeof(UnitUseAbility), "OnAction", "BeforeAct", "AfterAct");
            patch(typeof(Kingmaker.Controllers.Units.UnitActionController), "UpdateCooldowns", "BeforePay", "AfterPay");
            if (strikes)
            {
                patch(typeof(UnitAttack), "TryStartNextAttack", null, "AfterStartStrike");
                patch(typeof(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon), "OnTrigger", null, "AfterWeapon");
                patch(runtime.Assembly.GetType("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", true), "Skip", null, "AfterPistolSkip");
            }
        }

        // One watched creature's orders of one ability: what the engine does to them, step by step.
        internal static UnitEntityData WatchedUnit;
        internal static Action<string, UnitCommand> ObserveCommand;
        internal static BlueprintAbility WatchedAbility;
        internal static Func<int> WatchedGeneration;
        private static PropertyInfo defenseInProgress;
        private static string defenseAttacker;

        internal static void Command(string moment, UnitCommand command)
        {
            ObserveCommand?.Invoke(moment, command);
            var use = command as UnitUseAbility;
            if (WatchedUnit == null || use == null || !ReferenceEquals(command.Executor, WatchedUnit) || !ReferenceEquals(use.Spell.Blueprint, WatchedAbility)) return;
            JObject row = Add("command", null, command.Executor.UniqueId);
            row["moment"] = moment;
            row["order"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);
            row["ticks"] = Game.Instance.TimeController.GameTime.Ticks;
            row["started"] = command.IsStarted;
            row["acted"] = command.IsActed;
            row["finished"] = command.IsFinished;
            row["result"] = command.Result.ToString();
            row["holdGeneration"] = WatchedGeneration == null ? 0 : WatchedGeneration();
            row["standardCooldown"] = Math.Round(command.Executor.CombatState.Cooldown.StandardAction, 3);
            row["hasStandard"] = command.Executor.HasStandardAction();
        }
        private static void BeforeAct(UnitUseAbility __instance) { Command("acts", __instance); }
        private static void AfterAct(UnitUseAbility __instance) { Command("has acted", __instance); }
        private static void BeforePay(UnitCommand __0) { Command("before the price", __0); }
        private static void AfterPay(UnitCommand __0)
        {
            Command("paid", __0);
            if (ReferenceEquals(__0, Attack) && Attack != null) Strike("paid");
        }
        // The real initiator of the rule that asks for the creature's defense, not what a helper would name.
        private static void AfterDefenseRule(Kingmaker.RuleSystem.Rules.RuleCalculateCMD __instance)
        {
            if (ReferenceEquals(defenseInProgress.GetValue(null, null), __instance)) defenseAttacker = __instance.Initiator == null ? null : __instance.Initiator.UniqueId;
        }

        // The game writes its pointer position anew from the real mouse in every frame, so a value set once would not last.
        private static void BeforeAim()
        {
            if (Aim.HasValue) typeof(Kingmaker.Controllers.Clicks.PointerController).GetProperty("WorldPosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .GetSetMethod(true).Invoke(Game.Instance.DefaultPointerController, new object[] { Aim.Value });
        }

        internal static void Remove()
        {
            OnNewHold = null;
            GripChanged = null;
            WatchedTerrain = null;
            Attack = null;
            HasHold = null;
            WatchPistols = null;
            WatchedUnit = null;
            ObserveCommand = null;
            WatchedAbility = null;
            WatchedGeneration = null;
            if (harmony != null) harmony.UnpatchAll(Id);
            harmony = null;
        }

        private static JObject Add(string kind, object field, string unit)
        {
            TurnController turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            var row = new JObject
            {
                ["event"] = kind, ["gameSeconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 3), ["frame"] = Time.frameCount,
                ["turn"] = turn == null || turn.Unit == null ? null : turn.Unit.UniqueId, ["unit"] = unit
            };
            if (field != null)
            {
                row["field"] = (string)Read(field, "Id");
                row["round"] = (int)Read(field, "Round");
                row["die"] = (int)Read(field, "Die");
            }
            if (unit != null && field != null) Place(row, (string)Read(field, "Id"), unit);
            Events.Add(row);
            return row;
        }

        /// <summary>Where the creature stands against the field's edge, so every entry and departure can be explained.</summary>
        private static void Place(JObject row, string area, string id)
        {
            AreaEffectEntityData source = Game.Instance.State.AreaEffects[area];
            UnitEntityData subject = Game.Instance.State.Units.FirstOrDefault(value => value != null && value.UniqueId == id);
            if (subject == null || source == null || source.View == null) { row["place"] = "gone"; return; }
            Vector3 offset = subject.Position - source.View.transform.position;
            row["who"] = subject.Blueprint.name;
            row["edgeMeters"] = Math.Round(new Vector2(offset.x, offset.z).magnitude - source.Blueprint.Size.Meters - (subject.View == null ? 0 : subject.View.Corpulence), 3);
            row["rise"] = Math.Round(offset.y, 2);
            row["inGame"] = subject.IsInGame;
            row["canMove"] = subject.Descriptor.State.CanMove;
            row["blocked"] = LineOfSightGeometry.Instance.HasObstacle(source.View.transform.position, subject.Position);
        }

        internal static object Read(object instance, string name)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo property = instance.GetType().GetProperty(name, any);
            return property != null ? property.GetValue(instance, null) : instance.GetType().GetField(name, any).GetValue(instance);
        }

        /// <summary>One row per caster's turn: how far its start lay from the first and the last prediction made while waiting.</summary>
        private static void AfterCasterTurn(ref long __1, object __result)
        {
            string standing = __result.ToString();
            if (standing == "Waiting")
            {
                if (predicted < 0) firstPredicted = __1;
                predicted = __1;
                return;
            }
            if (standing == "Acting" && predicted >= 0)
            {
                long now = Game.Instance.TimeController.GameTime.Ticks;
                JObject row = Add("caster-turn", null, null);
                row["ticksAfterLastPrediction"] = now - predicted;
                row["ticksAfterFirstPrediction"] = now - firstPredicted;
            }
            predicted = -1;
        }
        private static void BeforeField()
        {
            if (FieldSeeds.Count > 0) UnityEngine.Random.InitState(FieldSeeds.Dequeue());
            else if (SteadyFieldSeed.HasValue) UnityEngine.Random.InitState(SteadyFieldSeed.Value);
        }
        private static void AfterField(int __result) { Add("field-die", null, null)["natural"] = __result; }
        private static void AfterDefense(int __result) { defense = __result; }
        private static void BeforeCheck() { defense = int.MinValue; defenseAttacker = null; }
        private static void AfterCheck(object __0, string __1, int __2, bool __3, bool __result)
        {
            JObject row = Add("check", __0, __1);
            row["dieUsed"] = __2;
            row["maintaining"] = __3;
            if (defense != int.MinValue) { row["cmd"] = defense; row["attacker"] = defenseAttacker; }
            row["success"] = __result;
        }
        private static void BeforeAttach(BlueprintBuff __0, UnitEntityData __1)
        {
            if (ReferenceEquals(__0, WatchedTerrain)) Add("terrain-attempt", null, __1.UniqueId);
        }
        private static void AfterGrab(object __0, string __1, int __2, bool __result)
        {
            JObject row = Add("grab", __0, __1);
            row["generation"] = __2;
            row["applied"] = __result;
            if (__result && OnNewHold != null) OnNewHold(__1, row);
            if (Attack != null && __1 == Attack.Executor.UniqueId) MarkStrike(row);
            GripChanged?.Invoke();
        }
        private static void AfterTighten(object __0, string __1) { Add("tighten", __0, __1); }
        private static void AfterRelease(object __0, string __1, object __2) { Add("release", __0, __1)["reason"] = __2.ToString(); GripChanged?.Invoke(); }
        private static void AfterDamage(object __0, string __1)
        {
            JObject row = Add("damage", __0, __1);
            UnitEntityData victim = Game.Instance.State.Units.FirstOrDefault(value => value != null && value.UniqueId == __1);
            if (victim != null) row["hitPointsAfter"] = victim.HPLeft;
        }
        private static void BeforeConcentration() { if (ConcentrationSeeds.Count > 0) UnityEngine.Random.InitState(ConcentrationSeeds.Dequeue()); }
        private static void BeforeAnyConcentration(Kingmaker.RuleSystem.Rules.Abilities.RuleCheckConcentration __instance)
        {
            if (__instance.Damage != null && DamageCheckSeed.HasValue) UnityEngine.Random.InitState(DamageCheckSeed.Value);
        }
        private static void AfterConcentration(Kingmaker.RuleSystem.Rules.Abilities.RuleCheckConcentration __instance)
        {
            JObject row = Add("concentration", null, __instance.Initiator.UniqueId);
            row["spell"] = __instance.Spell.Blueprint.name;
            row["DC"] = __instance.DC;
            row["bonus"] = __instance.Concentration;
            row["roll"] = __instance.ResultRoll - __instance.Concentration;
            row["Success"] = __instance.Success;
        }
        private static void BeforeOwnStruggle(UnitEntityData __0) { Add("struggle-without-a-click", null, __0.UniqueId)["hasStandard"] = __0.HasStandardAction(); }
        private static void AfterDealt(Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage __instance)
        {
            if (__instance.SourceArea == null || __instance.SourceArea.name.IndexOf("BlackTentacles", StringComparison.Ordinal) < 0) return;
            JObject row = Add("dealt", null, __instance.Target.UniqueId);
            row["attacker"] = __instance.Initiator.UniqueId;
            row["damage"] = __instance.Damage;
        }
        private static void BeforeMessage(string __2) { Messages.Add(__2); }
        private static void BeforeStruggle() { if (EscapeSeeds.Count > 0) UnityEngine.Random.InitState(EscapeSeeds.Dequeue()); }
        private static void AfterStruggle(UnitEntityData __0, object __result)
        {
            JObject row = Add("break-free", null, __0.UniqueId);
            row["resolved"] = __result != null;
            if (__result == null) return;
            foreach (string name in new[] { "ManeuverBonus", "MobilityBonus", "Defense", "Natural", "Total", "Generation" }) row[name] = (int)Read(__result, name);
            row["Method"] = Read(__result, "Method").ToString();
            row["Success"] = (bool)Read(__result, "Success");
            row["Automatic"] = (bool)Read(__result, "Automatic");
        }
    }

    /// <summary>The finished frame with the interface, once per engine frame, as numbered JPEGs (30 per game second).</summary>
    internal sealed class ScreenRecorder : MonoBehaviour
    {
        private string directory;
        private Texture2D pixels;
        private MethodInfo encode;
        private int priorCapture;
        internal int Frames { get; private set; }
        internal static int Live { get; private set; }
        private bool ended;
        internal readonly JArray Marks = new JArray();
        private CameraRig rig;
        private Vector3 focus;

        /// <summary>Keeps the game camera on one spot; turn starts and unit selection would move it.</summary>
        private void Update()
        {
            if (rig != null) rig.ScrollToImmediately(focus);
            // The fixture's save has seen none of the game's tutorials; their windows would cover the film.
            if (Time.frameCount % 5 == 0) foreach (var hint in FindObjectsOfType<Kingmaker.UI.Tooltip.TutorialWindow>()) hint.gameObject.SetActive(false);
        }

        internal static ScreenRecorder Begin(string directory, CameraRig rig, Vector3 focus)
        {
            Directory.CreateDirectory(directory);
            var recorder = new GameObject("KmgTentacleScreenRecorder").AddComponent<ScreenRecorder>();
            recorder.directory = directory;
            recorder.rig = rig;
            recorder.focus = focus;
            recorder.encode = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true)
                .GetMethod("EncodeToJPG", new[] { typeof(Texture2D), typeof(int) });
            recorder.priorCapture = Time.captureFramerate;
            Time.captureFramerate = 30;
            Live++;
            recorder.StartCoroutine(recorder.Record());
            return recorder;
        }

        internal void Mark(string what) { Marks.Add(new JObject { ["frame"] = Frames, ["what"] = what }); }

        private IEnumerator Record()
        {
            var wait = new WaitForEndOfFrame();
            while (true)
            {
                yield return wait;
                if (pixels == null || pixels.width != Screen.width || pixels.height != Screen.height)
                {
                    if (pixels != null) Destroy(pixels);
                    pixels = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false, false);
                }
                pixels.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                pixels.Apply(false);
                File.WriteAllBytes(Path.Combine(directory, "frame-" + Frames.ToString("0000") + ".jpg"),
                    (byte[])encode.Invoke(null, new object[] { pixels, 88 }));
                Frames++;
            }
        }

        internal void End()
        {
            if (ended) return;
            ended = true;
            Live--;
            StopAllCoroutines();
            Time.captureFramerate = priorCapture;
            if (pixels != null) Destroy(pixels);
            Destroy(gameObject);
        }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        private const string TentacleRuntime = "KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesRuntime";
        private const string TentacleViews = "KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesView";
        /// <summary>Everything the Black Tentacles script has taken; the harness's own release path gives it back.</summary>
        private readonly OwnedResources tentacles = new OwnedResources();
        /// <summary>The fixture as the first script of this launch found it, for the residue step.</summary>
        private static JObject tentacleIntake;
        private static Dictionary<string, bool> tentacleBrains;
        /// <summary>What the last drill had really taken when it reached its deliberate end; null if it never got there.</summary>
        private static JObject tentacleReached;
        /// <summary>The main character's health as the cleanup found it, before restoring anything.</summary>
        private static JObject tentacleInjury;

        private static JObject DrillState(string drill, ScreenRecorder film)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            return new JObject
            {
                ["drill"] = drill, ["recordersLive"] = ScreenRecorder.Live, ["framesWritten"] = film == null ? 0 : film.Frames, ["captureFramerate"] = Time.captureFramerate,
                ["hooks"] = TentacleTrace.HooksLeft, ["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(), ["mainDamage"] = main.Damage, ["mainHitPointsLeft"] = main.HPLeft
            };
        }

        private static Dictionary<string, bool> BrainStates()
        {
            return Game.Instance.State.Units.Where(unit => unit != null).GroupBy(unit => unit.UniqueId).ToDictionary(group => group.Key, group => group.First().IsBrainActive);
        }

        private static JObject TentacleFixtureState()
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            return new JObject
            {
                ["turnBased"] = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue, ["cameraScrolls"] = SettingsRoot.Instance.CameraScrollToCurrentUnit.CurrentValue,
                ["captureFramerate"] = Time.captureFramerate,
                ["mainHitPointCapacity"] = main.Stats.HitPoints.BaseValue, ["mainDamage"] = main.Damage, ["mainHitPointsLeft"] = main.HPLeft, ["mainX"] = Math.Round(main.Position.x, 2), ["mainZ"] = Math.Round(main.Position.z, 2)
            };
        }

        /// <summary>
        /// Runs after an interrupted script, in the same launch: nothing of it may be left. Reads the patcher, the recorder,
        /// the settings, the brains, the main character, the field and its buffs.
        /// </summary>
        private IEnumerator<object> BlackTentaclesResidue()
        {
            Type runtime = Product(TentacleRuntime);
            object set = runtime.GetProperty("Blueprints", Any).GetValue(null, null);
            // An ended area leaves the game on its next live tick.
            yield return Until("the ended field to leave the game", () => ((AreaEffectEntityData[])runtime.GetMethod("ActiveAreas", Any).Invoke(null, null)).Length == 0, 15);
            yield return GameFrames(60);
            // Its tentacles then sink for a second and a half, however many frames that takes. One that stays is a finding below.
            float sinking = Time.realtimeSinceStartup;
            yield return Until("the tentacles to sink", () => (int)ProductStatic(TentacleViews, "OpenCount") == 0 || Time.realtimeSinceStartup > sinking + 5f, 10);
            var held = (BlueprintBuff)Member(set, "Held");
            var terrain = (BlueprintBuff)Member(set, "Terrain");
            var row = new JObject
            {
                ["intake"] = tentacleIntake, ["now"] = TentacleFixtureState(), ["hooksLeft"] = TentacleTrace.HooksLeft, ["recordersLive"] = ScreenRecorder.Live,
                ["fields"] = ((AreaEffectEntityData[])runtime.GetMethod("ActiveAreas", Any).Invoke(null, null)).Length, ["openViews"] = (int)ProductStatic(TentacleViews, "OpenCount"),
                ["unitsStillAffected"] = Game.Instance.State.Units.Count(unit => unit != null && (OnUnit(unit, held) != null || OnUnit(unit, terrain) != null)),
                ["inTurnBasedCombat"] = CombatController.IsInTurnBasedCombat()
            };
            // By identity: the prologue's own script also removes bystanders from the area while the fixture runs.
            Dictionary<string, bool> brains = BrainStates();
            string[] changed = (tentacleBrains ?? new Dictionary<string, bool>()).Where(pair => brains.ContainsKey(pair.Key) && brains[pair.Key] != pair.Value).Select(pair => pair.Key).ToArray();
            row["brainsChanged"] = changed.Length;
            row["unitsThatLeftTheArea"] = (tentacleBrains ?? new Dictionary<string, bool>()).Count(pair => !brains.ContainsKey(pair.Key));
            row["actorsLeft"] = Game.Instance.State.Units.Count(unit => unit != null && unit.Descriptor != null && (unit.Descriptor.CustomName == "Wizard" || unit.Descriptor.CustomName == "Sturdy foe"));
            row["recorderObjects"] = UnityEngine.Object.FindObjectsOfType<ScreenRecorder>().Length;
            row["drillReached"] = tentacleReached;
            row["mainBeforeCleanup"] = tentacleInjury;
            Record["blackTentaclesResidue"] = row;
            string drill = Id("drill"), stage;
            if (!ids.TryGetValue("stage", out stage)) stage = "reached";
            List<string> verdict = ResidueVerdict(row, drill, stage);
            row["findings"] = new JArray(verdict.ToArray());
            foreach (string finding in verdict) Expect(false, finding);
            if (verdict.Count > 0) yield break;

            // The comparison itself must notice an injury behind an unchanged capacity.
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            int damage = main.Damage;
            main.Damage = damage + 1;
            JObject injured = TentacleFixtureState();
            main.Damage = damage;
            row["injuryControl"] = injured;
            Expect((int)injured["mainHitPointCapacity"] == (int)tentacleIntake["mainHitPointCapacity"], "the injury control changed the capacity");
            // This clean observation with one value changed must fail, whatever this launch expects of the drill's stage.
            var controls = new JObject();
            Action<string, Action<JObject>> control = (name, change) =>
            {
                var copy = (JObject)row.DeepClone();
                change(copy);
                List<string> found = ResidueVerdict(copy, drill, stage);
                controls[name] = new JArray(found.ToArray());
                Expect(found.Count == 1, "the " + name + " control gave " + found.Count + " findings instead of one");
            };
            control("injury", copy => copy["now"] = injured);
            control("brain", copy => copy["brainsChanged"] = 1);
            control("actor", copy => copy["actorsLeft"] = 1);
            control("hook", copy => copy["hooksLeft"] = 1);
            control("recorder", copy => copy["recordersLive"] = 1);
            control("field", copy => copy["fields"] = 1);
            control("fight", copy => copy["inTurnBasedCombat"] = true);
            if (stage == "reached") control("stage", copy => copy["drillReached"] = null);
            row["controls"] = controls;
        }

        /// <summary>
        /// Everything wrong with one observation after a drill. Where the drill stopped ("reached" its deliberate end, or was
        /// "refused" because it ended too early) is one finding of its own; it never hides or excuses a leftover.
        /// </summary>
        private static List<string> ResidueVerdict(JObject row, string drill, string stage)
        {
            var found = new List<string>();
            Action<bool, string> need = (fine, problem) => { if (!fine) found.Add(problem); };
            Func<string, JObject> part = name => row[name] as JObject;
            JObject intake = part("intake"), reached = part("drillReached"), injury = part("mainBeforeCleanup");
            if (intake == null) { found.Add("no script ran before the residue step"); return found; }
            bool atEnd = reached != null && (string)reached["drill"] == drill && (drill == "setup" ? (int)reached["hooks"] == 3 :
                (int)reached["recordersLive"] == 1 && (int)reached["framesWritten"] > 0 && (int)reached["captureFramerate"] == 30 &&
                (int)reached["hooks"] > 0 && (bool)reached["turnBasedCombat"] && injury != null && (int)injury["mainDamage"] > (int)intake["mainDamage"]);
            if (stage == "refused") need(reached == null, "the " + drill + " drill reached its deliberate end, but this launch ends it earlier");
            else need(atEnd, "the " + drill + " drill never reached its deliberate end with everything it should hold");
            need(JToken.DeepEquals(intake, row["now"]), "the fixture was not restored: " + intake + " became " + row["now"]);
            need((int)row["brainsChanged"] == 0, row["brainsChanged"] + " creatures kept a changed brain");
            need((int)row["actorsLeft"] == 0, "a spawned actor is still in the area");
            need((int)row["hooksLeft"] == 0, "trace hooks are still installed");
            need((int)row["recordersLive"] == 0 && (int)row["recorderObjects"] == 0, "a recorder is still live");
            need((int)row["fields"] == 0 && (int)row["openViews"] == 0 && (int)row["unitsStillAffected"] == 0, "the interrupted field left something behind");
            need(!(bool)row["inTurnBasedCombat"], "the interrupted fight is still running");
            return found;
        }

        /// <summary>
        /// Phase 1 proof, one turn-based fight: a level-7 wizard casts the spell from a prepared slot over the party's main
        /// character and a sturdier hostile. One die, two outcomes; then a failed and a successful Break Free through the
        /// action-bar slot's own click handler, a maintained round between them, a step inside the field after the release,
        /// and the field's natural end in real time. Fixture only: high hit points, chosen seeds, silenced bystanders.
        /// </summary>
        private IEnumerator<object> BlackTentaclesFirstProof()
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            if (tentacleIntake == null)
            {
                tentacleIntake = TentacleFixtureState();
                tentacleBrains = BrainStates();
            }
            // Fault drills for the cleanup check: "recording", "predicate" or "setup"; absent in the ordinary run.
            // "mode-end" replaces everything after the cast with the end of turn-based mode just before the deadline.
            string drill;
            ids.TryGetValue("drill", out drill);
            tentacleReached = null;
            tentacleInjury = null;
            Type runtime = Product(TentacleRuntime);
            object set = runtime.GetProperty("Blueprints", Any).GetValue(null, null);
            Expect(set != null, "Black Tentacles is not registered");
            if (set == null) yield break;
            var spell = (BlueprintAbility)Member(set, "Spell");
            var breakFree = (BlueprintAbility)Member(set, "BreakFree");
            var held = (BlueprintBuff)Member(set, "Held");
            var terrain = (BlueprintBuff)Member(set, "Terrain");
            Record["nativeFreedomOfMovement"] = new JArray(ResourcesLibrary.GetBlueprints<BlueprintBuff>()
                .Where(value => value != null && value.name.IndexOf("FreedomOfMovement", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(value => (object)(value.AssetGuid + " " + value.name + ": " + string.Join(", ", value.ComponentsArray.Select(Component).ToArray()))).ToArray());

            CombatController combat = game.TurnBasedCombatController;
            var settings = SettingsRoot.Instance;
            bool wasTurnBased = settings.EnableTurnBasedMode.CurrentValue, wasScrolling = settings.CameraScrollToCurrentUnit.CurrentValue;
            UnitEntityData main = game.Player.MainCharacter.Value;
            Vector3 mainBefore = main.Position;
            int hitPointsBefore = main.Stats.HitPoints.BaseValue, damageBefore = main.Damage;
            CameraRig rig = game.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            ScreenRecorder film = null;
            UnitEntityData caster = null, hostile = null;
            // Each entry is owned before it is taken. The harness releases them however this script ends.
            tentacles.Own("camera", () => rig.ScrollToImmediately(cameraBefore));
            tentacles.Own("main character", () =>
            {
                main.Commands.InterruptAll(true);
                main.Position = mainBefore;
                tentacleInjury = new JObject { ["capacity"] = main.Stats.HitPoints.BaseValue, ["mainDamage"] = main.Damage, ["hitPointsLeft"] = main.HPLeft };
                main.Stats.HitPoints.BaseValue = hitPointsBefore;
                main.Damage = damageBefore;
                if (main.Stats.HitPoints.BaseValue != hitPointsBefore || main.Damage != damageBefore)
                    throw new InvalidOperationException("the main character's health did not return: capacity " + main.Stats.HitPoints.BaseValue + ", damage " + main.Damage);
            });
            UnitEntityData[] brains = game.State.Units.Where(unit => unit != null && unit.IsBrainActive).ToArray();
            tentacles.Own("silenced brains", () => { foreach (UnitEntityData unit in brains) unit.IsBrainActive = true; });
            tentacles.Own("turn-based mode and camera scrolling", () =>
            {
                settings.EnableTurnBasedMode.CurrentValue = wasTurnBased;
                settings.CameraScrollToCurrentUnit.CurrentValue = wasScrolling;
                combat.Activate();
                if (settings.EnableTurnBasedMode.CurrentValue != wasTurnBased) throw new InvalidOperationException("the turn-based setting did not return");
            });
            // Disposing a unit that has entered the area leaves it in the engine's lists, and the next fight's turn order
            // then stalls on it. These two go the engine's own way.
            tentacles.Own("spawned actors", () =>
            {
                foreach (UnitEntityData unit in new[] { caster, hostile })
                {
                    if (unit == null || !spawned.Remove(unit)) continue;
                    observer.Units.Remove(unit);
                    RemoveWitness(unit);
                }
            });
            tentacles.Own("combat", () =>
            {
                foreach (UnitEntityData unit in new[] { caster, hostile, main }) if (unit != null) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
            });
            tentacles.Own("fields", () =>
            {
                foreach (AreaEffectEntityData area in (AreaEffectEntityData[])runtime.GetMethod("ActiveAreas", Any).Invoke(null, null)) area.ForceEnd();
                runtime.GetMethod("Tick", Any).Invoke(null, null); // the product's own ending: every hold and terrain goes
            });
            tentacles.Own("trace hooks", () =>
            {
                TentacleTrace.Remove();
                if (TentacleTrace.HooksLeft != 0) throw new InvalidOperationException(TentacleTrace.HooksLeft + " trace hooks are still installed");
            });
            tentacles.Own("recorder", () =>
            {
                if (film != null) film.End();
                if (ScreenRecorder.Live != 0) throw new InvalidOperationException("a recorder is still live");
            });
            try { TentacleTrace.Install(runtime, drill == "setup" ? 3 : int.MaxValue); }
            catch { tentacleReached = DrillState(drill, null); throw; }
            Record["trace"] = TentacleTrace.Events;
            SilenceOthers();
            {
                JObject place = TentacleGround(main.Position, out Vector3 centre, out Vector3 away);
                Record["ground"] = place;
                main.Position = centre + Quaternion.Euler(0, 100, 0) * away * 1.6f;
                main.Stats.HitPoints.BaseValue = 300;
                caster = SpawnFriendly("TentacleWizard", centre + away * 7.6f);
                hostile = SpawnHostile(main, centre - away * 2.4f);
                hostile.Stats.HitPoints.BaseValue = 300;
                hostile.Stats.AdditionalCMD.BaseValue += 30;
                hostile.IsBrainActive = false;
                caster.Descriptor.CustomName = "Wizard";
                hostile.Descriptor.CustomName = "Sturdy foe";
                Dress(caster, true);
                Dress(hostile, false);
                // The turn-based tutorial counts as read in this disposable copy; any open hint is closed.
                BlueprintRoot.Instance.UITutorials.TBMStarted.Lock?.Unlock();
                foreach (var hint in UnityEngine.Object.FindObjectsOfType<Kingmaker.UI.Tooltip.TutorialWindow>()) if (hint.isActiveAndEnabled) hint.CloseWindow();
                yield return Until("the spawned units to enter the area", () => caster.IsInState && hostile.IsInState, 20);

                caster.Descriptor.Stats.Intelligence.BaseValue = 20;
                var wizard = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e");
                Level(caster, wizard, null, 7);
                Spellbook book = caster.Descriptor.DemandSpellbook(wizard);
                int raised = 0;
                while (book.CasterLevel < 7 && raised++ < 7) book.AddCasterLevel();
                book.AddKnown(4, spell, true);
                book.Rest(); // sizes the prepared slots for the level
                bool memorized = book.Memorize(new AbilityData(spell, book));
                book.Rest();
                Record["spellbook"] = new JObject
                {
                    ["casterLevel"] = book.CasterLevel, ["levelsAddedByFixture"] = raised, ["perDay"] = book.GetSpellsPerDay(4), ["memorized"] = memorized,
                    ["knownLevel"] = book.GetSpellLevel(spell), ["intelligence"] = caster.Stats.Intelligence.ModifiedValue, ["blueprint"] = book.Blueprint.name,
                    ["prepared"] = new JArray(book.GetMemorizedSpells(4).Select(value => (object)((value.Spell == null ? "empty" : value.Spell.Blueprint.name) + ":" + value.Available)).ToArray())
                };
                SpellSlot slot = book.GetMemorizedSpells(4).FirstOrDefault(value => value.Spell != null && ReferenceEquals(value.Spell.Blueprint, spell));
                Expect(slot != null && slot.Available, "the wizard has no prepared Black Tentacles");
                if (slot == null) yield break;

                settings.CameraScrollToCurrentUnit.CurrentValue = false;
                settings.EnableTurnBasedMode.CurrentValue = false;
                combat.Activate();
                foreach (UnitEntityData unit in new[] { caster, hostile, main }) unit.JoinCombat();
                foreach (UnitEntityData unit in new[] { caster, main })
                {
                    if (!unit.Memory.Contains(hostile)) unit.Memory.Add(hostile);
                    if (!hostile.Memory.Contains(unit)) hostile.Memory.Add(unit);
                }
                game.Player.UpdateIsInCombat();
                settings.EnableTurnBasedMode.CurrentValue = true;
                combat.Activate();
                foreach (var hint in Resources.FindObjectsOfTypeAll<Kingmaker.UI.Tooltip.TutorialWindow>()) hint.gameObject.SetActive(false);
                rig.ScrollToImmediately(centre);
                Record["ids"] = new JObject { ["caster"] = caster.UniqueId, ["ally"] = main.UniqueId, ["hostile"] = hostile.UniqueId };
                Record["screen"] = Screen.width + "x" + Screen.height;

                foreach (object wait in TentacleTurn(combat, caster)) yield return wait;
                film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage"), rig, centre);
                Record["filmMarks"] = film.Marks;
                var cast = new JObject { ["before"] = Budget(caster), ["slotAvailable"] = slot.Available, ["casterLevel"] = book.CasterLevel };
                Record["cast"] = cast;
                TentacleTrace.FieldSeeds.Enqueue(Seed(10));
                film.Mark("the wizard begins casting");
                var casting = new UnitUseAbility(slot.Spell, new TargetWrapper(centre));
                caster.Commands.Run(casting);
                yield return Until("the cast", () => casting.IsFinished && (casting.ExecutionProcess == null || casting.ExecutionProcess.IsEnded), 40);
                film.Mark("the cast resolves");
                if (drill == "recording" || drill == "predicate")
                {
                    yield return GameFrames(30);
                    tentacleReached = DrillState(drill, film);
                }
                if (drill == "recording") yield return Until("the deliberate interruption while recording", () => false, 10000);
                if (drill == "predicate") yield return Until("the deliberate fault in a pending condition", () => { throw new InvalidOperationException("deliberate pending fault"); }, 10000);
                yield return GameFrames(60);
                cast["result"] = casting.Result.ToString();
                cast["after"] = Budget(caster);
                cast["slotAvailableAfter"] = slot.Available;
                cast["areas"] = Areas(runtime);
                cast["ally"] = Victim(main, held, terrain, breakFree);
                cast["hostile"] = Victim(hostile, held, terrain, breakFree);
                Expect((string)cast["result"] == "Success" && !slot.Available, "the cast did not complete and spend its slot");
                Expect(TraceCount("field-die", null) == 1, "the cast rolled " + TraceCount("field-die", null) + " dice");
                Expect(TraceCount("check", main) == 1 && TraceCount("check", hostile) == 1, "each creature needs exactly one check");
                Expect((bool)cast["ally"]["held"] && !(bool)cast["hostile"]["held"], "the shared 10 should hold the ally and miss the hostile");
                Expect(TraceCount("damage", main) == 1 && TraceCount("damage", hostile) == 0, "only the caught creature takes one damage event");

                if (drill == "mode-end")
                {
                    film.End();
                    film = null;
                    foreach (object wait in TentacleModeEnd(runtime, combat, caster)) yield return wait;
                    yield break;
                }

                foreach (bool succeed in new[] { false, true })
                {
                    string label = succeed ? "escape" : "failedEscape";
                    var row = new JObject();
                    Record[label] = row;
                    foreach (object wait in TentacleTurn(combat, main)) yield return wait;
                    rig.ScrollToImmediately(centre);
                    Ability granted = main.Descriptor.Abilities.GetAbility(breakFree);
                    row["granted"] = granted != null;
                    Expect(granted != null, label + ": Break Free was not granted");
                    if (granted == null) yield break;
                    row["nativeSlotIndex"] = Enumerable.Range(0, 40).Where(i => (main.UISettings.GetSlot(i, main) as MechanicActionBarSlotAbility)?.Ability?.Blueprint == breakFree)
                        .Select(i => (int?)i).FirstOrDefault();
                    film.Mark(succeed ? "the ally's turn: Break Free again" : "the ally's turn: Break Free");
                    yield return GameFrames(25);
                    row["before"] = Budget(main);
                    int hits = main.HPLeft, struggles = TraceCount("break-free", main);
                    TentacleTrace.EscapeSeeds.Enqueue(Seed(succeed ? 20 : 2));
                    // The action-bar slot's own click handler issues the command.
                    new MechanicActionBarSlotAbility { Unit = main, Ability = new AbilityData(granted) }.OnClick();
                    UnitUseAbility attempt = main.Commands.Standard as UnitUseAbility;
                    row["commandIssued"] = attempt != null && ReferenceEquals(attempt.Spell.Blueprint, breakFree);
                    Expect((bool)row["commandIssued"], label + ": the slot's click issued no Break Free command");
                    if (attempt == null) yield break;
                    yield return Until(label, () => attempt.IsFinished && (attempt.ExecutionProcess == null || attempt.ExecutionProcess.IsEnded), 30);
                    yield return GameFrames(35);
                    row["result"] = attempt.Result.ToString();
                    row["after"] = Budget(main);
                    row["victim"] = Victim(main, held, terrain, breakFree);
                    row["hitPointsLost"] = hits - main.HPLeft;
                    Expect(TraceCount("break-free", main) == struggles + 1, label + ": not exactly one attempt was resolved");
                    Expect((bool)row["before"]["hasStandard"] && !(bool)row["after"]["hasStandard"], label + ": the attempt did not cost the standard action");
                    Expect((bool)row["victim"]["held"] == !succeed, label + ": the hold is wrong afterwards");
                    if (!succeed)
                    {
                        // The next caster turn: one fresh die, maintained at +5.
                        TentacleTrace.FieldSeeds.Enqueue(Seed(10));
                        int dice = TraceCount("field-die", null), damaged = TraceCount("damage", main), tightened = TraceCount("tighten", main);
                        film.Mark("the next round begins");
                        EndTurn(combat);
                        foreach (object wait in TentacleTurn(combat, caster)) yield return wait;
                        rig.ScrollToImmediately(centre);
                        film.Mark("the tentacles tighten");
                        yield return GameFrames(45);
                        var pulse = new JObject { ["dice"] = TraceCount("field-die", null) - dice, ["damageEvents"] = TraceCount("damage", main) - damaged,
                            ["ally"] = Victim(main, held, terrain, breakFree) };
                        Record["maintained"] = pulse;
                        Expect((int)pulse["dice"] == 1 && (int)pulse["damageEvents"] == 1 && (bool)pulse["ally"]["held"], "the next round should tighten once");
                        Expect(TraceCount("tighten", main) == tightened + 1, "the hold was not maintained as a hold");
                        continue;
                    }

                    // Free again: the movement that is left still works inside the field, at no new attack.
                    int checks = TraceCount("check", main);
                    Vector3 start = main.Position;
                    film.Mark("free: a step inside the field");
                    var step = new UnitMoveTo(start + (centre - start).normalized * 1.1f, 0.1f);
                    main.Commands.Run(step);
                    yield return Until("the step", () => step.IsFinished, 15);
                    yield return GameFrames(30);
                    row["stepMeters"] = Math.Round(Vector3.Distance(start, main.Position), 3);
                    row["afterStep"] = Budget(main);
                    Expect((double)row["stepMeters"] > 0.5, "the escaped creature could not use its remaining movement");
                    Expect(TraceCount("check", main) == checks, "staying inside after the escape drew a new attack");
                }

                // Natural end, in real time after the fight.
                film.Mark("the fight ends; the field continues");
                yield return GameFrames(45);
                film.End();
                film = null;
                foreach (UnitEntityData unit in new[] { caster, hostile, main }) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                settings.EnableTurnBasedMode.CurrentValue = false;
                combat.Activate();
                AreaEffectEntityData[] fields = ((AreaEffectEntityData[])runtime.GetMethod("ActiveAreas", Any).Invoke(null, null));
                Expect(fields.Length == 1, "expected one live field before its end, found " + fields.Length);
                if (fields.Length != 1) yield break;
                object field = runtime.GetMethod("FieldOf", Any).Invoke(null, new object[] { fields[0] });
                double deadline = TimeSpan.FromTicks((long)TentacleTrace.Read(field, "Deadline")).TotalSeconds;
                yield return Until("the last second of the field", () => Now() >= deadline - 1.2, 90);
                film = ScreenRecorder.Begin(Path.Combine(evidenceDirectory, "footage-end"), rig, centre);
                yield return Until("the field's end", () => fields[0].Destroyed || !fields[0].IsInState, 20);
                double ended = Now();
                yield return GameFrames(60);
                Record["ending"] = new JObject
                {
                    ["deadline"] = Math.Round(deadline, 3), ["gone"] = Math.Round(ended, 3), ["openViews"] = (int)ProductStatic(TentacleViews, "OpenCount"),
                    ["ally"] = Victim(main, held, terrain, breakFree), ["hostile"] = Victim(hostile, held, terrain, breakFree),
                    ["activeAreas"] = Areas(runtime)
                };
                Expect(Math.Abs(ended - deadline) < 0.3, "the field ended at " + ended + ", not at " + deadline);
                Expect(!(bool)Record["ending"]["ally"]["terrain"] && !(bool)Record["ending"]["ally"]["held"] && !(bool)Record["ending"]["ally"]["breakFree"],
                    "the ended field left something on the ally");
                Expect((int)Record["ending"]["openViews"] == 0, "the ended field's view is still open");
            }
        }

        /// <summary>
        /// The seventh round is waiting for a caster's turn due 10 ms before the field's deadline when the player switches
        /// turn-based mode off. Real time carries the field through its middle rounds. Fixture only: the caster's cooldown is
        /// set so that the awaited turn falls there; the engine itself stops the clock at it.
        /// </summary>
        private IEnumerable<object> TentacleModeEnd(Type runtime, CombatController combat, UnitEntityData caster)
        {
            Game game = Game.Instance;
            var mode = SettingsRoot.Instance.EnableTurnBasedMode;
            var row = new JObject();
            Record["modeEnd"] = row;
            AreaEffectEntityData[] fields = (AreaEffectEntityData[])runtime.GetMethod("ActiveAreas", Any).Invoke(null, null);
            Expect(fields.Length == 1, "expected one live field, found " + fields.Length);
            if (fields.Length != 1) yield break;
            object field = runtime.GetMethod("FieldOf", Any).Invoke(null, new object[] { fields[0] });
            long deadline = (long)TentacleTrace.Read(field, "Deadline"), due = deadline - TimeSpan.FromMilliseconds(10).Ticks;
            Func<long> clock = () => game.TimeController.GameTime.Ticks;
            Func<long, double> before = time => (deadline - time) / 10000.0;
            mode.CurrentValue = false;
            combat.Activate();
            yield return Until("the sixth round in real time", () => { game.IsPaused = false; return (int)TentacleTrace.Read(field, "Round") == 5; }, 90);
            mode.CurrentValue = true;
            combat.Activate();
            row["turnBasedAgain"] = CombatController.IsInTurnBasedCombat();
            row["turnBasedAgainMsBeforeDeadline"] = before(clock());
            yield return Until("the awaited turn's own moment", () =>
            {
                TurnController turn = combat.CurrentTurn;
                if (clock() >= due) return true;
                if (turn != null)
                {
                    bool usable = turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting;
                    if (usable && !combat.WaitingForUI.Value) turn.ForceToEnd(true);
                    if (ReferenceEquals(turn.Unit, caster)) return false;
                }
                caster.CombatState.Cooldown.Initiative = 0f;
                caster.CombatState.Cooldown.MoveAction = 0f;
                caster.CombatState.Cooldown.StandardAction = (float)TimeSpan.FromTicks(due - clock()).TotalSeconds;
                return false;
            }, 90);
            row["switchedOffMsBeforeDeadline"] = before(clock());
            row["roundThen"] = (int)TentacleTrace.Read(field, "Round");
            row["withheldThen"] = (bool)TentacleTrace.Read(field, "Withheld");
            row["casterTurnHadBegun"] = combat.CurrentTurn != null && ReferenceEquals(combat.CurrentTurn.Unit, caster);
            row["diceThen"] = TraceCount("field-die", null);
            int seen = TentacleTrace.Events.Count;
            long atSwitch = clock();
            mode.CurrentValue = false;
            combat.Activate();
            row["pausedByTheEngine"] = game.IsPaused;
            long firstStep = 0;
            yield return Until("the field's end", () =>
            {
                game.IsPaused = false;
                if (firstStep == 0 && clock() != atSwitch) firstStep = clock();
                return fields[0].Destroyed || !fields[0].IsInState;
            }, 30);
            yield return GameFrames(30);
            row["firstClockStepMsBeforeDeadline"] = before(firstStep);
            row["dice"] = TraceCount("field-die", null);
            JToken[] after = TentacleTrace.Events.Skip(seen).ToArray();
            row["attacksAfterTheSwitch"] = after.Count(value => (string)value["event"] == "check");
            JToken die = after.FirstOrDefault(value => (string)value["event"] == "field-die");
            double end = Math.Round(TimeSpan.FromTicks(deadline).TotalSeconds, 3), at = Math.Round(TimeSpan.FromTicks(atSwitch).TotalSeconds, 3);
            row["deadline"] = end;
            row["seventhDieAt"] = die == null ? null : die["gameSeconds"];
            row["attacksAtOrAfterTheDeadline"] = TentacleTrace.Events.Count(value => (string)value["event"] == "check" && (double)value["gameSeconds"] >= end);
            Expect((bool)row["turnBasedAgain"] && (int)row["roundThen"] == 5 && (bool)row["withheldThen"] && !(bool)row["casterTurnHadBegun"] && (int)row["diceThen"] == 6,
                "the seventh round was not waiting for the caster's turn at the switch");
            Expect(atSwitch < deadline && firstStep >= deadline, "the first clock step after the switch did not cross the deadline");
            Expect((int)row["dice"] == 7 && die != null && (double)die["gameSeconds"] == at, "the seventh round did not open at the moment of the switch");
            Expect((int)row["attacksAfterTheSwitch"] > 0 && (int)row["attacksAtOrAfterTheDeadline"] == 0, "an attack was lost, or came at expiry");
        }

        /// <summary>Ordinary native armor, so the footage shows dressed actors. The caster gets a haramaki, which has no spell failure.</summary>
        private void Dress(UnitEntityData unit, bool casts)
        {
            var armor = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Armors.BlueprintItemArmor>()
                .Where(value => value != null && value.Type != null && (casts ? value.name.IndexOf("Haramaki", StringComparison.OrdinalIgnoreCase) >= 0
                    : value.name.IndexOf("Chainmail", StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(value => value.name.Length).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            Record[casts ? "casterArmor" : "hostileArmor"] = armor == null ? null : armor.name;
            if (armor == null) return;
            var worn = new Kingmaker.Items.ItemEntityArmor(armor);
            if (unit.Body.Armor.CanInsertItem(worn)) unit.Body.Armor.InsertItem(worn);
        }

        private static string Component(BlueprintComponent value)
        {
            if (value == null) return "<null>";
            string text = value.GetType().Name;
            foreach (string name in new[] { "Condition", "Descriptor", "Stat", "Value" })
            {
                FieldInfo field = value.GetType().GetField(name, Any);
                if (field != null && field.GetValue(value) != null) text += " " + name + "=" + (field.FieldType.Name == "SpellDescriptorWrapper"
                    ? field.FieldType.GetMethod("get_Value")?.Invoke(field.GetValue(value), null) ?? field.GetValue(value) : field.GetValue(value));
            }
            return text;
        }

        private static int TraceCount(string kind, UnitEntityData unit)
        {
            return TentacleTrace.Events.Count(row => (string)row["event"] == kind && (unit == null || (string)row["unit"] == unit.UniqueId));
        }

        private object GameFrames(int count)
        {
            int end = Time.frameCount + count;
            return Until(count + " frames", () => Time.frameCount >= end, 60);
        }

        private static JObject Budget(UnitEntityData unit)
        {
            return new JObject
            {
                ["hasStandard"] = unit.HasStandardAction(), ["hasMove"] = unit.HasMoveAction(), ["hasFullRound"] = unit.HasFullRoundAction(),
                ["standardCooldown"] = Math.Round(unit.CombatState.Cooldown.StandardAction, 2), ["moveCooldown"] = Math.Round(unit.CombatState.Cooldown.MoveAction, 2)
            };
        }

        private static JObject Victim(UnitEntityData unit, BlueprintBuff held, BlueprintBuff terrain, BlueprintAbility breakFree)
        {
            return new JObject
            {
                ["held"] = OnUnit(unit, held) != null, ["terrain"] = OnUnit(unit, terrain) != null, ["breakFree"] = unit.Descriptor.Abilities.GetAbility(breakFree) != null,
                ["canMove"] = unit.Descriptor.State.CanMove, ["hitPoints"] = unit.HPLeft, ["dexterity"] = unit.Stats.Dexterity.ModifiedValue,
                ["attackBonus"] = unit.Stats.AdditionalAttackBonus.ModifiedValue,
                ["noOpportunityAttacks"] = unit.Descriptor.State.HasCondition(UnitCondition.DisableAttacksOfOpportunity)
            };
        }

        private static JArray Areas(Type runtime)
        {
            var rows = new JArray();
            foreach (AreaEffectEntityData area in (AreaEffectEntityData[])runtime.GetMethod("ActiveAreas", Any).Invoke(null, null))
            {
                object field = runtime.GetMethod("FieldOf", Any).Invoke(null, new object[] { area });
                rows.Add(new JObject { ["id"] = area.UniqueId, ["casterLevel"] = (int)TentacleTrace.Read(field, "CasterLevel"), ["round"] = (int)TentacleTrace.Read(field, "Round"),
                    ["die"] = (int)TentacleTrace.Read(field, "Die"), ["rounds"] = (int)TentacleTrace.Read(field, "TotalRounds") });
            }
            return rows;
        }

        private static void EndTurn(CombatController combat) { if (combat.CurrentTurn != null) combat.CurrentTurn.ForceToEnd(true); }

        /// <summary>Passes every other creature's turn until this one can act.</summary>
        private IEnumerable<object> TentacleTurn(CombatController combat, UnitEntityData unit)
        {
            yield return Until("the turn of " + unit.CharacterName, () =>
            {
                TurnController turn = combat.CurrentTurn;
                if (turn == null || combat.WaitingForUI.Value) return false;
                bool usable = turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting;
                if (ReferenceEquals(turn.Unit, unit)) return usable;
                if (usable) turn.ForceToEnd(true);
                return false;
            }, 60);
            if (combat.CurrentTurn == null || !ReferenceEquals(combat.CurrentTurn.Unit, unit)) throw new InvalidOperationException(unit.CharacterName + " never got a turn");
        }

        /// <summary>A level, open spot for the whole field, as far from bystanders as the room allows.</summary>
        private static JObject TentacleGround(Vector3 anchor, out Vector3 centre, out Vector3 away)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            Vector3[] others = Game.Instance.State.Units.Where(unit => unit != null && unit.View != null && unit.IsInGame && unit != main).Select(unit => unit.Position).ToArray();
            MethodInfo floor = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesGround").GetMethod("Floor", Any);
            double best = double.NegativeInfinity;
            centre = anchor;
            away = Vector3.forward;
            JObject chosen = null;
            for (int ring = 0; ring <= 5; ring++)
                for (int spoke = 0; spoke < (ring == 0 ? 1 : 12); spoke++)
                {
                    Vector3 point = anchor + Quaternion.Euler(0, spoke * 30f, 0) * Vector3.forward * (ring * 2.5f);
                    var arguments = new object[] { point, 0f };
                    if (!(bool)floor.Invoke(null, arguments)) continue;
                    point.y = (float)arguments[1];
                    if (Math.Abs(point.y - anchor.y) > 1f || ring > 0 && LineOfSightGeometry.Instance.HasObstacle(anchor, point)) continue;
                    int open = 0;
                    Vector3 exit = Vector3.zero;
                    for (int ray = 0; ray < 16; ray++)
                    {
                        Vector3 direction = Quaternion.Euler(0, ray * 22.5f, 0) * Vector3.forward;
                        var edge = new object[] { point + direction * 7.6f, 0f };
                        if (LineOfSightGeometry.Instance.HasObstacle(point, point + direction * 7.6f) || !(bool)floor.Invoke(null, edge) ||
                            Math.Abs((float)edge[1] - point.y) > 0.4f) continue;
                        open++;
                        exit = direction;
                    }
                    int crowd = others.Count(other => Vector3.Distance(other, point) < 7.5f);
                    double score = open - crowd * 3 - ring * 0.2;
                    if (open == 0 || score <= best) continue;
                    best = score;
                    centre = point;
                    away = exit;
                    chosen = new JObject { ["openRays"] = open, ["bystandersInReach"] = crowd, ["distanceFromAnchor"] = ring * 2.5 };
                }
            if (chosen == null) throw new InvalidOperationException("no open ground for the field near the fixture");
            return chosen;
        }
    }
}
