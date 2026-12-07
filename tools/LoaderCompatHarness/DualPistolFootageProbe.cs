using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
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
    /// camera, a native light-crossbow comparison, and a single-pistol regression shot; from round 4 also gameplay-camera
    /// clips of a miss, a single pistol, the Small rig, the named pair, a target turned away and side-on, a moving target,
    /// a move before the attack and an off-hand draw before it. Each clip records its attack rolls (hand, natural, sequence),
    /// projectile launches, per-launch flight samples, the damage events and the product's firing-sound posts. The harness
    /// reads; the product decides.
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
            /// <summary>Wall-clock UTC and engine frame of every captured frame, to align separately recorded audio.</summary>
            internal readonly JArray FrameTimes = new JArray();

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
                File.WriteAllBytes(Path.Combine(directory, "frame-" + Frames.ToString("0000") + ".jpg"), jpg);
                FrameTimes.Add(new JObject { ["index"] = Frames, ["unityFrame"] = Time.frameCount, ["utc"] = DateTime.UtcNow.ToString("o") });
                Frames++;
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
                foreach (object w in FootageClip("small-rig-dual-full-closeup", root, from, to, dual: true, closeUp: true, firearm: true, clips, rigGuid: SmallRigUnitGuid)) yield return w;
                foreach (object w in FootageClip("named-pair-dual-full-closeup", root, from, to, dual: true, closeUp: true, firearm: true, clips, primaryGuid: TheLastWordGuid)) yield return w;
                // Round 4 (R1-F19): every case at the ordinary gameplay camera, each discharge followed through its hidden
                // flight (per-launch flight samples) to the recorded hit or miss and its damage event.
                foreach (object w in FootageClip("dual-full-gameplay-miss", root, from, to, dual: true, closeUp: false, firearm: true, clips, miss: true)) yield return w;
                foreach (object w in FootageClip("single-pistol-gameplay-camera", root, from, to, dual: false, closeUp: false, firearm: true, clips)) yield return w;
                foreach (object w in FootageClip("small-rig-dual-full-gameplay-camera", root, from, to, dual: true, closeUp: false, firearm: true, clips, rigGuid: SmallRigUnitGuid)) yield return w;
                foreach (object w in FootageClip("named-pair-dual-full-gameplay-camera", root, from, to, dual: true, closeUp: false, firearm: true, clips, primaryGuid: TheLastWordGuid)) yield return w;
                foreach (object w in FootageClip("dual-full-target-turned-away", root, from, to, dual: true, closeUp: false, firearm: true, clips, targetTurnDegrees: 180f)) yield return w;
                foreach (object w in FootageClip("dual-full-target-side-on", root, from, to, dual: true, closeUp: false, firearm: true, clips, targetTurnDegrees: 90f)) yield return w;
                foreach (object w in FootageClip("dual-full-moving-target", root, from, to, dual: true, closeUp: false, firearm: true, clips, movingTarget: true)) yield return w;
                foreach (object w in FootageClip("dual-full-after-actor-move", root, from, to, dual: true, closeUp: false, firearm: true, clips, actorMovesFirst: true)) yield return w;
                foreach (object w in FootageClip("off-hand-draw-then-dual-full", root, from, to, dual: true, closeUp: false, firearm: true, clips, drawOffHand: true)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private const string SmallRigUnitGuid = "77c11edb92ce0fd408ad96b40fd27121"; // native Linzi companion (small body)
        private const string TheLastWordGuid = "0d31f794ba294c1e834af44f918f6721";

        /// <summary>A disposable copy of a native companion unit (its body rig), levelled as a Gunslinger like the default witness.</summary>
        private UnitEntityData RigGunslinger(string label, Vector3 position, string unitGuid)
        {
            BlueprintUnit clone = UnityEngine.Object.Instantiate(ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(unitGuid));
            clone.name = "KmgLoaderCompat_" + label + "_" + (++unitIndex);
            clones.Add(clone);
            UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(clone, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            if (unit == null || unit.View == null) throw new InvalidOperationException("the game did not spawn a live " + label);
            spawned.Add(unit);
            unit.Descriptor.State.Immortality.Retain();
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            observer.Units.Add(unit);
            unit.Descriptor.Stats.Dexterity.BaseValue = 18;
            unit.Descriptor.Stats.Wisdom.BaseValue = 20;
            if (unit.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>("class")) == 0)
                Level(unit, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            unit.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 100);
            return unit;
        }

        private IEnumerable<object> FootageClip(string name, string root, Vector3 from, Vector3 to, bool dual, bool closeUp, bool firearm, JObject clips,
            string rigGuid = null, string primaryGuid = null, bool miss = false, float targetTurnDegrees = 0f, bool movingTarget = false,
            bool actorMovesFirst = false, bool drawOffHand = false)
        {
            Game.Instance.IsPaused = true;
            var row = new JObject();
            clips[name] = row;
            UnitEntityData actor = rigGuid == null ? Gunslinger("Footage", from, 1, 20) : RigGunslinger("FootageRig", from, rigGuid);
            row["rig"] = actor.Blueprint.name;
            row["rigSize"] = actor.Descriptor.State.Size.ToString();
            UnitEntityData target = SpawnHostile(actor, to);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            target.IsBrainActive = false;
            if (!movingTarget) target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            if (miss)
            {
                // A miss: no attack bonus, the target's touch AC raised by a dodge bonus, and natural 2 forced on the first
                // shot (outside the loose-ammunition misfire range); later shots roll freely and are recorded as rolled.
                actor.Stats.AdditionalAttackBonus.BaseValue = 0;
                target.Stats.AC.AddModifier(60, (GameLogicComponent)null, ModifierDescriptor.Dodge);
                row["fixture"] = "miss: attack bonus 0, target +60 dodge AC, first natural forced to 2";
            }
            if (targetTurnDegrees != 0f)
            {
                float facingActor = Quaternion.LookRotation(from - to).eulerAngles.y;
                target.Orientation = facingActor + targetTurnDegrees;
                row["targetTurnFromFacingActorDegrees"] = targetTurnDegrees;
            }
            observer.Shooters.Add(actor);
            ItemEntityWeapon primary = Equip(actor, !firearm ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid)
                : primaryGuid != null ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(primaryGuid) : Firearm("Pistol"));
            row["primaryItem"] = primary.Blueprint.name;
            ItemEntityWeapon secondary = null;
            if (dual)
            {
                secondary = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(DuelistsRebuttalGuid));
                // Drawn during the recording instead (an equipment transition on camera).
                if (!drawOffHand) actor.Body.SecondaryHand.InsertItem(secondary);
            }
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            if (firearm) SetRounds(primary, true);
            if (secondary != null && !drawOffHand) SetRounds(secondary, true);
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
                row["flightFrames"] = trace.Frames;
                recorder = new FrameRecorder(Camera.main, Path.Combine(root, name));
                for (int i = 0; i < 15; i++) { recorder.Capture(); yield return null; }
                int before = observer.Shots.Count;
                int damageBefore = observer.Damage.Count;
                int clipStartFrame = Time.frameCount;
                if (actorMovesFirst)
                {
                    // The actor walks 1.5 m up the lane on camera, then attacks.
                    Vector3 step = from + (to - from).normalized * 1.5f;
                    var move = new UnitMoveTo(step, 0.3f);
                    actor.Commands.Run(move);
                    yield return Until(name + " move", () => { recorder.Capture(); return move.IsFinished || recorder.Frames > 150; }, 30);
                    row["actorMove"] = new JObject { ["result"] = move.Result.ToString(), ["movedMeters"] = Math.Round(Vector3.Distance(from, actor.Position), 2) };
                }
                if (drawOffHand)
                {
                    // The off-hand pistol is drawn on camera, then the full attack.
                    actor.Body.SecondaryHand.InsertItem(secondary);
                    actor.View.HandsEquipment.UpdateAll();
                    SetRounds(secondary, true);
                    for (int i = 0; i < 45; i++) { recorder.Capture(); yield return null; }
                    row["offHandDrawn"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeItem, secondary);
                    row["secondaryStyle"] = secondary.GetAnimationStyle().ToString();
                }
                if (firearm) QueueNatural(miss ? 2 : 19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var command = new UnitAttack(target) { IsSingleAttack = !dual };
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                if (movingTarget)
                {
                    // The target walks across the lane while the shots are made.
                    Vector3 across = Vector3.Cross(Vector3.up, (to - from).normalized) * 3f;
                    target.Commands.Run(new UnitMoveTo(to + across, 0.3f));
                    row["targetStart"] = ShotGeometry.Point(target.Position);
                }
                int frames = 0;
                yield return Until(name + " attack", () =>
                {
                    trace.SampleFlight();
                    recorder.Capture();
                    return (command.IsFinished && ++frames > 25) || recorder.Frames > 300;
                }, 60);
                CancelNatural();
                row["commandResult"] = command.Result.ToString();
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString(), ["natural"] = (int)s.Key.Roll,
                    ["sequence"] = s.Value["sequence"], ["gameSeconds"] = s.Value["gameSeconds"]
                }));
                // The damage each hit dealt, in the same sequence numbering as the rolls.
                row["damageEvents"] = new JArray(observer.Damage.Skip(damageBefore).Select(d => new JObject
                {
                    ["sequence"] = d["sequence"], ["gameSeconds"] = d["gameSeconds"], ["source"] = d["source"], ["target"] = d["target"],
                    ["fromShooter"] = d["fromShooter"], ["hasAttackRoll"] = d["hasAttackRoll"], ["amount"] = d["amount"]
                }));
                if (movingTarget) row["targetEnd"] = ShotGeometry.Point(target.Position);
                row["frames"] = recorder.Frames;
                // Accepted posts only (non-zero Wwise playing IDs); attempts are recorded separately.
                row["dischargeAttempts"] = attempts("ordinary-attack") - attemptsBefore;
                row["dischargePostsAccepted"] = accepted("ordinary-attack") - acceptedBefore;
                row["lastDischargeEmitter"] = Convert.ToString(soundRuntime.GetProperty("LastEmitter", Any).GetValue(null, null));
                row["lastDischargePlayingId"] = Convert.ToString(soundRuntime.GetProperty("LastPlayingId", Any).GetValue(null, null));
                // Every discharge post during the clip, per shot: source, firing item, emitter, playing ID, engine frame, UTC.
                var posts = new JArray();
                foreach (object post in (Array)soundRuntime.GetProperty("RecentPosts", Any).GetValue(null, null))
                {
                    int frame = (int)Member(post, "Frame");
                    if (frame < clipStartFrame) continue;
                    posts.Add(new JObject { ["source"] = (string)Member(post, "Source"), ["item"] = (string)Member(post, "Item"),
                        ["emitter"] = (string)Member(post, "Emitter"), ["playingId"] = Convert.ToString(Member(post, "PlayingId")),
                        ["fault"] = (string)Member(post, "Fault"), ["unityFrame"] = frame, ["utc"] = (string)Member(post, "Utc") });
                }
                row["dischargePosts"] = posts;
                File.WriteAllText(Path.Combine(Path.Combine(root, name), "frame-times.json"), recorder.FrameTimes.ToString());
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
