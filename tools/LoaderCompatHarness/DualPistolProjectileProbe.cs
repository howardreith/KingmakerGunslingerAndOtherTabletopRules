using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Dual-pistol baseline (mission Sprint 1, "first native test"): one level-1 Gunslinger holds a mundane early pistol in
    /// the primary hand and a named pistol in the off hand, both loaded, and makes one native full attack through the
    /// game's own UnitAttack command. For every projectile the actor launches, the reader records the hand and item whose
    /// attack roll owns it, the native launch point and source bone, both hands' authored muzzles, the renderer state in
    /// flight, and screenshots at launch and during the swing at the fixture's ordinary gameplay camera angle. A native
    /// light crossbow single shot is the visible comparison. This is an observation harness, not proof of production
    /// mechanics.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string DuelistsRebuttalGuid = "bae89c3abc3240578a6bff69044d2c1b";
        private const string NativeLightCrossbowGuid = "511c97c1ea111444aa186b1a58496664";

        private IEnumerator<object> DualPistolProjectileBaseline()
        {
            Game.Instance.IsPaused = true;
            float clearance = FindProjectileLane(out Vector3 from, out Vector3 to);
            Record["commonLane"] = new JObject
            {
                ["startMeters"] = ShotGeometry.Point(from),
                ["endMeters"] = ShotGeometry.Point(to),
                ["minimumInitialBystanderDistanceMeters"] = clearance
            };
            var named = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(DuelistsRebuttalGuid);
            if (named == null) throw new InvalidOperationException("The named pistol Duelist's Rebuttal is not registered.");
            var observations = new JObject();
            Record["observations"] = observations;

            var full = new JObject();
            observations["dual-pistols-full-attack"] = full;
            foreach (object wait in ObserveDualPistols("dual-full", Firearm("Pistol"), named, from, to, full, singleAttack: false))
                yield return wait;

            var single = new JObject();
            observations["dual-pistols-single-attack"] = single;
            foreach (object wait in ObserveDualPistols("dual-single", Firearm("Pistol"), named, from, to, single, singleAttack: true))
                yield return wait;

            var crossbow = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid) ?? Blueprint<BlueprintItemWeapon>("crossbow");
            var control = new JObject();
            observations["native-crossbow-control"] = control;
            foreach (object wait in ObserveProjectile("native-crossbow-control", crossbow, false, from, to, control)) yield return wait;

            yield return Until("the requested game screenshots to be written", () => MissingScreenshots() == null, 15);
            Expect(MissingScreenshots() == null, MissingScreenshots());
        }

        private IEnumerable<object> ObserveDualPistols(string label, BlueprintItemWeapon primaryBlueprint, BlueprintItemWeapon secondaryBlueprint,
            Vector3 from, Vector3 to, JObject row, bool singleAttack)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("DualPistolWitness", from, 1, 20);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            ItemEntityWeapon primary = Equip(actor, primaryBlueprint);
            var secondary = new ItemEntityWeapon(secondaryBlueprint);
            actor.Body.SecondaryHand.InsertItem(secondary);
            Expect(ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, secondary), label + ": the named pistol did not stay in the off hand");
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            LoadRound(primary);
            LoadRound(secondary);
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            Camera camera = Camera.main;
            if (rig == null || camera == null) throw new InvalidOperationException("The fixture's native game-view camera is unavailable.");
            row["primary"] = Describe(primary);
            row["secondary"] = Describe(secondary);
            row["baseAttackBonus"] = actor.Stats.BaseAttackBonus.ModifiedValue;
            row["additionalAttackBonus"] = actor.Stats.AdditionalAttackBonus.ModifiedValue;
            row["singleAttack"] = singleAttack;
            row["camera"] = new JObject
            {
                ["name"] = camera.name, ["fov"] = Math.Round(camera.fieldOfView, 2),
                ["eulerDegrees"] = ShotGeometry.Point(camera.transform.rotation.eulerAngles),
                ["note"] = "the fixture's native gameplay camera rotation and zoom; only its position is scrolled to the lane"
            };
            row["screenPixels"] = new JArray(Screen.width, Screen.height);
            row["loadedBefore"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
            DualProjectileTrace trace = null;
            try
            {
                FrameProjectileCamera(rig, Vector3.Lerp(from, to, 0.24f), row);
                yield return GameSeconds(0.5);
                Capture(label + "-before");
                yield return GameSeconds(0.1);
                trace = new DualProjectileTrace(actor, camera, name => Capture(label + "-" + name));
                row["readerAttached"] = trace.Attached;
                Expect(trace.Attached, label + ": the native projectile reader was not attached");
                row["launches"] = trace.Launches;
                row["flightFrames"] = trace.Frames;
                int before = observer.Shots.Count;
                QueueNatural(19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.Commands.InterruptAll(true);
                var command = new UnitAttack(target);
                if (singleAttack) command.IsSingleAttack = true;
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                row["commandTakenByTheUnit"] = actor.Commands.Raw.Any(queued => ReferenceEquals(queued, command));
                int swingFrame = 0;
                double started = Now();
                yield return Until("the dual-pistol attack command to end", () =>
                {
                    trace.SampleFlight();
                    if (swingFrame++ % 6 == 0 && swingFrame < 6 * 30) trace.CaptureSwing();
                    return command.IsFinished || Now() >= started + 8d;
                }, 60);
                CancelNatural();
                trace.SampleFlight();
                row["commandStarted"] = command.IsStarted;
                row["commandActed"] = command.IsActed;
                row["commandFinished"] = command.IsFinished;
                row["commandResult"] = command.Result.ToString();
                var rolls = new JArray();
                foreach (var shot in observer.Shots.Skip(before))
                {
                    RuleAttackRoll roll = shot.Key;
                    rolls.Add(new JObject
                    {
                        ["weapon"] = roll.Weapon == null ? null : roll.Weapon.Blueprint.name,
                        ["hand"] = Hand(actor, roll.Weapon),
                        ["isFullAttack"] = roll.RuleAttackWithWeapon != null && roll.RuleAttackWithWeapon.IsFullAttack,
                        ["attackNumber"] = roll.RuleAttackWithWeapon == null ? (JToken)null : roll.RuleAttackWithWeapon.AttackNumber,
                        ["attackBonusTotal"] = roll.AttackBonus,
                        ["attackBonusWithoutAdditional100"] = roll.AttackBonus - 100,
                        ["result"] = roll.Result.ToString(),
                        ["projectileLaunched"] = roll.RuleAttackWithWeapon != null && roll.RuleAttackWithWeapon.Projectile != null,
                        ["recorded"] = shot.Value
                    });
                }
                row["attackRolls"] = rolls;
                row["loadedAfter"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
                row["readerError"] = trace.Error;
                row["captures"] = new JArray(trace.CaptureNames);
            }
            finally
            {
                try
                {
                    if (trace != null)
                    {
                        trace.Dispose();
                        row["readerReleased"] = !trace.Attached;
                    }
                }
                finally { RestoreProjectileCamera(); }
            }

            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            RemoveWitness(actor);
            RemoveWitness(target);
            spawned.Remove(actor);
            spawned.Remove(target);
        }

        /// <summary>Removes a disposable witness from the area (a disposed unit alone keeps its view in the scene).</summary>
        private static void RemoveWitness(UnitEntityData unit)
        {
            unit.Commands.InterruptAll(true);
            if (unit.IsInState) unit.Destroy();
            else { Unqueue(unit); unit.Dispose(); }
            Game.Instance.EntityDestroyer.Tick();
        }

        private static readonly FieldInfo CreationQueueField =
            typeof(Kingmaker.Controllers.EntityCreationController).GetField("m_ToCreate", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// SpawnUnit only queues a unit; the engine's entity-creation tick adds it to the state later and then reads its view.
        /// A unit disposed while still queued has no view, so that tick throws on it every frame and nothing queued after it
        /// is ever added. A still-queued unit is therefore taken out of the queue before it is disposed.
        /// </summary>
        private static void Unqueue(UnitEntityData unit)
        {
            var queue = CreationQueueField == null ? null : CreationQueueField.GetValue(Game.Instance.EntityCreator) as System.Collections.IList;
            if (queue == null) return;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                object entry = queue[i];
                FieldInfo entity = entry == null ? null : entry.GetType().GetField("Entity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (entity != null && ReferenceEquals(entity.GetValue(entry), unit)) queue.RemoveAt(i);
            }
        }

        private static JObject Describe(ItemEntityWeapon weapon)
        {
            return new JObject
            {
                ["blueprint"] = weapon.Blueprint.name,
                ["guid"] = weapon.Blueprint.AssetGuid,
                ["weaponType"] = weapon.Blueprint.Type.name,
                ["category"] = weapon.Blueprint.Category.ToString(),
                ["isLight"] = weapon.Blueprint.IsLight,
                ["isTwoHanded"] = weapon.Blueprint.IsTwoHanded,
                ["animationStyle"] = weapon.GetAnimationStyle().ToString()
            };
        }

        private static JToken Loaded(ItemEntityWeapon weapon)
        {
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            MethodInfo get = service.GetType().GetMethod("TryGetExisting", Any);
            var arguments = new object[] { weapon, null, null };
            if (!(bool)get.Invoke(service, arguments)) return "no state: " + arguments[2];
            object repository = Member(arguments[1], "Repository");
            object state = Member(repository, "State");
            return new JObject
            {
                ["loadedRounds"] = JToken.FromObject(Member(state, "LoadedRounds")),
                ["condition"] = Member(state, "Condition").ToString()
            };
        }

        private static string Hand(UnitEntityData actor, ItemEntityWeapon weapon)
        {
            if (weapon == null) return null;
            if (ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, weapon)) return "primary";
            if (ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, weapon)) return "secondary";
            return "neither";
        }

        /// <summary>Every projectile the actor launches, attributed to its attack roll's item and hand.</summary>
        private sealed class DualProjectileTrace : IDisposable
        {
            private static DualProjectileTrace active;
            private readonly UnitEntityData actor;
            private readonly Camera camera;
            private readonly Action<string> capture;
            private readonly string id = "KMG.LoaderCompat.DualPistolProjectile." + Guid.NewGuid().ToString("N");
            private readonly MethodInfo method;
            private readonly HarmonyInstance harmony;
            private readonly List<Flight> flights = new List<Flight>();
            private int swings;
            internal readonly JArray Launches = new JArray();
            internal readonly JArray Frames = new JArray();
            internal readonly List<string> CaptureNames = new List<string>();
            internal string Error { get; private set; }
            internal bool Attached => harmony.GetPatchInfo(method)?.Postfixes.Any(patch => patch.owner == id) == true;

            private sealed class Flight
            {
                internal Projectile Projectile;
                internal int Index;
                internal int LaunchFrame;
                internal int LastSample = -1;
                internal Vector3 Initial;
            }

            internal DualProjectileTrace(UnitEntityData actor, Camera camera, Action<string> capture)
            {
                if (active != null) throw new InvalidOperationException("A dual projectile reader is already attached.");
                this.actor = actor;
                this.camera = camera;
                this.capture = capture;
                method = typeof(ProjectileController).GetMethod("CreateView", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(Projectile), typeof(Vector3?) }, null);
                if (method == null) throw new MissingMethodException(typeof(ProjectileController).FullName, "CreateView");
                harmony = HarmonyInstance.Create(id);
                try
                {
                    harmony.Patch(method, null, new HarmonyMethod(typeof(DualProjectileTrace)
                        .GetMethod(nameof(AfterCreateView), BindingFlags.Static | BindingFlags.NonPublic)));
                    active = this;
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            private static void AfterCreateView(Projectile __0)
            {
                DualProjectileTrace reader = active;
                if (reader == null || __0 == null || !ReferenceEquals(__0.Launcher, reader.actor)) return;
                try { reader.ReadLaunch(__0); }
                catch (Exception exception) { reader.Error = exception.ToString(); }
            }

            private JObject Muzzle(bool offHand, Vector3 origin)
            {
                var model = actor.View.HandsEquipment.GetWeaponModel(offHand);
                Transform muzzle = model == null ? null : model.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(marker => marker.name == "Muzzle");
                return new JObject
                {
                    ["weaponModel"] = model == null ? null : model.name,
                    ["muzzleWorld"] = muzzle == null ? null : ShotGeometry.Point(muzzle.position),
                    ["muzzlePixels"] = muzzle == null ? null : ShotGeometry.Point(camera.WorldToScreenPoint(muzzle.position)),
                    ["muzzleToLaunchMeters"] = muzzle == null ? null : (JToken)Math.Round(Vector3.Distance(muzzle.position, origin), 3)
                };
            }

            private void ReadLaunch(Projectile launched)
            {
                RuleAttackRoll roll = launched.AttackRoll;
                ItemEntityWeapon weapon = roll?.Weapon;
                Vector3 origin = launched.LaunchPosition;
                int index = flights.Count;
                Launches.Add(new JObject
                {
                    ["index"] = index,
                    ["frame"] = Time.frameCount,
                    ["projectileGuid"] = launched.Blueprint.AssetGuid,
                    ["projectileName"] = launched.Blueprint.name,
                    ["sourceBone"] = launched.Blueprint.SourceBone,
                    ["owningRollWeapon"] = weapon == null ? null : weapon.Blueprint.name,
                    ["owningRollHand"] = Hand(actor, weapon),
                    ["owningRollResult"] = roll == null ? null : roll.Result.ToString(),
                    ["nativeLaunchWorld"] = ShotGeometry.Point(origin),
                    ["nativeLaunchPixels"] = ShotGeometry.Point(camera.WorldToScreenPoint(origin)),
                    ["primaryHandMuzzle"] = Muzzle(false, origin),
                    ["offHandMuzzle"] = Muzzle(true, origin),
                    ["viewPresent"] = launched.View != null,
                    ["viewInstanceId"] = launched.View == null ? (JToken)null : launched.View.GetInstanceID()
                });
                var flight = new Flight
                {
                    Projectile = launched, Index = index, LaunchFrame = Time.frameCount,
                    Initial = launched.View == null ? origin : launched.View.transform.position
                };
                flights.Add(flight);
                Sample(flight);
            }

            internal void SampleFlight()
            {
                foreach (Flight flight in flights) Sample(flight);
            }

            private void Sample(Flight flight)
            {
                Projectile projectile = flight.Projectile;
                if (projectile == null || projectile.View == null || Time.frameCount == flight.LastSample) return;
                int elapsed = Time.frameCount - flight.LaunchFrame;
                if (elapsed > 6) return;
                flight.LastSample = Time.frameCount;
                var view = projectile.View;
                Frames.Add(new JObject
                {
                    ["launch"] = flight.Index,
                    ["frame"] = Time.frameCount,
                    ["sinceLaunchFrames"] = elapsed,
                    ["viewWorld"] = ShotGeometry.Point(view.transform.position),
                    ["viewPixels"] = ShotGeometry.Point(camera.WorldToScreenPoint(view.transform.position)),
                    ["displacedMeters"] = Math.Round(Vector3.Distance(flight.Initial, view.transform.position), 3),
                    ["renderers"] = new JArray(view.GetComponentsInChildren<Renderer>(true).Select(renderer =>
                        new JObject { ["name"] = renderer.name, ["type"] = renderer.GetType().Name, ["enabled"] = renderer.enabled,
                            ["active"] = renderer.gameObject.activeInHierarchy }))
                });
                if (elapsed <= 3) Shoot("launch" + flight.Index + "-flight-" + elapsed);
            }

            /// <summary>Each launched view after its flight: renderer flags as the pool keeps them.</summary>
            internal IEnumerable<JObject> LaunchViewsAfterRelease()
            {
                foreach (Flight flight in flights)
                {
                    GameObject view = flight.Projectile == null ? null : flight.Projectile.View;
                    yield return new JObject
                    {
                        ["launch"] = flight.Index,
                        ["viewExists"] = view != null,
                        ["activeInHierarchy"] = view != null && view.activeInHierarchy,
                        ["renderersEnabled"] = view == null ? null : new JArray(view.GetComponentsInChildren<Renderer>(true)
                            .Select(renderer => (JToken)(renderer.name + "=" + renderer.enabled)))
                    };
                }
            }

            internal void CaptureSwing()
            {
                Shoot("swing-" + (swings++).ToString("00"));
            }

            private void Shoot(string name)
            {
                capture(name);
                CaptureNames.Add(name);
            }

            public void Dispose()
            {
                if (ReferenceEquals(active, this)) active = null;
                harmony.Unpatch(method, HarmonyPatchType.Postfix, id);
            }
        }
    }
}
