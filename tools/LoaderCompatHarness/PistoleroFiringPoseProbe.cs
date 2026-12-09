using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.View.Animation;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, review follow-up: the firing moment of a held pistol. For the female Human
    /// custom-character rig and the Small rig, with the pistol in the off hand alone (the reported pose), in the main hand
    /// alone and in both hands (regression controls), each shot is read at the frame the engine launches its projectile
    /// (the frame the product spawns the muzzle flash at the Muzzle marker, turned toward the target): the muzzle and grip
    /// world positions, the barrel direction, the direction from the muzzle to the projectile's target point, and the angle
    /// between them. Close stills are taken from the front, both sides and above at that frame and two frames later (flash
    /// visible). The off-hand-alone case is also measured with the inherited clip style forced back by the harness (the
    /// released behaviour, "before"), and recorded as a normal-speed clip with the product's own style.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Forces one weapon's native animation style for a "before" measurement (after the product's own choice).</summary>
        private sealed class AnimationStyleOverride : IDisposable
        {
            private static AnimationStyleOverride active;
            private readonly string id = "KMG.LoaderCompat.PistolStyle." + Guid.NewGuid().ToString("N");
            private readonly HarmonyInstance harmony;
            private readonly MethodInfo method, handleMethod;
            internal ItemEntityWeapon Weapon;
            internal WeaponAnimationStyle Style;

            internal AnimationStyleOverride()
            {
                method = typeof(ItemEntityWeapon).GetMethod("GetAnimationStyle", BindingFlags.Instance | BindingFlags.Public, null,
                    new[] { typeof(bool) }, null);
                if (method == null) throw new MissingMethodException(typeof(ItemEntityWeapon).FullName, "GetAnimationStyle");
                handleMethod = typeof(AttackHandInfo).GetMethod("CreateAnimationHandleForAttack",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (handleMethod == null) throw new MissingMethodException(typeof(AttackHandInfo).FullName, "CreateAnimationHandleForAttack");
                harmony = HarmonyInstance.Create(id);
                var postfix = new HarmonyMethod(typeof(AnimationStyleOverride).GetMethod(nameof(After), BindingFlags.Static | BindingFlags.NonPublic));
                postfix.prioritiy = Priority.Last;
                harmony.Patch(method, null, postfix);
                // After the product re-points the off-hand attack handle: the released clip is put back for this weapon.
                var handlePostfix = new HarmonyMethod(typeof(AnimationStyleOverride).GetMethod(nameof(AfterHandle), BindingFlags.Static | BindingFlags.NonPublic));
                handlePostfix.prioritiy = Priority.Last;
                harmony.Patch(handleMethod, null, handlePostfix);
                active = this;
            }

            private static void After(ItemEntityWeapon __instance, ref WeaponAnimationStyle __result)
            {
                AnimationStyleOverride current = active;
                if (current != null && current.Weapon != null && ReferenceEquals(current.Weapon, __instance)) __result = current.Style;
            }

            private static void AfterHandle(AttackHandInfo __instance)
            {
                AnimationStyleOverride current = active;
                if (current == null || __instance == null || __instance.AnimationHandle == null ||
                    !ReferenceEquals(current.Weapon, __instance.Weapon)) return;
                __instance.AnimationHandle.AttackWeaponStyle = current.Style;
                int variants = __instance.AnimationHandle.VariantsCount;
                __instance.AnimationHandle.Variant = variants > 0 ? __instance.AnimationHandle.Variant % variants : 0;
            }

            public void Dispose()
            {
                if (ReferenceEquals(active, this)) active = null;
                harmony.Unpatch(method, HarmonyPatchType.Postfix, id);
                harmony.Unpatch(handleMethod, HarmonyPatchType.Postfix, id);
            }
        }

        /// <summary>Reads every projectile the actor launches, in the launch frame, against the firing pistol's markers.</summary>
        private sealed class FiringMomentTrace : IDisposable
        {
            private static FiringMomentTrace active;
            private readonly UnitEntityData actor;
            private readonly string id = "KMG.LoaderCompat.FiringMoment." + Guid.NewGuid().ToString("N");
            private readonly HarmonyInstance harmony;
            private readonly MethodInfo method;
            internal readonly JArray Launches = new JArray();
            internal string Error { get; private set; }

            internal FiringMomentTrace(UnitEntityData actor)
            {
                this.actor = actor;
                method = typeof(ProjectileController).GetMethod("CreateView", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(Projectile), typeof(Vector3?) }, null);
                if (method == null) throw new MissingMethodException(typeof(ProjectileController).FullName, "CreateView");
                harmony = HarmonyInstance.Create(id);
                harmony.Patch(method, null, new HarmonyMethod(typeof(FiringMomentTrace)
                    .GetMethod(nameof(AfterCreateView), BindingFlags.Static | BindingFlags.NonPublic)));
                active = this;
            }

            private static void AfterCreateView(Projectile __0)
            {
                FiringMomentTrace reader = active;
                if (reader == null || __0 == null || !ReferenceEquals(__0.Launcher, reader.actor)) return;
                try { reader.Read(__0); }
                catch (Exception exception) { reader.Error = exception.ToString(); }
            }

            private static double Degrees(Vector3 a, Vector3 b)
            {
                return a.sqrMagnitude < 1e-8f || b.sqrMagnitude < 1e-8f ? double.NaN : Math.Round(Vector3.Angle(a, b), 1);
            }

            private void Read(Projectile launched)
            {
                ItemEntityWeapon weapon = launched.AttackRoll == null ? null : launched.AttackRoll.Weapon;
                bool offHand = weapon != null && ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, weapon);
                GameObject model = actor.View.HandsEquipment.GetWeaponModel(offHand);
                Transform muzzle = model == null ? null : model.GetComponentsInChildren<Transform>(true).FirstOrDefault(m => m.name == "Muzzle");
                Transform grip = model == null ? null : model.transform.Find("Grip") ?? model.transform.Find("KMG_Grip");
                Vector3 targetPoint = launched.GetTargetPoint();
                var row = new JObject
                {
                    ["hand"] = offHand ? "off" : "main", ["frame"] = Time.frameCount, ["gameSeconds"] = Now(),
                    ["style"] = weapon == null ? null : weapon.GetAnimationStyle(false).ToString(),
                    ["attackClipStyle"] = AttackClipStyle(),
                    ["launchPosition"] = Vec(launched.LaunchPosition), ["targetPoint"] = Vec(targetPoint)
                };
                if (muzzle != null)
                {
                    Vector3 gripWorld = grip == null ? model.transform.position : grip.position;
                    Vector3 barrel = (muzzle.position - gripWorld).normalized;
                    Vector3 shot = (targetPoint - muzzle.position).normalized;
                    Vector3 flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }
                    Vector3 facing = Quaternion.Euler(0f, actor.Orientation, 0f) * Vector3.forward;
                    row["muzzleWorld"] = Vec(muzzle.position);
                    row["gripWorld"] = Vec(gripWorld);
                    row["barrelDirection"] = Vec(barrel);
                    row["shotDirection"] = Vec(shot);
                    // The flash is spawned at the muzzle and turned along shotDirection: this is the angle between the
                    // visible barrel and the visible flash / the shot's line to its target point.
                    row["barrelToShotDegrees"] = Degrees(barrel, shot);
                    row["barrelToShotHorizontalDegrees"] = Degrees(flat(barrel), flat(shot));
                    row["barrelPitchDegrees"] = Math.Round(Mathf.Asin(Mathf.Clamp(barrel.y, -1f, 1f)) * Mathf.Rad2Deg, 1);
                    row["shotPitchDegrees"] = Math.Round(Mathf.Asin(Mathf.Clamp(shot.y, -1f, 1f)) * Mathf.Rad2Deg, 1);
                    row["facingToShotHorizontalDegrees"] = Degrees(flat(facing), flat(shot));
                    row["muzzleToLaunchMeters"] = Math.Round(Vector3.Distance(muzzle.position, launched.LaunchPosition), 3);
                    row["muzzleSideMeters"] = Math.Round(Vector3.Dot(muzzle.position - actor.Position, Vector3.Cross(Vector3.up, facing)), 3);
                    row["muzzleHeightMeters"] = Math.Round(muzzle.position.y - actor.Position.y, 3);
                    row["gripToHandMeters"] = HandDistance(offHand, gripWorld);
                }
                Launches.Add(row);
            }

            /// <summary>The style of the attack clip that is playing: the acting attack's native animation handle.</summary>
            private JToken AttackClipStyle()
            {
                UnitAttack command = actor.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => c != null && !c.IsFinished);
                AttackHandInfo planned = command == null ? null : command.PlannedAttack;
                return planned == null || planned.AnimationHandle == null ? null : (JToken)planned.AnimationHandle.AttackWeaponStyle.ToString();
            }

            private JToken HandDistance(bool offHand, Vector3 gripWorld)
            {
                var set = actor.View.HandsEquipment.GetSelectedWeaponSet();
                var slot = set == null ? null : offHand ? set.OffHand : set.MainHand;
                Transform hand = slot == null ? null : slot.HandTransform;
                return hand == null ? null : (JToken)Math.Round(Vector3.Distance(gripWorld, hand.position), 3);
            }

            public void Dispose()
            {
                if (ReferenceEquals(active, this)) active = null;
                harmony.Unpatch(method, HarmonyPatchType.Postfix, id);
            }
        }

        private IEnumerator<object> PistoleroFiringPose()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["firingPose"] = rows;
            string root = Path.Combine(evidenceDirectory, "pose");
            Directory.CreateDirectory(root);
            var silenced = SilenceOthers();
            try
            {
                var human = Game.Instance.BlueprintRoot.Progression.CharacterRaces.FirstOrDefault(r => r != null && r.name == "HumanRace");
                foreach (string rig in new[] { "female-human", "small-rig" })
                {
                    Func<Vector3, UnitEntityData> make = rig == "female-human"
                        ? (Func<Vector3, UnitEntityData>)(at => DollGunslinger("FireHuman", at, human, Kingmaker.Blueprints.Gender.Female))
                        : (at => RigGunslinger("FireSmall", at, SmallRigUnitGuid));
                    foreach (string config in new[] { "off-only-before", "off-only", "main-only", "dual" })
                    {
                        string key = rig + "-" + config;
                        foreach (object w in Round2Step("fire-" + key, rows, () => FiringPoseCase(key, config, rows, root, from, to, make))) yield return w;
                        // A case that threw, or never recorded its verdict, did not observe the firing pose: the session fails.
                        var done = rows["fire-" + key] as JObject;
                        if (rows["fire-" + key + "Fault"] != null) findings.Add("firing pose " + key + ": the case faulted before it finished");
                        else if (done == null || done["problems"] == null) findings.Add("firing pose " + key + ": the case did not reach its verdict");
                    }
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> FiringPoseCase(string key, string config, JObject rows, string root, Vector3 from, Vector3 to,
            Func<Vector3, UnitEntityData> make)
        {
            var row = new JObject();
            rows["fire-" + key] = row;
            Game.Instance.IsPaused = true;
            bool before = config == "off-only-before";
            bool offOnly = before || config == "off-only";
            UnitEntityData actor = make(from);
            UnitEntityData target = SpawnHostile(actor, to);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
            if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
            ItemEntityWeapon main = offOnly ? null : new ItemEntityWeapon(Firearm("Pistol"));
            ItemEntityWeapon off = config == "main-only" ? null : new ItemEntityWeapon(Firearm("Pistol"));
            AnimationStyleOverride style = null;
            FiringMomentTrace trace = null;
            FrameRecorder recorder = null;
            SideCamera clipCamera = null;
            Action restoreCamera = null;
            observer.Shooters.Add(actor);
            try
            {
                if (before)
                {
                    // The released behaviour: the inherited one-handed clips for a pistol held in the off hand alone.
                    style = new AnimationStyleOverride { Weapon = off, Style = WeaponAnimationStyle.PiercingOneHanded };
                }
                if (main != null) actor.Body.PrimaryHand.InsertItem(main);
                if (off != null) actor.Body.SecondaryHand.InsertItem(off);
                actor.View.HandsEquipment.UpdateAll();
                if (main != null) SetRounds(main, true);
                if (off != null) SetRounds(off, true);
                restoreCamera = CloseUp(actor, row);
                Fight(actor, target);
                actor.View.HandsEquipment.ForceSwitch(true);
                actor.Orientation = Quaternion.LookRotation(to - from).eulerAngles.y;
                yield return GameSeconds(1.2);
                row["styles"] = new JObject
                {
                    ["main"] = main == null ? null : main.GetAnimationStyle(false).ToString(),
                    ["off"] = off == null ? null : off.GetAnimationStyle(false).ToString()
                };
                row["distanceToTargetMeters"] = Math.Round(Vector3.Distance(actor.Position, target.Position), 2);
                row["idle"] = MeasurePose(actor);
                var stills = new JArray();
                row["stills"] = stills;
                FiringStills(actor, "fire-" + key + "-idle", stills);
                long repointed = Convert.ToInt64(ProductStatic("KingmakerGunslinger.Assets.OffHandPistolAttackClipPatch", "Applied"));
                trace = new FiringMomentTrace(actor);
                Game.Instance.IsPaused = false;
                if (config == "off-only")
                {
                    clipCamera = new SideCamera();
                    clipCamera.Aim(actor, -45f);
                    recorder = new FrameRecorder(clipCamera.Camera, Path.Combine(root, "clip-fire-" + key));
                    for (int i = 0; i < 15; i++) { recorder.Capture(); yield return null; }
                }
                int attacks = config == "dual" ? 1 : 2;
                var problems = new List<string>();
                var commands = new JArray();
                row["commands"] = commands;
                for (int number = 0; number < attacks; number++)
                {
                    if (main != null) SetRounds(main, true);
                    if (off != null) SetRounds(off, true);
                    QueueNatural(19);
                    actor.CombatState.Cooldown.StandardAction = 0f;
                    actor.CombatState.Cooldown.MoveAction = 0f;
                    var command = new UnitAttack(target) { IsSingleAttack = config != "dual", ForceFullAttack = config == "dual" };
                    command.IgnoreCooldown(null);
                    actor.Commands.Run(command);
                    int seen = trace.Launches.Count, photographed = seen;
                    int flashFrame = -1;
                    string flashName = null;
                    double started = Now();
                    yield return Until(key + " attack " + number, () =>
                    {
                        if (recorder != null) recorder.Capture();
                        if (trace.Launches.Count > photographed)
                        {
                            // The launch frame: the pose that was measured.
                            var launch = (JObject)trace.Launches[photographed];
                            string name = "fire-" + key + "-shot" + (photographed + 1) + "-" + (string)launch["hand"];
                            var shotStills = new JArray();
                            launch["launchFrameStills"] = shotStills;
                            launch["photographedAtFrame"] = Time.frameCount;
                            FiringStills(actor, name, shotStills);
                            flashFrame = Time.frameCount + 2;
                            flashName = name + "-flash";
                            photographed++;
                        }
                        else if (flashFrame >= 0 && Time.frameCount >= flashFrame)
                        {
                            var launch = (JObject)trace.Launches[photographed - 1];
                            var flashStills = new JArray();
                            launch["flashStills"] = flashStills;
                            FiringStills(actor, flashName, flashStills);
                            flashFrame = -1;
                        }
                        return (command.IsFinished && flashFrame < 0) || Now() > started + 8;
                    }, 40);
                    // The wait above also ends on its time limit: an attack that did not finish, or did not succeed, was
                    // not observed.
                    commands.Add(new JObject { ["attack"] = number + 1, ["finished"] = command.IsFinished, ["result"] = command.Result.ToString(),
                        ["launchesObserved"] = trace.Launches.Count - seen });
                    if (!command.IsFinished) problems.Add("attack " + (number + 1) + " did not finish within its time limit");
                    else if (command.Result != Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success)
                        problems.Add("attack " + (number + 1) + " ended " + command.Result);
                    if (trace.Launches.Count == seen) problems.Add("attack " + (number + 1) + " launched no projectile");
                    if (recorder != null) for (int i = 0; i < 20; i++) { recorder.Capture(); yield return null; }
                    else yield return GameSeconds(0.4);
                }
                Game.Instance.IsPaused = true;
                row["shots"] = trace.Launches;
                row["offHandClipRepointed"] = Convert.ToInt64(ProductStatic("KingmakerGunslinger.Assets.OffHandPistolAttackClipPatch", "Applied")) - repointed;
                row["idleAfterAttacks"] = MeasurePose(actor);
                row["traceError"] = trace.Error;
                if (recorder != null)
                {
                    row["clipFrames"] = recorder.Frames;
                    row["clipDirectory"] = "pose/clip-fire-" + key;
                }
                var angles = trace.Launches.OfType<JObject>().Where(l => l["barrelToShotDegrees"] != null)
                    .Select(l => (double)l["barrelToShotDegrees"]).ToList();
                row["maximumBarrelToShotDegrees"] = angles.Count == 0 ? (double?)null : angles.Max();

                // Validity of the observation (not a pose tolerance): the expected hand fired the expected number of
                // shots, every shot was measured, the expected clip was playing and nothing faulted.
                var launches = trace.Launches.OfType<JObject>().ToList();
                if (trace.Error != null) problems.Add("the launch reader faulted: " + trace.Error.Split('\n')[0]);
                int expectedMain = offOnly ? 0 : config == "dual" ? 1 : attacks, expectedOff = config == "main-only" ? 0 : config == "dual" ? 1 : attacks;
                int mainShots = launches.Count(l => (string)l["hand"] == "main"), offShots = launches.Count(l => (string)l["hand"] == "off");
                row["expectedShots"] = new JObject { ["main"] = expectedMain, ["off"] = expectedOff };
                row["observedShots"] = new JObject { ["main"] = mainShots, ["off"] = offShots };
                if (config == "dual" ? mainShots < expectedMain || offShots < expectedOff : mainShots != expectedMain || offShots != expectedOff)
                    problems.Add("shots observed main=" + mainShots + " off=" + offShots + ", expected main=" + expectedMain + " off=" + expectedOff);
                foreach (JObject launch in launches)
                {
                    string which = (string)launch["hand"] + " shot at frame " + launch["frame"];
                    if (launch["muzzleWorld"] == null || launch["gripWorld"] == null) problems.Add(which + ": no muzzle or grip marker was read");
                    foreach (string field in new[] { "barrelToShotDegrees", "barrelToShotHorizontalDegrees" })
                    {
                        JToken value = launch[field];
                        if (value == null || value.Type == JTokenType.Null || double.IsNaN((double)value) || double.IsInfinity((double)value))
                            problems.Add(which + ": " + field + " is not a valid measurement");
                    }
                    if (launch["launchFrameStills"] == null) problems.Add(which + ": no launch-frame stills");
                    string clip = (string)launch["attackClipStyle"];
                    string expectedClip = (string)launch["hand"] == "off" && !before ? "Fencing" : before || config == "main-only" ? "PiercingOneHanded" : "Fencing";
                    if (clip != expectedClip) problems.Add(which + ": the attack clip was " + (clip ?? "not readable") + ", expected " + expectedClip);
                }
                if (recorder != null && recorder.Frames == 0) problems.Add("the clip recorded no frames");
                row["problems"] = new JArray(problems.Cast<object>().ToArray());
                foreach (string problem in problems) findings.Add("firing pose " + key + ": " + problem);
            }
            finally
            {
                if (recorder != null) recorder.Dispose();
                if (clipCamera != null) clipCamera.Dispose();
                if (trace != null) trace.Dispose();
                if (style != null) style.Dispose();
                observer.Shooters.Remove(actor);
                actor.Commands.InterruptAll(true);
                if (restoreCamera != null) restoreCamera();
            }
            foreach (UnitEntityData unit in new[] { target, actor })
            {
                observer.Units.Remove(unit);
                RemoveWitness(unit);
                spawned.Remove(unit);
            }
            yield return GameSeconds(0.3);
        }

        /// <summary>Front, left (off-hand) side, right side and overhead close stills of the actor from the dedicated camera.</summary>
        private void FiringStills(UnitEntityData actor, string prefix, JArray stills)
        {
            using (var camera = new SideCamera())
            {
                foreach (var view in new[] { new { Name = "front", Degrees = 0f }, new { Name = "left-side", Degrees = -90f },
                    new { Name = "right-side", Degrees = 90f } })
                {
                    camera.Aim(actor, view.Degrees);
                    string path = Path.Combine(evidenceDirectory, prefix + "-" + view.Name + ".jpg");
                    camera.Still(path);
                    stills.Add(Path.GetFileName(path));
                }
                camera.AimAbove(actor);
                string above = Path.Combine(evidenceDirectory, prefix + "-above.jpg");
                camera.Still(above);
                stills.Add(Path.GetFileName(above));
            }
        }
    }
}
