using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Footage for owner review: numbered JPEG frames rendered from the game camera at a fixed 30 frames per game second
    /// (Time.captureFramerate), encoded to video offline. Clips: a dual full attack close up and at the ordinary gameplay
    /// camera, a native light-crossbow comparison, and a single-pistol regression shot. Each clip records its attack
    /// rolls (hand), projectile launches and the product's firing-sound posts. The harness reads; the product decides.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const int FootageWidth = 960, FootageHeight = 540;

        private sealed class FrameRecorder : IDisposable
        {
            private readonly Camera camera;
            private readonly string directory;
            private readonly RenderTexture texture;
            private readonly Texture2D pixels;
            private readonly MethodInfo encode;
            private readonly int priorCapture;
            internal int Frames { get; private set; }

            internal FrameRecorder(Camera camera, string directory)
            {
                this.camera = camera;
                this.directory = directory;
                Directory.CreateDirectory(directory);
                texture = new RenderTexture(FootageWidth, FootageHeight, 24, RenderTextureFormat.ARGB32);
                pixels = new Texture2D(FootageWidth, FootageHeight, TextureFormat.RGB24, false, false);
                encode = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true)
                    .GetMethod("EncodeToJPG", new[] { typeof(Texture2D), typeof(int) });
                priorCapture = Time.captureFramerate;
                Time.captureFramerate = 30;
            }

            internal void Capture()
            {
                RenderTexture target = camera.targetTexture, active = RenderTexture.active;
                try
                {
                    camera.targetTexture = texture;
                    camera.Render();
                    RenderTexture.active = texture;
                    pixels.ReadPixels(new Rect(0, 0, FootageWidth, FootageHeight), 0, 0);
                    pixels.Apply(false);
                }
                finally
                {
                    camera.targetTexture = target;
                    RenderTexture.active = active;
                }
                byte[] jpg = (byte[])encode.Invoke(null, new object[] { pixels, 90 });
                File.WriteAllBytes(Path.Combine(directory, "frame-" + (Frames++).ToString("0000") + ".jpg"), jpg);
            }

            public void Dispose()
            {
                Time.captureFramerate = priorCapture;
                UnityEngine.Object.Destroy(texture);
                UnityEngine.Object.Destroy(pixels);
            }
        }

        private IEnumerator<object> DualPistolFootage()
        {
            Game.Instance.IsPaused = true;
            float clearance = FindProjectileLane(out Vector3 from, out Vector3 to);
            Record["lane"] = new JObject { ["start"] = ShotGeometry.Point(from), ["end"] = ShotGeometry.Point(to), ["clearance"] = clearance };
            string root = Path.Combine(evidenceDirectory, "footage");
            var clips = new JObject();
            Record["clips"] = clips;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in FootageClip("dual-full-closeup", root, from, to, dual: true, closeUp: true, firearm: true, clips)) yield return w;
                foreach (object w in FootageClip("dual-full-gameplay-camera", root, from, to, dual: true, closeUp: false, firearm: true, clips)) yield return w;
                foreach (object w in FootageClip("single-pistol-closeup", root, from, to, dual: false, closeUp: true, firearm: true, clips)) yield return w;
                foreach (object w in FootageClip("native-light-crossbow-closeup", root, from, to, dual: false, closeUp: true, firearm: false, clips)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> FootageClip(string name, string root, Vector3 from, Vector3 to, bool dual, bool closeUp, bool firearm, JObject clips)
        {
            Game.Instance.IsPaused = true;
            var row = new JObject();
            clips[name] = row;
            UnitEntityData actor = Gunslinger("Footage", from, 1, 20);
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            observer.Shooters.Add(actor);
            ItemEntityWeapon primary = Equip(actor, firearm ? Firearm("Pistol")
                : ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid));
            ItemEntityWeapon secondary = null;
            if (dual)
            {
                secondary = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(DuelistsRebuttalGuid));
                actor.Body.SecondaryHand.InsertItem(secondary);
            }
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            if (firearm) SetRounds(primary, true);
            if (secondary != null) SetRounds(secondary, true);
            row["primary"] = primary.Blueprint.name;
            row["secondary"] = secondary == null ? null : secondary.Blueprint.name;
            row["primaryStyle"] = primary.GetAnimationStyle().ToString();
            row["secondaryStyle"] = secondary == null ? null : secondary.GetAnimationStyle().ToString();
            Action restoreCamera = null;
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            Vector3 cameraBefore = rig.GetPosition();
            DualProjectileTrace trace = null;
            FrameRecorder recorder = null;
            Type soundRuntime = Product("KingmakerGunslinger.Audio.FirearmSoundRuntime");
            Func<string, long> attempts = source => Convert.ToInt64(soundRuntime.GetMethod("GetCommittedDischargeAttempts", Any).Invoke(null, new object[] { source }));
            Func<string, long> accepted = source => Convert.ToInt64(soundRuntime.GetMethod("GetAcceptedDischargePosts", Any).Invoke(null, new object[] { source }));
            long attemptsBefore = attempts("ordinary-attack"), acceptedBefore = accepted("ordinary-attack");
            try
            {
                if (closeUp) restoreCamera = CloseUp(actor, row);
                else
                {
                    rig.ScrollToImmediately(Vector3.Lerp(from, to, 0.3f));
                    restoreCamera = () => rig.ScrollToImmediately(cameraBefore);
                    row["camera"] = "fixture gameplay rotation and zoom, scrolled to the lane";
                }
                Fight(actor, target);
                yield return GameSeconds(1.0);
                trace = new DualProjectileTrace(actor, Camera.main, _ => { });
                row["launches"] = trace.Launches;
                recorder = new FrameRecorder(Camera.main, Path.Combine(root, name));
                for (int i = 0; i < 15; i++) { recorder.Capture(); yield return null; }
                int before = observer.Shots.Count;
                if (firearm) QueueNatural(19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target) { IsSingleAttack = !dual };
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                int frames = 0;
                yield return Until(name + " attack", () =>
                {
                    trace.SampleFlight();
                    recorder.Capture();
                    return (command.IsFinished && ++frames > 25) || recorder.Frames > 300;
                }, 60);
                CancelNatural();
                row["commandResult"] = command.Result.ToString();
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
                row["frames"] = recorder.Frames;
                // Accepted posts only (non-zero Wwise playing IDs); attempts are recorded separately.
                row["dischargeAttempts"] = attempts("ordinary-attack") - attemptsBefore;
                row["dischargePostsAccepted"] = accepted("ordinary-attack") - acceptedBefore;
                row["lastDischargeEmitter"] = Convert.ToString(soundRuntime.GetProperty("LastEmitter", Any).GetValue(null, null));
                row["lastDischargePlayingId"] = Convert.ToString(soundRuntime.GetProperty("LastPlayingId", Any).GetValue(null, null));
                row["framesPerGameSecond"] = 30;
                row["directory"] = Path.Combine(root, name);
            }
            finally
            {
                CancelNatural();
                recorder?.Dispose();
                trace?.Dispose();
                restoreCamera?.Invoke();
            }
            ReleaseWitness(actor, target);
        }
    }
}
