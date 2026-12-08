using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.Animation;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Development-only visual experiment (mission Sprint 1 prototype; not proof of production mechanics): the same
    /// dual-pistol full attack is replayed with the two pistol instances' native animation style overridden by a
    /// harness-local postfix on ItemEntityWeapon.GetAnimationStyle, one candidate style at a time, filmed close up from a
    /// fixed three-quarter-front camera. It shows which native clips give a forward-aimed one-handed shot for each hand,
    /// and whether the off-hand action has a clip for that style (a missing clip logs "No animation for weapon style").
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly WeaponAnimationStyle[] SurveyStyles =
        {
            WeaponAnimationStyle.PiercingOneHanded, WeaponAnimationStyle.Fencing, WeaponAnimationStyle.Dagger,
            WeaponAnimationStyle.ThrownStraight, WeaponAnimationStyle.ThrownArc, WeaponAnimationStyle.Sling,
            WeaponAnimationStyle.Crossbow
        };

        private IEnumerator<object> DualPistolStyleSurvey()
        {
            Game.Instance.IsPaused = true;
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            Camera camera = Camera.main;
            if (rig == null || camera == null) throw new InvalidOperationException("The fixture's native game-view camera is unavailable.");
            Vector3 forward = camera.transform.forward;
            var horizontal = new Vector3(forward.x, 0f, forward.z).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, horizontal).normalized;
            var views = new[]
            {
                new { Name = "profile", Heading = right },
                new { Name = "front", Heading = (-horizontal + right).normalized }
            };
            var named = ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(DuelistsRebuttalGuid);
            if (named == null) throw new InvalidOperationException("The named pistol Duelist's Rebuttal is not registered.");

            CameraZoom zoom = rig.CameraZoom;
            CountingGuard fix = Game.Instance.CameraController == null ? null : Game.Instance.CameraController.FixCamera;
            FieldInfo[] zoomFields = new[] { "m_PlayerScrollPosition", "m_GameScrollPosition", "m_ScrollPosition", "m_SmoothScrollPosition" }
                .Select(n => typeof(CameraZoom).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic)).ToArray();
            if (zoom == null || fix == null || zoomFields.Any(f => f == null))
                throw new InvalidOperationException("The native camera zoom or FixCamera guard is unavailable.");
            object[] zoomBefore = zoomFields.Select(f => f.GetValue(zoom)).ToArray();
            float fovBefore = camera.fieldOfView;
            Vector3 cameraBefore = rig.GetPosition();
            var styles = new JObject();
            Record["styles"] = styles;
            StyleOverride overrides = null;
            var silenced = SilenceOthers();
            try
            {
                fix.Value = true;
                zoom.ForceSetZoomValue(1f);
                overrides = new StyleOverride();
                Record["styleOverrideAttached"] = overrides.Attached;
                Expect(overrides.Attached, "the harness-local animation style override was not attached");
                foreach (var view in views)
                {
                    if (!FindHeadedLane(view.Heading, 5.18f, out Vector3 from, out Vector3 to))
                        throw new InvalidOperationException("No walkable " + view.Name + " lane clears bystanders by three meters.");
                    Record[view.Name + "Lane"] = new JObject { ["start"] = ShotGeometry.Point(from), ["end"] = ShotGeometry.Point(to), ["heading"] = ShotGeometry.Point(view.Heading) };
                    foreach (WeaponAnimationStyle style in SurveyStyles)
                    {
                        rig.ScrollToImmediately(Vector3.Lerp(from, to, 0.12f));
                        var row = new JObject();
                        styles[view.Name + "-" + style] = row;
                        foreach (object wait in SurveyStyle(view.Name + "-" + style, style, overrides, Firearm("Pistol"), named, from, to, camera, row)) yield return wait;
                    }
                }
            }
            finally
            {
                Restore(silenced);
                try { overrides?.Dispose(); }
                finally
                {
                    fix.Value = false;
                    for (int i = 0; i < zoomFields.Length; i++) zoomFields[i].SetValue(zoom, zoomBefore[i]);
                    camera.fieldOfView = fovBefore;
                    rig.ScrollToImmediately(cameraBefore);
                    Record["cameraRestored"] = Vector3.Distance(rig.GetPosition(), cameraBefore) < 0.01f;
                    Record["styleOverrideReleased"] = overrides == null || !overrides.Attached;
                }
            }
            yield return Until("the requested game screenshots to be written", () => MissingScreenshots() == null, 90);
            Expect(MissingScreenshots() == null, MissingScreenshots());
        }

        private IEnumerable<object> SurveyStyle(string name, WeaponAnimationStyle style, StyleOverride overrides, BlueprintItemWeapon primaryBlueprint,
            BlueprintItemWeapon secondaryBlueprint, Vector3 from, Vector3 to, Camera camera, JObject row)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("StyleWitness", from, 1, 20);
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
            overrides.Set(style, primary, secondary);
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            LoadRound(primary);
            LoadRound(secondary);
            string label = "style-" + name;
            row["reportedPrimaryStyle"] = primary.GetAnimationStyle().ToString();
            row["reportedSecondaryStyle"] = secondary.GetAnimationStyle().ToString();
            row["fov"] = Math.Round(camera.fieldOfView, 2);
            try
            {
                actor.CombatState.JoinCombat();
                yield return GameSeconds(1.2);
                Capture(label + "-idle");
                yield return GameSeconds(0.1);
                int before = observer.Shots.Count;
                QueueNatural(19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.Commands.InterruptAll(true);
                var command = new UnitAttack(target);
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                int frame = 0, shots = 0;
                double started = Now();
                var frames = new List<string>();
                var rollCaptures = new JArray();
                int seenRolls = before;
                yield return Until(label + " attack command to end", () =>
                {
                    while (observer.Shots.Count > seenRolls)
                    {
                        rollCaptures.Add(new JObject { ["hand"] = Hand(actor, observer.Shots[seenRolls].Key.Weapon), ["captureIndex"] = shots, ["frame"] = Time.frameCount });
                        seenRolls++;
                    }
                    if (frame++ % 2 == 0 && shots < 60)
                    {
                        string capture = label + "-f" + (shots++).ToString("00");
                        Capture(capture);
                        frames.Add(capture);
                    }
                    return command.IsFinished || Now() >= started + 8d;
                }, 60);
                row["rollAtCapture"] = rollCaptures;
                CancelNatural();
                row["commandResult"] = command.Result.ToString();
                row["frames"] = new JArray(frames);
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(shot => new JObject
                {
                    ["hand"] = Hand(actor, shot.Key.Weapon), ["result"] = shot.Key.Result.ToString()
                }));
                row["loadedAfter"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
                yield return GameSeconds(0.4);
            }
            finally
            {
                overrides.Clear();
            }
            observer.Shooters.Remove(actor);
            observer.Units.Remove(actor);
            observer.Units.Remove(target);
            RemoveWitness(actor);
            RemoveWitness(target);
            spawned.Remove(actor);
            spawned.Remove(target);
            yield return GameSeconds(0.3);
        }

        private static bool FindHeadedLane(Vector3 heading, float length, out Vector3 from, out Vector3 to)
        {
            Vector3 anchor = Game.Instance.Player.MainCharacter.Value.Position;
            var bystanders = Game.Instance.State.Units.Where(unit => unit?.View != null).ToArray();
            float best = float.NegativeInfinity;
            from = to = Vector3.zero;
            foreach (float offset in new[] { 5f, 9f, 13f, 17f })
            {
                for (int sector = 0; sector < 12; sector++)
                {
                    float angle = sector * Mathf.PI / 6f;
                    Vector3 start = ObstacleAnalyzer.GetNearestNode(anchor + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * offset).clampedPosition;
                    if (!ObstacleAnalyzer.IsPointInsideNavMesh(start)) continue;
                    Vector3 end = start + heading * length;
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
            return best >= 3f;
        }

        /// <summary>Harness-local postfix: reports the chosen style for exactly the two surveyed pistol instances.</summary>
        private sealed class StyleOverride : IDisposable
        {
            private static StyleOverride active;
            private readonly string id = "KMG.LoaderCompat.DualPistolStyle." + Guid.NewGuid().ToString("N");
            private readonly HarmonyInstance harmony;
            private readonly MethodInfo method;
            private readonly HashSet<ItemEntityWeapon> items = new HashSet<ItemEntityWeapon>();
            private WeaponAnimationStyle style;
            internal bool Attached => harmony.GetPatchInfo(method)?.Postfixes.Any(patch => patch.owner == id) == true;

            internal StyleOverride()
            {
                if (active != null) throw new InvalidOperationException("A style override is already attached.");
                method = typeof(ItemEntityWeapon).GetMethod("GetAnimationStyle", BindingFlags.Instance | BindingFlags.Public);
                if (method == null) throw new MissingMethodException(typeof(ItemEntityWeapon).FullName, "GetAnimationStyle");
                harmony = HarmonyInstance.Create(id);
                try
                {
                    harmony.Patch(method, null, new HarmonyMethod(typeof(StyleOverride).GetMethod(nameof(After), BindingFlags.Static | BindingFlags.NonPublic)));
                    active = this;
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            internal void Set(WeaponAnimationStyle value, params ItemEntityWeapon[] weapons)
            {
                style = value;
                items.Clear();
                foreach (ItemEntityWeapon weapon in weapons) items.Add(weapon);
            }

            internal void Clear() => items.Clear();

            private static void After(ItemEntityWeapon __instance, ref WeaponAnimationStyle __result)
            {
                StyleOverride current = active;
                if (current != null && current.items.Contains(__instance)) __result = current.style;
            }

            public void Dispose()
            {
                if (ReferenceEquals(active, this)) active = null;
                items.Clear();
                harmony.Unpatch(method, HarmonyPatchType.Postfix, id);
            }
        }
    }
}
