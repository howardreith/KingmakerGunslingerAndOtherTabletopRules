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
using Kingmaker.UnitLogic;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private ProjectileLaunchTrace activeProjectileTrace;
        private Action restoreProjectileCamera;
        private JObject projectileReaderRecord;

        private IEnumerator<object> FirearmProjectileCameraInterrupt()
        {
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            Camera camera = Camera.main;
            if (rig == null || camera == null) throw new InvalidOperationException("The fixture's native game-view camera is unavailable.");
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var row = new JObject();
            Record["cameraInterruption"] = row;
            FrameProjectileCamera(rig, Vector3.Lerp(from, to, 0.24f), row);
            if (!(bool)row["cameraMoved"]) throw new InvalidOperationException("The timeout drill did not displace the camera.");
            AttachProjectileReader(Game.Instance.Player.MainCharacter.Value, camera, _ => { }, row);
            yield return Until("the intentional projectile-camera interruption", () => false, 60);
            Expect(false, "the projectile-camera drill reached normal iterator completion");
        }

        private IEnumerator<object> FirearmProjectileCameraRestoreRetry()
        {
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            Camera camera = Camera.main;
            if (rig == null || camera == null) throw new InvalidOperationException("The fixture's native game-view camera is unavailable.");
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var row = new JObject();
            Record["cameraRestoreRetry"] = row;
            FrameProjectileCamera(rig, Vector3.Lerp(from, to, 0.24f), row);
            if (!(bool)row["cameraMoved"]) throw new InvalidOperationException("The restore retry drill did not displace the camera.");
            Action verifyRestoration = restoreProjectileCamera;
            bool firstAttempt = true;
            restoreProjectileCamera = () =>
            {
                if (firstAttempt)
                {
                    firstAttempt = false;
                    row["initialRestoreFailedInIteratorFinally"] = true;
                    throw new InvalidOperationException("intentional first projectile camera restore failure");
                }
                verifyRestoration();
            };
            AttachProjectileReader(Game.Instance.Player.MainCharacter.Value, camera, _ => { }, row);
            try
            {
                yield return GameSeconds(0.3);
            }
            finally
            {
                try { ReleaseProjectileReader(); }
                finally { RestoreProjectileCamera(); }
            }
        }

        private void FrameProjectileCamera(CameraRig rig, Vector3 destination, JObject row)
        {
            Vector3 previous = rig.GetPosition();
            row["cameraBefore"] = ShotGeometry.Point(previous);
            restoreProjectileCamera = () =>
            {
                rig.ScrollToImmediately(previous);
                Vector3 actual = rig.GetPosition();
                row["cameraAfterRestore"] = ShotGeometry.Point(actual);
                bool restored = Vector3.Distance(actual, previous) < 0.01f;
                row["cameraRestored"] = restored;
                if (!restored) throw new InvalidOperationException("The projectile camera did not return to its prior position.");
            };
            rig.ScrollToImmediately(destination);
            Vector3 framed = rig.GetPosition();
            row["cameraWhileFramed"] = ShotGeometry.Point(framed);
            row["cameraMoved"] = Vector3.Distance(previous, framed) >= 0.01f;
        }

        private void RestoreProjectileCamera()
        {
            restoreProjectileCamera?.Invoke();
            restoreProjectileCamera = null;
        }

        private ProjectileLaunchTrace AttachProjectileReader(UnitEntityData actor, Camera camera, Action<string> capture, JObject row)
        {
            activeProjectileTrace = new ProjectileLaunchTrace(actor, camera, capture);
            projectileReaderRecord = row;
            row["readerAttached"] = activeProjectileTrace.Attached;
            if (!(bool)row["readerAttached"]) throw new InvalidOperationException("The native projectile reader was not attached.");
            return activeProjectileTrace;
        }

        private void ReleaseProjectileReader()
        {
            ProjectileLaunchTrace trace = activeProjectileTrace;
            if (trace == null) return;
            trace.Dispose();
            projectileReaderRecord["readerReleased"] = !trace.Attached;
            if (!(bool)projectileReaderRecord["readerReleased"])
                throw new InvalidOperationException("The native projectile reader is still attached.");
            activeProjectileTrace = null;
            projectileReaderRecord = null;
        }

        private IEnumerator<object> FirearmProjectileOrigin()
        {
            Game.Instance.IsPaused = true;
            float clearance = FindProjectileLane(out Vector3 from, out Vector3 to);
            Record["commonLane"] = new JObject
            {
                ["startMeters"] = ShotGeometry.Point(from),
                ["endMeters"] = ShotGeometry.Point(to),
                ["minimumInitialBystanderDistanceMeters"] = clearance
            };
            var observations = new JObject();
            Record["observations"] = observations;
            var routes = new[]
            {
                new { Name = "pistol", Item = Firearm("Pistol"), Firearm = true },
                new { Name = "musket", Item = Firearm("Musket"), Firearm = true },
                new { Name = "native-heavy-crossbow-control", Item = Blueprint<BlueprintItemWeapon>("crossbow"), Firearm = false }
            };
            foreach (var route in routes)
            {
                var row = new JObject();
                observations[route.Name] = row;
                foreach (object wait in ObserveProjectile(route.Name, route.Item, route.Firearm, from, to, row)) yield return wait;
            }
            yield return Until("the requested game screenshots to be written", () => MissingScreenshots() == null, 10);
            Expect(MissingScreenshots() == null, MissingScreenshots());
        }

        private IEnumerable<object> ObserveProjectile(string label, BlueprintItemWeapon item, bool firearm, Vector3 from, Vector3 to, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("ProjectileWitness", from, 1, 20);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            var weapon = Equip(actor, item);
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            Camera camera = Camera.main;
            if (rig == null || camera == null) throw new InvalidOperationException("The fixture's native game-view camera is unavailable.");
            row["weapon"] = item.name;
            row["weaponGuid"] = item.AssetGuid;
            row["control"] = firearm ? "production firearm" : "unmodified native heavy crossbow";
            row["baseAttackBonus"] = actor.Stats.BaseAttackBonus.ModifiedValue;
            row["camera"] = camera.name;
            row["screenPixels"] = new JArray(Screen.width, Screen.height);
            try
            {
                FrameProjectileCamera(rig, Vector3.Lerp(from, to, 0.24f), row);
                yield return GameSeconds(0.5);
                Capture(label + "-before");
                yield return GameSeconds(0.1);
                var trace = AttachProjectileReader(actor, camera, name => Capture(label + "-" + name), row);
                row["launches"] = trace.Launches;
                row["flightFrames"] = trace.Frames;
                var shot = new JObject();
                row["shot"] = shot;
                int before = observer.Shots.Count;
                foreach (object wait in Shoot(actor, target, weapon, 19, shot, firearm, trace.SampleFlight, singleAttack: true))
                    yield return wait;
                trace.SampleFlight();
                bool owningRoll = observer.Shots.Count == before + 1 && trace.FromRoll(observer.Shots[before].Key);
                row["projectileBelongsToCommandRoll"] = owningRoll && (bool?)shot["rollIsTheCommandsOwn"] == true;
                row["readerError"] = trace.Error;
                row["flightCaptureRequests"] = new JArray(trace.CaptureRequests);
                row["displacedFlightSamples"] = new JArray(trace.DisplacedFrames);
                Expect((bool)row["projectileBelongsToCommandRoll"] && trace.Launches.Count == 1,
                    label + ": a unique projectile was not attributable to the native command roll");
                Expect(trace.Error == null && FirearmDecisionObservation.HasFlightExhibit(
                    trace.Frames.Select(frame => (int)frame["sinceLaunchFrames"]), trace.CaptureRequests, trace.DisplacedFrames) &&
                    trace.Launches.Count == 1 && (bool)trace.Launches[0]["viewPresent"], label + ": live projectile view was not captured");
                if (firearm && trace.Launches.Count == 1)
                    Expect(trace.Launches[0]["muzzleWorld"].Type != JTokenType.Null, label + ": no live weapon muzzle was resolved");
            }
            finally
            {
                try { ReleaseProjectileReader(); }
                finally { RestoreProjectileCamera(); }
            }

            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            actor.Dispose();
            target.Dispose();
            spawned.Remove(actor);
            spawned.Remove(target);
        }

        private static float FindProjectileLane(out Vector3 from, out Vector3 to)
        {
            const float length = 5.18f;
            Vector3 anchor = Game.Instance.Player.MainCharacter.Value.Position;
            var bystanders = Game.Instance.State.Units.Where(unit => unit?.View != null).ToArray();
            float best = float.NegativeInfinity;
            from = to = Vector3.zero;
            foreach (float offset in new[] { 5f, 9f, 13f, 17f })
            {
                for (int sector = 0; sector < 12; sector++)
                {
                    float angle = sector * Mathf.PI / 6f;
                    Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 start = ObstacleAnalyzer.GetNearestNode(anchor + radial * offset).clampedPosition;
                    if (!ObstacleAnalyzer.IsPointInsideNavMesh(start)) continue;
                    for (int direction = 0; direction < 8; direction++)
                    {
                        float heading = direction * Mathf.PI / 4f;
                        Vector3 end = start + new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading)) * length;
                        Vector3 reached = ObstacleAnalyzer.TraceAlongNavmesh(start, end);
                        if (new Vector2(reached.x - end.x, reached.z - end.z).magnitude > 0.05f) continue;
                        float clearance = bystanders.Min(unit => Mathf.Min(unit.DistanceTo(start),
                            unit.DistanceTo(Vector3.Lerp(start, reached, 0.5f)), unit.DistanceTo(reached)));
                        if (clearance <= best) continue;
                        best = clearance;
                        from = start;
                        to = reached;
                    }
                }
            }
            if (best < 3f) throw new InvalidOperationException("No walkable projectile lane clears bystanders by three meters.");
            return best;
        }

        private sealed class ProjectileLaunchTrace : IDisposable
        {
            private static ProjectileLaunchTrace active;
            private readonly UnitEntityData actor;
            private readonly Camera camera;
            private readonly Action<string> capture;
            private readonly string id = "KMG.LoaderCompat.ProjectileOrigin." + Guid.NewGuid().ToString("N");
            private readonly MethodInfo method;
            private readonly HarmonyInstance harmony;
            private Projectile projectile;
            private int frameOfLaunch;
            private int lastSample;
            private Vector3 initialViewPosition;
            internal readonly JArray Launches = new JArray();
            internal readonly JArray Frames = new JArray();
            internal readonly List<int> CaptureRequests = new List<int>();
            internal readonly List<int> DisplacedFrames = new List<int>();
            internal string Error { get; private set; }
            internal bool Attached => harmony.GetPatchInfo(method)?.Postfixes.Any(patch => patch.owner == id) == true;

            internal ProjectileLaunchTrace(UnitEntityData actor, Camera camera, Action<string> capture)
            {
                if (active != null) throw new InvalidOperationException("A native projectile reader is already attached.");
                this.actor = actor;
                this.camera = camera;
                this.capture = capture;
                method = typeof(ProjectileController).GetMethod("CreateView", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(Projectile), typeof(Vector3?) }, null);
                if (method == null) throw new MissingMethodException(typeof(ProjectileController).FullName, "CreateView");
                harmony = HarmonyInstance.Create(id);
                try
                {
                    harmony.Patch(method, null, new HarmonyMethod(typeof(ProjectileLaunchTrace)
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
                ProjectileLaunchTrace reader = active;
                if (reader == null || __0 == null || !ReferenceEquals(__0.Launcher, reader.actor)) return;
                try { reader.ReadLaunch(__0); }
                catch (Exception exception) { reader.Error = exception.ToString(); }
            }

            private void ReadLaunch(Projectile launched)
            {
                var model = actor.View.HandsEquipment.GetWeaponModel(false);
                Transform muzzle = model == null ? null : model.GetComponentsInChildren<Transform>(true)
                    .SingleOrDefault(marker => marker.name == "Muzzle");
                Vector3 origin = launched.LaunchPosition;
                Launches.Add(new JObject
                {
                    ["frame"] = Time.frameCount,
                    ["projectileGuid"] = launched.Blueprint.AssetGuid,
                    ["sourceBone"] = launched.Blueprint.SourceBone,
                    ["nativeLaunchWorld"] = ShotGeometry.Point(origin),
                    ["nativeLaunchPixels"] = ShotGeometry.Point(camera.WorldToScreenPoint(origin)),
                    ["weaponModel"] = model == null ? null : model.name,
                    ["muzzleWorld"] = muzzle == null ? null : ShotGeometry.Point(muzzle.position),
                    ["muzzlePixels"] = muzzle == null ? null : ShotGeometry.Point(camera.WorldToScreenPoint(muzzle.position)),
                    ["muzzleToLaunchMeters"] = muzzle == null ? null : (JToken)Vector3.Distance(muzzle.position, origin),
                    ["viewPresent"] = launched.View != null
                });
                if (projectile != null) return;
                projectile = launched;
                initialViewPosition = launched.View == null ? origin : launched.View.transform.position;
                frameOfLaunch = Time.frameCount;
                lastSample = -1;
                SampleFlight();
            }

            internal void SampleFlight()
            {
                if (projectile == null || projectile.View == null || Time.frameCount == lastSample) return;
                int elapsed = Time.frameCount - frameOfLaunch;
                if (elapsed > 6) return;
                lastSample = Time.frameCount;
                var view = projectile.View;
                if (Vector3.Distance(initialViewPosition, view.transform.position) > 0.01f)
                    DisplacedFrames.Add(elapsed);
                Frames.Add(new JObject
                {
                    ["frame"] = Time.frameCount,
                    ["sinceLaunchFrames"] = elapsed,
                    ["viewWorld"] = ShotGeometry.Point(view.transform.position),
                    ["viewPixels"] = ShotGeometry.Point(camera.WorldToScreenPoint(view.transform.position)),
                    ["renderers"] = new JArray(view.GetComponentsInChildren<Renderer>(true).Select(renderer =>
                        new JObject { ["name"] = renderer.name, ["enabled"] = renderer.enabled,
                            ["active"] = renderer.gameObject.activeInHierarchy }))
                });
                if (elapsed <= 3)
                {
                    capture("flight-" + elapsed);
                    CaptureRequests.Add(elapsed);
                }
            }

            internal bool FromRoll(Kingmaker.RuleSystem.Rules.RuleAttackRoll roll)
            {
                return projectile != null && (ReferenceEquals(projectile.AttackRoll, roll) ||
                    (roll.RuleAttackWithWeapon != null && ReferenceEquals(roll.RuleAttackWithWeapon.Projectile, projectile)));
            }

            public void Dispose()
            {
                if (ReferenceEquals(active, this)) active = null;
                harmony.Unpatch(method, HarmonyPatchType.Postfix, id);
            }
        }
    }
}
