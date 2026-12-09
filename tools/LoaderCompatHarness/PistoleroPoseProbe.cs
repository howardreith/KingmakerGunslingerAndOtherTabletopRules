using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Kingmaker.View.Equipment;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, Sprint 3: the held pistol's pose by hand. Census of the native per-hand offsets
    /// (EquipmentOffsets m_MainHand / m_OffHand) on native one-handed weapon prefabs and on the project pistol prefab; then,
    /// for a female Human custom-character rig and the Small rig, the pistol off hand alone, main hand alone and both: the
    /// attached bone, the world grip and muzzle markers against the hand and the character's facing, idle in combat and at
    /// the attack roll, close-up stills from the front and the side, and the native inventory doll stills. The harness reads
    /// and photographs; the product decides.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly string[] NativeOneHandedProbeNames =
        {
            "StandardDagger", "StandardShortSword", "StandardRapier", "StandardLongsword", "StandardLightHammer",
            "StandardKukri", "StandardHandaxe", "StandardLightMace", "StandardSickle"
        };

        private IEnumerator<object> PistoleroPoseSurvey()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["poseSurvey"] = rows;
            rows["prefabOffsets"] = PrefabOffsetCensus();
            string root = Path.Combine(evidenceDirectory, "pose");
            Directory.CreateDirectory(root);
            var silenced = SilenceOthers();
            try
            {
                var human = Game.Instance.BlueprintRoot.Progression.CharacterRaces.FirstOrDefault(r => r != null && r.name == "HumanRace");
                foreach (string config in new[] { "off-only", "main-only", "dual" })
                {
                    string key = "female-human-" + config;
                    foreach (object w in Round2Step(key, rows, () => PoseCase(key, rows, root, from, to, config,
                        at => DollGunslinger("PoseHuman", at, human, Kingmaker.Blueprints.Gender.Female)))) yield return w;
                }
                foreach (string config in new[] { "off-only", "main-only", "dual" })
                {
                    string key = "small-rig-" + config;
                    foreach (object w in Round2Step(key, rows, () => PoseCase(key, rows, root, from, to, config,
                        at => RigGunslinger("PoseSmall", at, SmallRigUnitGuid)))) yield return w;
                }
                foreach (object w in Round2Step("inventory-female-human", rows, () => PoseInventory(rows, root, human))) yield return w;
                foreach (object w in Round2Step("clip-female-human", rows, () => PoseClip(rows, root, from, to,
                    at => DollGunslinger("PoseClip", at, human, Kingmaker.Blueprints.Gender.Female), "female-human"))) yield return w;
                foreach (object w in Round2Step("clip-small-rig", rows, () => PoseClip(rows, root, from, to,
                    at => RigGunslinger("PoseClipSmall", at, SmallRigUnitGuid), "small-rig"))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private static JObject PrefabOffsetCensus()
        {
            var census = new JObject();
            var weapons = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>()
                .Where(b => b != null && NativeOneHandedProbeNames.Contains(b.name)).ToList();
            weapons.Add(Firearm("Pistol"));
            foreach (BlueprintItemWeapon weapon in weapons)
            {
                if (weapon == null || census[weapon.name] != null) continue;
                var parameters = weapon.VisualParameters;
                GameObject model = parameters == null ? null : parameters.Model;
                var offsets = model == null ? null : model.GetComponent<EquipmentOffsets>();
                census[weapon.name] = new JObject
                {
                    ["model"] = model == null ? null : model.name,
                    ["style"] = parameters == null ? null : parameters.AnimStyle.ToString(),
                    ["isBow"] = parameters != null && parameters.IsBow,
                    ["hasOffsets"] = offsets != null,
                    ["mainHand"] = offsets == null ? null : OffsetRow(offsets.m_MainHand),
                    ["offHand"] = offsets == null ? null : OffsetRow(offsets.m_OffHand),
                    ["slotOffsets"] = offsets == null || offsets.m_SlotOffsets == null ? null : (JToken)offsets.m_SlotOffsets.Length
                };
            }
            return census;
        }

        private static JToken OffsetRow(EquipmentOffsets.Offsets value)
        {
            if (value == null) return null;
            return new JObject { ["position"] = Vec(value.Position), ["rotation"] = Vec(value.Rotation) };
        }

        private static JArray Vec(Vector3 value)
        {
            return new JArray(Math.Round(value.x, 4), Math.Round(value.y, 4), Math.Round(value.z, 4));
        }

        private IEnumerable<object> PoseCase(string key, JObject rows, string root, Vector3 from, Vector3 to, string config,
            Func<Vector3, UnitEntityData> make)
        {
            var row = new JObject();
            rows[key] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = make(from);
            row["rig"] = new JObject
            {
                ["blueprint"] = actor.Blueprint.name, ["race"] = actor.Descriptor.Progression.Race == null ? null : actor.Descriptor.Progression.Race.name,
                ["gender"] = actor.Descriptor.Gender.ToString(), ["size"] = actor.Descriptor.State.Size.ToString(),
                ["skeleton"] = actor.View == null || actor.View.CharacterAvatar == null || actor.View.CharacterAvatar.Skeleton == null
                    ? null : actor.View.CharacterAvatar.Skeleton.name
            };
            UnitEntityData target = SpawnHostile(actor, to);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem(false);
            if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
            ItemEntityWeapon main = config == "off-only" ? null : new ItemEntityWeapon(Firearm("Pistol"));
            ItemEntityWeapon off = config == "main-only" ? null : new ItemEntityWeapon(Firearm("Pistol"));
            if (main != null) actor.Body.PrimaryHand.InsertItem(main);
            if (off != null) actor.Body.SecondaryHand.InsertItem(off);
            actor.View.HandsEquipment.UpdateAll();
            if (main != null) SetRounds(main, true);
            if (off != null) SetRounds(off, true);
            observer.Shooters.Add(actor);
            Action restoreCamera = null;
            try
            {
                restoreCamera = CloseUp(actor, row);
                NarrowCamera(actor);
                Fight(actor, target);
                actor.View.HandsEquipment.ForceSwitch(true);
                actor.Orientation = Quaternion.LookRotation(to - from).eulerAngles.y;
                yield return GameSeconds(1.2);
                row["idleFront"] = MeasurePose(actor);
                var closeStills = new JArray();
                row["closeStills"] = closeStills;
                SideStills(actor, "pose-close-" + key, closeStills);
                NarrowCamera(actor);
                foreach (object w in CaptureNamed(new JArray(), "pose-" + key + "-front")) yield return w;
                float facing = actor.Orientation;
                actor.Orientation = facing + 90f;
                yield return GameSeconds(0.6);
                row["idleSide"] = MeasurePose(actor);
                NarrowCamera(actor);
                foreach (object w in CaptureNamed(new JArray(), "pose-" + key + "-side")) yield return w;
                actor.Orientation = facing;
                yield return GameSeconds(0.6);
                // One attack: the markers are read when the firing hand's attack roll resolves.
                var atRoll = new JArray();
                int before = observer.Shots.Count;
                QueueNatural(19);
                actor.CombatState.Cooldown.StandardAction = 0f;
                var command = new UnitAttack(target) { IsSingleAttack = config != "dual" };
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                Game.Instance.IsPaused = false;
                double started = Now();
                yield return Until(key + " attack", () =>
                {
                    while (observer.Shots.Count > before + atRoll.Count)
                    {
                        var shot = observer.Shots[before + atRoll.Count];
                        atRoll.Add(new JObject { ["hand"] = Hand(actor, shot.Key.Weapon), ["pose"] = MeasurePose(actor) });
                    }
                    return command.IsFinished || Now() > started + 8;
                }, 30);
                Game.Instance.IsPaused = true;
                row["atAttackRoll"] = atRoll;
                if (off != null)
                {
                    // The product's applied off-hand offset is measured as found ("asApplied"); the earlier survey's candidate
                    // corrections are kept for comparison (absolute local rotations on the live off-hand model).
                    var candidates = new JObject();
                    row["offHandCandidates"] = candidates;
                    WeaponSet set = actor.View.HandsEquipment.GetSelectedWeaponSet();
                    GameObject model = set == null || set.OffHand == null ? null : set.OffHand.VisualModel;
                    if (model != null)
                    {
                        Quaternion originalRotation = model.transform.localRotation;
                        Vector3 originalPosition = model.transform.localPosition;
                        foreach (var candidate in new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 180f, 0f), new Vector3(180f, 0f, 0f),
                            new Vector3(0f, 0f, 180f), new Vector3(180f, 180f, 0f), new Vector3(0f, 180f, 180f) })
                        {
                            string name = candidate.x + "_" + candidate.y + "_" + candidate.z;
                            model.transform.localRotation = Quaternion.Euler(candidate);
                            model.transform.localPosition = Vector3.zero;
                            yield return null;
                            candidates[name] = MeasurePose(actor);
                            foreach (object w in CaptureNamed(new JArray(), "pose-" + key + "-off-candidate-" + name)) yield return w;
                            // Comparable close stills of the released pose (identity, before) and the applied offset (after).
                            if (name == "0_0_0" || name == "0_0_180")
                            {
                                var compare = new JArray();
                                candidates[name]["closeStills"] = compare;
                                SideStills(actor, "pose-compare-" + key + (name == "0_0_0" ? "-before" : "-after"), compare);
                            }
                        }
                        model.transform.localRotation = originalRotation;
                        model.transform.localPosition = originalPosition;
                    }
                }
            }
            finally
            {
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

        /// <summary>
        /// A dedicated render camera beside the actor (a copy of the game camera's settings, not the game camera, whose
        /// controller resets zoom and field of view): degrees 0 is in front of the actor, -90 its left (off-hand) side,
        /// +90 its right side. Height and distance follow the rig's size.
        /// </summary>
        private sealed class SideCamera : IDisposable
        {
            private readonly GameObject _object;
            internal readonly Camera Camera;

            internal SideCamera()
            {
                _object = new GameObject("KMG_PistoleroPoseCamera");
                Camera = _object.AddComponent<Camera>();
                if (Camera.main != null) Camera.CopyFrom(Camera.main);
                Camera.enabled = false;
                Camera.fieldOfView = 30f;
                Camera.nearClipPlane = 0.05f;
            }

            internal void Aim(UnitEntityData actor, float degrees)
            {
                bool small = actor.Descriptor.State.Size <= Kingmaker.Enums.Size.Small;
                float height = small ? 0.45f : 1.0f, distance = small ? 1.4f : 2.4f;
                Vector3 direction = Quaternion.Euler(0f, actor.Orientation + degrees, 0f) * Vector3.forward;
                Vector3 focus = actor.Position + Vector3.up * height;
                _object.transform.position = focus + direction * distance + Vector3.up * (height * 0.25f);
                _object.transform.LookAt(focus);
            }

            /// <summary>Directly above the actor, looking down, the actor's facing toward the top of the picture.</summary>
            internal void AimAbove(UnitEntityData actor)
            {
                bool small = actor.Descriptor.State.Size <= Kingmaker.Enums.Size.Small;
                float height = small ? 0.45f : 1.0f, distance = small ? 1.6f : 2.6f;
                Vector3 forward = Quaternion.Euler(0f, actor.Orientation, 0f) * Vector3.forward;
                Vector3 focus = actor.Position + Vector3.up * height + forward * 0.3f;
                _object.transform.position = focus + Vector3.up * distance;
                _object.transform.rotation = Quaternion.LookRotation(Vector3.down, forward);
            }

            internal void Still(string path)
            {
                var texture = new RenderTexture(FootageWidth, FootageHeight, 24, RenderTextureFormat.ARGB32);
                var pixels = new Texture2D(FootageWidth, FootageHeight, TextureFormat.RGB24, false, false);
                RenderTexture active = RenderTexture.active;
                try
                {
                    Camera.targetTexture = texture;
                    Camera.Render();
                    RenderTexture.active = texture;
                    pixels.ReadPixels(new Rect(0, 0, FootageWidth, FootageHeight), 0, 0);
                    pixels.Apply(false);
                }
                finally
                {
                    Camera.targetTexture = null;
                    RenderTexture.active = active;
                }
                var encode = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true)
                    .GetMethod("EncodeToJPG", new[] { typeof(Texture2D), typeof(int) });
                File.WriteAllBytes(path, (byte[])encode.Invoke(null, new object[] { pixels, 92 }));
                UnityEngine.Object.Destroy(texture);
                UnityEngine.Object.Destroy(pixels);
            }

            public void Dispose() { UnityEngine.Object.Destroy(_object); }
        }

        /// <summary>Front, left (off-hand) and right (main-hand) close stills of the actor from the dedicated camera.</summary>
        private void SideStills(UnitEntityData actor, string prefix, JArray stills)
        {
            using (var camera = new SideCamera())
                foreach (var view in new[] { new { Name = "front", Degrees = 0f }, new { Name = "left-side", Degrees = -90f },
                    new { Name = "right-side", Degrees = 90f } })
                {
                    camera.Aim(actor, view.Degrees);
                    string path = Path.Combine(evidenceDirectory, prefix + "-" + view.Name + ".jpg");
                    camera.Still(path);
                    stills.Add(Path.GetFileName(path));
                }
        }

        /// <summary>A tight framing on the actor (the close-up's zoom plus a narrow field of view), refreshed per capture.</summary>
        private static void NarrowCamera(UnitEntityData actor)
        {
            CameraRig rig = UnityEngine.Object.FindObjectOfType<CameraRig>();
            if (rig == null || rig.Camera == null) return;
            rig.ScrollToImmediately(actor.Position);
            rig.Camera.fieldOfView = 9f;
        }

        /// <summary>
        /// A normal-speed world clip (30 frames per game second, game camera): two pistols drawn into empty hands, a dual
        /// full attack (aiming and firing), an explicit Reload Firearm of the main pistol (free with paper cartridges and
        /// Rapid Reload, the off-hand pistol put away and drawn again by Gun Twirling with Quick Draw) and a weapon-set switch
        /// to an empty set (stowing). Markers are read at each stage.
        /// </summary>
        private IEnumerable<object> PoseClip(JObject rows, string root, Vector3 from, Vector3 to, Func<Vector3, UnitEntityData> make, string name)
        {
            var row = new JObject();
            rows["clip-" + name] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = make(from);
            UnitEntityData target = SpawnHostile(actor, to);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            FreeReloadKit(actor);
            var sets = actor.Body.HandsEquipmentSets;
            actor.Body.CurrentHandEquipmentSetIndex = 0;
            foreach (int index in new[] { 0, 1 })
            {
                if (sets[index].PrimaryHand.HasItem) sets[index].PrimaryHand.RemoveItem(false);
                if (sets[index].SecondaryHand.HasItem) sets[index].SecondaryHand.RemoveItem(false);
            }
            var main = new ItemEntityWeapon(Firearm("Pistol"));
            var off = new ItemEntityWeapon(Firearm("Pistol"));
            var ammunition = new AmmunitionScope();
            Action restoreCamera = null;
            FrameRecorder recorder = null;
            SideCamera clipCamera = null;
            var stages = new JObject();
            row["stages"] = stages;
            observer.Shooters.Add(actor);
            try
            {
                ammunition.Exactly(0, 0, 6);
                restoreCamera = CloseUp(actor, row);
                Fight(actor, target);
                actor.JoinCombat();
                actor.Orientation = Quaternion.LookRotation(to - from).eulerAngles.y;
                yield return GameSeconds(0.8);
                clipCamera = new SideCamera();
                clipCamera.Aim(actor, -45f);
                recorder = new FrameRecorder(clipCamera.Camera, Path.Combine(root, "clip-" + name));
                for (int i = 0; i < 15; i++) { recorder.Capture(); yield return null; }
                // Draw both pistols into the empty hands.
                actor.Body.PrimaryHand.InsertItem(main);
                for (int i = 0; i < 20; i++) { recorder.Capture(); yield return null; }
                actor.Body.SecondaryHand.InsertItem(off);
                SetRounds(main, true);
                SetRounds(off, true);
                for (int i = 0; i < 30; i++) { recorder.Capture(); yield return null; }
                stages["drawn"] = MeasurePose(actor);
                var drawnStills = new JArray();
                stages["drawnStills"] = drawnStills;
                SideStills(actor, "pose-clip-" + name + "-drawn", drawnStills);
                // Aim and fire: a dual full attack.
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var attack = new UnitAttack(target) { ForceFullAttack = true };
                attack.IgnoreCooldown(null);
                actor.Commands.Run(attack);
                int before = observer.Shots.Count;
                var atRoll = new JArray();
                stages["atAttackRoll"] = atRoll;
                double started = Now();
                yield return Until(name + " attack", () =>
                {
                    recorder.Capture();
                    while (observer.Shots.Count > before + atRoll.Count)
                    {
                        var shot = observer.Shots[before + atRoll.Count];
                        atRoll.Add(new JObject { ["hand"] = Hand(actor, shot.Key.Weapon), ["pose"] = MeasurePose(actor) });
                    }
                    return attack.IsFinished || Now() > started + 10;
                }, 40);
                for (int i = 0; i < 20; i++) { recorder.Capture(); yield return null; }
                // Reload the main pistol explicitly.
                var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                var toggle = SelectionToggle(actor);
                if (toggle != null) toggle.IsOn = false;
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                var reload = new JObject();
                stages["reload"] = reload;
                if (actor.Descriptor.Abilities.GetAbility(reloadBlueprint) != null)
                {
                    UnitUseAbility command = Use(actor, reloadBlueprint, actor, reload);
                    double reloadStarted = Now();
                    yield return Until(name + " reload", () => { recorder.Capture(); return command.IsFinished || Now() > reloadStarted + 8; }, 30);
                    reload.Merge(Used(command));
                }
                for (int i = 0; i < 30; i++) { recorder.Capture(); yield return null; }
                stages["afterReload"] = new JObject { ["weapons"] = Pair(main, off), ["pose"] = MeasurePose(actor) };
                // Stow: switch to the empty set.
                actor.Body.CurrentHandEquipmentSetIndex = 1;
                for (int i = 0; i < 60; i++) { recorder.Capture(); yield return null; }
                stages["stowed"] = MeasurePose(actor);
                var stowedStills = new JArray();
                stages["stowedStills"] = stowedStills;
                SideStills(actor, "pose-clip-" + name + "-stowed", stowedStills);
                row["frames"] = recorder.Frames;
                row["frameTimes"] = recorder.FrameTimes.Count;
            }
            finally
            {
                if (recorder != null) recorder.Dispose();
                if (clipCamera != null) clipCamera.Dispose();
                ammunition.Dispose();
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
        }

        /// <summary>Per held hand: the attached bone, the model's world frame and its markers against the hand and facing.</summary>
        private static JObject MeasurePose(UnitEntityData actor)
        {
            var result = new JObject();
            Vector3 forward = Quaternion.Euler(0f, actor.Orientation, 0f) * Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            result["orientation"] = Math.Round(actor.Orientation, 1);
            WeaponSet set = actor.View == null || actor.View.HandsEquipment == null ? null : actor.View.HandsEquipment.GetSelectedWeaponSet();
            foreach (var pair in new[] { new { Name = "main", Slot = set == null ? null : set.MainHand }, new { Name = "off", Slot = set == null ? null : set.OffHand } })
            {
                UnitViewHandSlotData slot = pair.Slot;
                if (slot == null || slot.VisualModel == null || slot.VisibleItem == null) { result[pair.Name] = null; continue; }
                Transform model = slot.VisualModel.transform;
                Transform grip = model.Find("Grip") ?? model.Find("KMG_Grip");
                Transform muzzle = model.Find("Muzzle");
                Transform hand = slot.HandTransform;
                Vector3 gripWorld = grip == null ? model.position : grip.position;
                Vector3 barrel = muzzle == null ? model.forward : (muzzle.position - gripWorld).normalized;
                var offsets = slot.VisualModel.GetComponent<EquipmentOffsets>();
                result[pair.Name] = new JObject
                {
                    ["item"] = slot.VisibleItem.Blueprint.name, ["inHand"] = slot.IsInHand,
                    ["parent"] = model.parent == null ? null : model.parent.name,
                    ["handTransform"] = hand == null ? null : hand.name,
                    ["localPosition"] = Vec(model.localPosition), ["localEuler"] = Vec(model.localEulerAngles),
                    ["hasOffsets"] = offsets != null,
                    ["barrelForwardDot"] = Math.Round(Vector3.Dot(barrel, forward), 3),
                    ["barrelRightDot"] = Math.Round(Vector3.Dot(barrel, right), 3),
                    ["barrelUpDot"] = Math.Round(Vector3.Dot(barrel, Vector3.up), 3),
                    ["gripToHandMeters"] = hand == null ? null : (JToken)Math.Round(Vector3.Distance(gripWorld, hand.position), 3),
                    ["gripHeightMeters"] = Math.Round(gripWorld.y - actor.Position.y, 3),
                    ["gripSideMeters"] = Math.Round(Vector3.Dot(gripWorld - actor.Position, right), 3),
                    ["muzzleToTorsoMeters"] = muzzle == null ? null : (JToken)Math.Round(Vector3.Distance(
                        new Vector3(muzzle.position.x, 0f, muzzle.position.z), new Vector3(actor.Position.x, 0f, actor.Position.z)), 3),
                    ["markers"] = new JArray(model.Cast<Transform>().Select(child => child.name))
                };
            }
            return result;
        }

        /// <summary>The native inventory window for a female Human custom character, off hand alone, main hand alone and both.</summary>
        private IEnumerable<object> PoseInventory(JObject rows, string root, Kingmaker.Blueprints.Classes.BlueprintRace human)
        {
            var row = new JObject();
            rows["inventoryFemaleHuman"] = row;
            UnitEntityData witness = DollGunslinger("PoseInventory", Near(1.5f, 0f), human, Kingmaker.Blueprints.Gender.Female);
            Game.Instance.Player.AddCompanion(witness);
            row["companion"] = Game.Instance.Player.Party.Contains(witness);
            var stills = new JArray();
            row["stills"] = stills;
            try
            {
                foreach (string config in new[] { "off-only", "main-only", "dual" })
                {
                    if (witness.Body.SecondaryHand.HasItem) witness.Body.SecondaryHand.RemoveItem(false);
                    if (witness.Body.PrimaryHand.HasItem) witness.Body.PrimaryHand.RemoveItem(false);
                    if (config != "off-only") witness.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
                    if (config != "main-only") witness.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
                    witness.View.HandsEquipment.UpdateAll();
                    Game.Instance.UI.SelectionManager.SelectUnit(witness.View, true, false, false);
                    yield return GameSeconds(0.5);
                    EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                    Kingmaker.UI.ServiceWindow.Inventory inventory = null;
                    float opened = Time.realtimeSinceStartup;
                    yield return Until("inventory window", () =>
                    {
                        inventory = UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.Inventory>();
                        return (inventory != null && inventory.IsShow && Time.realtimeSinceStartup > opened + 1.5f) || Time.realtimeSinceStartup > opened + 15f;
                    }, 20);
                    foreach (object w in CaptureNamed(stills, "pose-inventory-female-human-" + config)) yield return w;
                    var tabs = Game.Instance.UI.ServiceWindow == null ? null : Game.Instance.UI.ServiceWindow.WindowTabs;
                    if (tabs != null && tabs.IsShow) tabs.ToggleShow();
                    yield return GameSeconds(0.4);
                }
            }
            finally
            {
                if (witness.Body.SecondaryHand.HasItem) witness.Body.SecondaryHand.RemoveItem(false);
                if (witness.Body.PrimaryHand.HasItem) witness.Body.PrimaryHand.RemoveItem(false);
                Game.Instance.Player.RemoveCompanion(witness, false);
            }
        }
    }
}
