using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Assets;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private IEnumerable<int> ReviewInfernalBodies34(ExpandedSummoningCorrectionFixture fixture, bool iceDevil = false, bool kytonOnly = false)
        {
            string phase = iceDevil ? ExpandedSummoningNativeProfilePolicy.Sprint40IceDevilPresentationPhase :
                RuntimeTestRequestParser.Sprint32ReviewPhase(_request);
            string assertionPrefix = iceDevil ? "sprint40" : "sprint34";
            string capturePrefix = iceDevil ? "s40-" : "s34-";
            string requestPhase = RuntimeTestRequestParser.Sprint32ReviewPhase(_request);
            bool glaiveOnly = ExpandedSummoningNativeProfilePolicy.TabletopS4GlaivePhase(requestPhase);
            if (glaiveOnly) phase = requestPhase;
            var trace = new InfernalEvents34();
            var receipt = new JObject { ["phase"] = phase,
                ["events"] = trace.Rows };
            var bodies = new JArray(); receipt["bodies"] = bodies;
            if (iceDevil) fixture.Hostile.Descriptor.State.AddConditionImmunity(UnitCondition.Frightened);
            try {
                string control = RuntimeTestRequestParser.KytonCleanupControl(_request, phase);
                if (control == "shared-residual-ownership" || control == "overhaul-residual-ownership" ||
                    control == "shared-advance-replacement" || control == "overhaul-residual-callback" ||
                    control == "overhaul-residual-census" || control == "overhaul-residual-setup-fault" ||
                    control == "overhaul-residual-resume" || control == "overhaul-residual-deferred-fault" ||
                    control == "overhaul-residual-queue" || control == "overhaul-synchronous-census" ||
                    control == "overhaul-late-queue" || control == "overhaul-residual-acquisition-input" ||
                    control == "overhaul-recovery-write-fault")
                {
                    CastExpandedSummoningOwnTier(fixture, InfernalVisualPolicy34.Kyton);
                    fixture.KytonIteratorAtCleanupControl = true;
                    yield return 0;
                    throw new InvalidOperationException("The infernal iterator was not disposed at its control boundary.");
                }
                if (iceDevil)
                {
                    var frost = fixture.Blueprints.OfType<BlueprintWeaponEnchantment>().Single(x =>
                        x.AssetGuid == EasternWeaponNamedBlueprints.FrostGuid);
                    receipt["nativeFrostGraph"] = DescribeGraph(frost, 0,
                        new HashSet<object>(NativeDonorReferenceComparer.Instance), 4);
                    var patches = new JArray(); receipt["coldPacketConsumerPatches"] = patches;
                    foreach (var type in new[] { typeof(RuleCalculateWeaponStats), typeof(RuleAttackRoll),
                        typeof(RuleAttackWithWeapon), typeof(Kingmaker.Designers.Mechanics.Facts.WeaponEnergyDamageDice) })
                    {
                        string methodName = type == typeof(Kingmaker.Designers.Mechanics.Facts.WeaponEnergyDamageDice)
                            ? "OnEventAboutToTrigger" : "OnTrigger";
                        var method = type.GetMethod(methodName, System.Reflection.BindingFlags.Instance |
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                        if (method == null) throw new MissingMethodException(type.FullName, methodName);
                        var info = _context.Harmony.GetPatchInfo(method);
                        patches.Add(new JObject { ["consumer"] = type.FullName + "." + methodName,
                            ["patches"] = info == null ? new JArray() : new JArray(info.Prefixes.Concat(info.Postfixes)
                                .Concat(info.Transpilers).Select(x => new JObject { ["owner"] = x.owner,
                                    ["method"] = x.patch?.DeclaringType?.FullName + "." + x.patch?.Name })) });
                    }
                }
                foreach (string key in iceDevil ? new[] { IceDevilVisualPolicy40.Key } :
                    kytonOnly || control == "shared-lease-contact" || control == "shared-mode-contact" ? new[] { InfernalVisualPolicy34.Kyton } :
                    new[] { InfernalVisualPolicy34.Barbazu, InfernalVisualPolicy34.Kyton }) {
                    var owners = new List<UnitEntityData>(); var resources = new List<UnityEngine.Object>();
                    if (key == InfernalVisualPolicy34.Kyton && glaiveOnly)
                        continue;
                    Mesh cache; Texture2D albedo; string[] bones; string status;
                    bool loaded = iceDevil ?
                        PteranodonAssetRuntime.TryGetIceDevilVisual40(key, out cache, out bones, out albedo, out status) :
                        PteranodonAssetRuntime.TryGetInfernalVisual34(key, out cache, out bones, out albedo, out status);
                    if (!loaded)
                        throw new InvalidOperationException(key + " original asset absent: " + status);
                    var donor = fixture.Blueprints.OfType<BlueprintUnit>().Single(value => value.AssetGuid == TheropodVisualPolicy.DonorGuid).Prefab.Load(false);
                    var renderers = donor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    var donorMeshes = renderers.Select(value => value.sharedMesh).ToArray();
                    var donorMaterials = renderers.Select(value => value.sharedMaterial).ToArray();
                    try {
                        for (int instance = 0; instance < 2; instance++) {
                            var owner = CastExpandedSummoningOwnTier(fixture, key); owners.Add(owner);
                            if (iceDevil) owner.Descriptor.State.AddConditionImmunity(UnitCondition.Frightened);
                            Sprint28SetBrainActivePreservingActions(owner, false);
                            owner.Commands.InterruptAll(command => true); owner.Commands.RemoveFinishedAndUpdateQueue();
                            bool waiting = _sprint25WaitingForUnityAppearance;
                            try {
                                DateTime deadline = DateTime.UtcNow.AddSeconds(15);
                                while (DateTime.UtcNow < deadline && (owner.View == null || !EntityFadedIn(owner) ||
                                    DissolveAmount(owner) > MotionReviewIntactDissolve || !owner.Descriptor.State.CanAct)) {
                                    _sprint25WaitingForUnityAppearance = owner.View != null && EntityFadedIn(owner) && owner.Descriptor.State.CanAct;
                                    Game.Instance.IsPaused = false; yield return 0;
                                }
                            } finally { _sprint25WaitingForUnityAppearance = waiting; }
                            if (owner.View == null) throw new InvalidOperationException(key + " view absent.");
                            var body = owner.View.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                                .Single(value => value.name == TheropodVisualPolicy.BodyRendererName);
                            resources.AddRange(ExpandedSummoningPteranodonViewPatch.CaptureTheropodOwnedResources(owner.View));
                            var vertices = Sprint17OriginalWorldVertices(body);
                            var selection = Sprint22SelectionSurface(owner);
                            string capture = WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                                capturePrefix + key + "-body-" + instance + ".png", body.name);
                            bool pass = body.sharedMesh != cache && body.sharedMesh.name == "KMG_" + key + "_Original" &&
                                vertices.Length == cache.vertexCount && vertices.All(Astral31Finite) && body.enabled && EntityFadedIn(owner) &&
                                DissolveAmount(owner) <= MotionReviewIntactDissolve && (bool)selection["selectionSurface"] &&
                                capture.Contains("inFrame=true") && capture.Contains("screenLit=true") && capture.Contains("rendererEnabled=true");
                            var cell = new JObject { ["owner"] = owner.UniqueId, ["key"] = key, ["mesh"] = body.sharedMesh.name,
                                ["vertices"] = vertices.Length, ["enabled"] = body.enabled, ["dissolve"] = DissolveAmount(owner),
                                ["selection"] = selection, ["capture"] = capture, ["bounds"] = body.bounds.ToString(),
                                ["glaive"] = owner.View.GetComponent<BarbazuGlaiveView34>()?.Status,
                                ["chainComponent"] = owner.View.GetComponent<KytonChainVisual34>() != null };
                            bodies.Add(cell); Sprint25Check(assertionPrefix + "-body-" + key + "-" + instance, pass, cell,
                                "Live original mesh, fader, finite skin, native selection and party-camera visibility.");
                            if (!pass) throw new InvalidOperationException(key + " body presentation incomplete.");
                        }
                        var pair = owners.Select(owner => owner.View.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                            .Single(value => value.name == TheropodVisualPolicy.BodyRendererName)).ToArray();
                        bool independent = pair[0].sharedMesh != pair[1].sharedMesh && pair[0].sharedMaterial != pair[1].sharedMaterial;
                        Sprint25Check(assertionPrefix + "-private-pair-" + key, independent, new JObject { ["independent"] = independent },
                            "Repeated owners hold separate mutable mesh/material instances.");
                        if (!independent) throw new InvalidOperationException("Shared mutable original body.");
                        var siblingChains = owners[1].View.GetComponent<KytonChainVisual34>();
                        int siblingContacts = siblingChains == null ? 0 : siblingChains.Contacts;
                        bool siblingControlled = siblingChains != null &&
                            InfernalMartialProfile34.For(owners[1]).ControlsOwnChains(owners[1]);
                        foreach (int frame in ReviewInfernalMotion34(fixture, owners[0], key, trace, receipt)) yield return frame;
                        if (iceDevil)
                            foreach (int frame in ReviewIceDevilLifetime40(fixture, owners[0], owners[1],
                                cache, albedo, trace, receipt)) yield return frame;
                        if (siblingChains != null)
                        {
                            bool isolated = siblingChains.Contacts == siblingContacts && siblingChains.Resting &&
                                InfernalMartialProfile34.For(owners[1]).ControlsOwnChains(owners[1]) == siblingControlled;
                            Sprint25Check("sprint34-chain-motion-sibling-isolation", isolated, new JObject {
                                ["movingOwner"] = owners[0].UniqueId, ["idleSibling"] = owners[1].UniqueId,
                                ["contactsBefore"] = siblingContacts, ["contactsAfter"] = siblingChains.Contacts,
                                ["resting"] = siblingChains.Resting, ["controlledBefore"] = siblingControlled,
                                ["controlledAfter"] = InfernalMartialProfile34.For(owners[1]).ControlsOwnChains(owners[1]) },
                                "Two simultaneous Kytons retain independent chain contacts and control during the first owner's movement and attacks.");
                            if (!isolated) throw new InvalidOperationException("Sibling chain ownership changed during motion.");
                        }
                    } finally {
                        var active = owners.Where(value =>
                            value != null && !value.Destroyed && value.IsInState).ToArray();
                        bool exactTeardown = fixture.OwnedSummonCapture != null;
                        if (!exactTeardown || CanUseKytonFixtureWorld(fixture))
                        {
                            foreach (var owner in active)
                                if (!CleanKytonActorCommands(fixture, owner)) break;
                            if (exactTeardown) DisposeKytonFixtureSummons(fixture, active);
                            else DisposeExpandedSummoningUnits(fixture.Created, active);
                        }
                    }
                    for (int frame = 0; frame < 16; frame++) yield return 0;
                    bool clean = owners.All(value => value.Destroyed && !value.IsInState) && resources.All(value => value == null) &&
                        cache != null && albedo != null && renderers.Select(value => value.sharedMesh).SequenceEqual(donorMeshes) &&
                        renderers.Select(value => value.sharedMaterial).SequenceEqual(donorMaterials);
                    Sprint25Check(assertionPrefix + "-body-cleanup-" + key, clean, new JObject { ["privateRemaining"] = resources.Count(value => value != null) },
                        "Every owned body/weapon component is released; original cache and native donor resources remain unchanged.");
                    if (!clean) throw new InvalidOperationException("Infernal private resource teardown mismatch.");
                }
            } finally {
                try
                {
                    trace.Dispose();
                    RuntimeTestResultWriter.WriteAtomic(Path.Combine(_request.EvidenceDirectory,
                        iceDevil ? "sprint40-ice-devil-presentation.json" : "sprint34-infernal-bodies.json"), receipt.ToString(Formatting.Indented));
                }
                finally
                {
                    if (fixture.OwnedSummonCapture == null || CanUseKytonFixtureWorld(fixture))
                    {
                        if (iceDevil) fixture.Hostile.Descriptor.State.RemoveConditionImmunity(UnitCondition.Frightened);
                        ResetExpandedSummoningHostile(fixture);
                        fixture.InfernalBodyCleanupApplied = true;
                    }
                }
            }
        }

        private void ObserveKytonSharedLeaseAndContact(ExpandedSummoningCorrectionFixture fixture, UnitEntityData owner,
            UnitEntityData target, Sprint16RuleObserver observer, JArray contacts, bool replaceMode)
        {
            var state = fixture.IntakeGame.State;
            var original = state.LoadedAreaState;
            var replacement = new Kingmaker.EntitySystem.AreaPersistentState(original.AreaGuid);
            var camera = TeleportationCastingCamera()?.Camera ?? Camera.main;
            var chain = InfernalMartialProfile34.For(owner)?.Chain;
            var weapon = owner.Body.HandsEquipmentSets.Select(set => set.PrimaryHand.MaybeWeapon)
                .FirstOrDefault(item => item != null && ReferenceEquals(item.Blueprint, chain));
            bool observerRegistered = InfernalContactObserverRegistered(observer);
            if (camera == null || weapon == null || !observerRegistered)
                throw new InvalidOperationException("Shared contact admission: native camera=" + (camera != null) +
                    ", exact chain item=" + (weapon != null) + ", actual rulebook registration=" + observerRegistered + ".");
            var rule = new RuleAttackWithWeapon(owner, target, weapon, 0);
            Vector3 priorPosition = camera.transform.position;
            Quaternion priorRotation = camera.transform.rotation;
            int before = contacts.Count, dispatches = observer.WeaponAttacks;
            int baselineRefusals = (int)_sprint25Clock.NativeDefaultGateSnapshot()["refusedStaleNativeTicks"];
            bool foreignContactUnchanged, stimulus;
            bool pause = fixture.IntakeGame.IsPaused;
            try
            {
                if (replaceMode) fixture.IntakeGame.IsPaused = true;
                else SetExactProperty(state, "LoadedAreaState", replacement);
                stimulus = replaceMode ? KytonProfileWorldExact() && ! _cleanup2NativeDefaultOwner.Current :
                    ReferenceEquals(state.LoadedAreaState, replacement);
                _sprint25Clock.ObserveExactNativeActionTick(owner);
                observer.OnEventDidTrigger(rule);
                foreignContactUnchanged = contacts.Count == before && camera.transform.position == priorPosition &&
                    camera.transform.rotation == priorRotation;
            }
            finally
            {
                if (replaceMode) fixture.IntakeGame.IsPaused = pause;
                else if (ReferenceEquals(state.LoadedAreaState, replacement)) SetExactProperty(state, "LoadedAreaState", original);
            }
            if (!KytonProfileWorldExact()) throw new InvalidOperationException("The shared contact original world did not return.");
            _sprint25Clock.ObserveExactNativeActionTick(owner);
            observer.OnEventDidTrigger(rule);
            int refused = (int)_sprint25Clock.NativeDefaultGateSnapshot()["refusedStaleNativeTicks"] - baselineRefusals;
            bool laterContactUnchanged = contacts.Count == before && camera.transform.position == priorPosition &&
                camera.transform.rotation == priorRotation;
            Sprint25Check("kyton-shared-lease-contact-sticky-refusal",
                stimulus && refused == 2 && observer.WeaponAttacks == dispatches + 2 && foreignContactUnchanged &&
                    laterContactUnchanged && _kytonObservationRefusal ==
                        (replaceMode ? "native Default tick (Default lease)" : "native Default tick"),
                new JObject { ["refusedNativeTicks"] = refused, ["firstRefusal"] = _kytonObservationRefusal,
                    ["modeOnly"] = replaceMode, ["stimulusEstablished"] = stimulus,
                    ["registeredRulebookHandler"] = observerRegistered, ["nativeEquipmentWeapon"] = weapon.Blueprint.AssetGuid,
                    ["handlerDispatches"] = observer.WeaponAttacks - dispatches,
                    ["foreignCameraAndCapturesUnchanged"] = foreignContactUnchanged,
                    ["recoveredCameraAndCapturesUnchanged"] = laterContactUnchanged, ["captureCount"] = contacts.Count },
                "Actual native action gate refuses the replacement and remains refused after its return; the registered shared weapon-contact observer leaves the camera and captures alone.");
            RequireKytonProfileWorld("shared observer after native refusal");
        }

        private static bool InfernalContactObserverRegistered(Sprint16RuleObserver observer)
        {
            const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var manager = RulebookEventBus.GlobalRulebookSubscribers;
            var map = manager.GetType().GetField("m_Listeners", fields)?.GetValue(manager) as System.Collections.IDictionary;
            if (map == null) throw new InvalidOperationException("The native rulebook subscription map is unavailable.");
            var list = map[typeof(RuleAttackWithWeapon)];
            if (list == null) return false;
            var registrations = typeof(SubscribersList<IRulebookHandler<RuleAttackWithWeapon>>)
                .GetField("List", fields)?.GetValue(list) as IEnumerable<IRulebookHandler<RuleAttackWithWeapon>>;
            if (registrations == null) throw new InvalidOperationException("The native weapon-contact subscription list is unavailable.");
            return registrations.Any(value => ReferenceEquals(value, observer));
        }

        private static JArray InfernalEquipment34(UnitEntityData owner)
        {
            return new JArray(owner.Body.HandsEquipmentSets.Select((set, index) => new JObject {
                ["index"] = index, ["active"] = owner.Body.CurrentHandEquipmentSetIndex == index,
                ["item"] = set.PrimaryHand.MaybeItem?.Blueprint.AssetGuid,
                ["effectiveWeapon"] = set.PrimaryHand.MaybeWeapon?.Blueprint.AssetGuid }));
        }

        private static JObject InfernalRenderedGeometry34(UnitEntityData owner, UnitEntityData target)
        {
            var body = owner.View.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(value => value.name == TheropodVisualPolicy.BodyRendererName);
            var chain = owner.View.GetComponent<KytonChainVisual34>();
            var glaive = owner.View.GetComponent<BarbazuGlaiveView34>();
            var result = new JObject { ["frame"] = Time.frameCount, ["owner"] = SurveyVector(owner.Position),
                ["target"] = SurveyVector(target.Position), ["targetRadius"] = target.Corpulence,
                ["rendererBounds"] = body.bounds.ToString(), ["rendererScale"] = SurveyVector(body.transform.lossyScale) };
            if (chain != null) {
                var snapshot = new Mesh { name = "KMG_Runtime_S34_ChainBake" };
                try {
                    body.BakeMesh(snapshot);
                    var points = snapshot.vertices.Select(body.transform.TransformPoint).ToArray();
                    var indices = PteranodonAssetRuntime.KytonChains34()[chain.ContactChain].Vertices;
                    var nearest = indices.OrderBy(index => Vector3.SqrMagnitude(points[index] - chain.ContactPoint)).First();
                    result["chain"] = chain.ContactChain; result["chainResting"] = chain.Resting;
                    result["manualContact"] = SurveyVector(chain.ContactPoint);
                    result["bakedNearest"] = SurveyVector(points[nearest]);
                    result["bakeToManualGap"] = Vector3.Distance(points[nearest], chain.ContactPoint);
                    result["bakedVertexCount"] = points.Length;
                    result["bakedLocalBounds"] = snapshot.bounds.ToString();
                } finally { UnityEngine.Object.DestroyImmediate(snapshot); }
            }
            if (glaive?.Model != null) result["glaiveMeshes"] = new JArray(glaive.Model.GetComponentsInChildren<MeshFilter>(true)
                .Where(filter => filter.sharedMesh != null).Select(filter => new JObject {
                    ["name"] = filter.sharedMesh.name, ["readable"] = filter.sharedMesh.isReadable,
                    ["renderer"] = filter.GetComponent<MeshRenderer>()?.GetInstanceID(),
                    ["rendererActive"] = GlaiveGeometryRendererActive34(filter.GetComponent<MeshRenderer>()),
                    ["localBounds"] = filter.sharedMesh.bounds.ToString(),
                    ["origin"] = SurveyVector(filter.transform.position), ["scale"] = SurveyVector(filter.transform.lossyScale),
                    ["right"] = SurveyVector(filter.transform.right), ["up"] = SurveyVector(filter.transform.up),
                    ["forward"] = SurveyVector(filter.transform.forward),
                    ["boundsCenter"] = SurveyVector(filter.transform.TransformPoint(filter.sharedMesh.bounds.center)),
                    ["bladeTip"] = SurveyVector(filter.transform.TransformPoint(new Vector3(filter.sharedMesh.bounds.center.x,
                        filter.sharedMesh.bounds.max.y, filter.sharedMesh.bounds.center.z))),
                    ["bladeTargetCenterGap"] = Vector3.Distance(filter.transform.TransformPoint(new Vector3(filter.sharedMesh.bounds.center.x,
                        filter.sharedMesh.bounds.max.y, filter.sharedMesh.bounds.center.z)), target.Position + Vector3.up * .85f) }));
            return result;
        }

        private static bool GlaiveGeometryRendererActive34(MeshRenderer renderer)
        {
            return renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy;
        }

        private static InfernalVisualPolicy34.GlaiveSwingFrame? ReadGlaiveSwing34(UnitAttack attack, object weapon)
        {
            var handle = attack?.Animation;
            var active = handle?.ActiveAnimation;
            var clip = active?.GetPlayableClip();
            if (handle == null || !handle.IsStarted || handle.IsFinished || active == null || clip == null) return null;
            int index = attack.GetAttackIndex();
            var info = attack.PlannedAttack;
            if (!ReferenceEquals(info?.AnimationHandle, handle))
            {
                info = attack.LastExecutedAttack;
                index--;
            }
            if (index < 0 || index >= attack.AllAttacks.Count || !ReferenceEquals(info, attack.AllAttacks[index]) ||
                !ReferenceEquals(info?.AnimationHandle, handle) || !ReferenceEquals(info?.Weapon, weapon)) return null;
            return new InfernalVisualPolicy34.GlaiveSwingFrame(index, info, handle, active, clip, active.GetTime());
        }

        private static JObject DescribeGlaiveSwing34(InfernalVisualPolicy34.GlaiveSwingFrame? swing)
        {
            if (!swing.HasValue) return null;
            var state = swing.Value;
            return new JObject { ["index"] = state.Index, ["clipTime"] = state.Time,
                ["attackInfo"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(state.AttackInfo),
                ["handle"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(state.Handle),
                ["animation"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(state.ActiveAnimation),
                ["clip"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(state.Clip) };
        }

        private static JObject GlaivePresentationState34(UnitEntityData owner, UnitEntityData target, UnitAttack attack)
        {
            var glaive = owner.View.GetComponent<BarbazuGlaiveView34>();
            var weapon = owner.Body.PrimaryHand.MaybeWeapon;
            var renderer = glaive?.BladeMesh?.GetComponent<MeshRenderer>();
            return new JObject
            {
                ["owner"] = owner.UniqueId, ["target"] = target.UniqueId,
                ["command"] = attack == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(attack),
                ["currentAttack"] = attack != null && !attack.IsFinished && ReferenceEquals(attack.Target, target) &&
                    owner.Commands.Raw.Contains(attack),
                ["weapon"] = weapon?.Blueprint.AssetGuid,
                ["item"] = weapon == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(weapon),
                ["model"] = glaive?.Model?.GetInstanceID(), ["pitch"] = glaive?.WalkingPitch,
                ["renderer"] = renderer?.GetInstanceID(), ["visible"] = GlaiveGeometryRendererActive34(renderer)
            };
        }

        private static bool GlaiveSameStrike34(JObject callback, JObject sample)
        {
            return callback != null && sample != null && (bool)sample["currentAttack"] &&
                (string)sample["weapon"] == BarbazuGlaiveView34.GlaiveGuid &&
                (bool?)sample["matchesContactReferences"] == true &&
                (bool?)sample["matchesContactSwing"] == true &&
                sample["item"].Type == JTokenType.Integer && sample["model"].Type == JTokenType.Integer &&
                sample["renderer"].Type == JTokenType.Integer &&
                new[] { "owner", "target", "command", "item", "model", "renderer" }.All(field =>
                    JToken.DeepEquals(callback[field], sample[field]));
        }

        private static float? GlaiveBladeGap34(JToken geometry, JObject state)
        {
            var meshes = geometry?["glaiveMeshes"] as JArray;
            return meshes?.Count == 1 && (bool?)meshes[0]["rendererActive"] == true &&
                JToken.DeepEquals(meshes[0]["renderer"], state?["renderer"]) ? (float?)meshes[0]["bladeTargetCenterGap"] : null;
        }

        private static JObject GlaiveEndFloor34(UnitEntityData owner, Vector3 end)
        {
            Vector3 query = new Vector3(end.x, owner.Position.y, end.z);
            bool found = Cleanup2CreatureNativeGroundRoot(owner, query, out Vector3 root, out JObject floor);
            return new JObject
            {
                ["end"] = SurveyVector(end), ["floor"] = floor,
                ["signedClearance"] = found ? (float?)(end.y - (root.y - owner.FlyHeight)) : null
            };
        }

        private void CaptureSameFrameGlaiveGrip34(UnitEntityData owner, UnitEntityData target, UnitAttack attack,
            int contactIndex, string phase, JObject receipt)
        {
            var glaive = owner.View.GetComponent<BarbazuGlaiveView34>();
            if (glaive?.Model == null) return;
            var renderer = glaive.BladeMesh?.GetComponent<MeshRenderer>();
            var original = glaive.Model.transform.localRotation;
            bool intake = glaive.ObserveNativeWalkingGrip;
            var sourceSwing = ReadGlaiveSwing34(attack, owner.Body.PrimaryHand.MaybeWeapon);
            int frame = Time.frameCount;
            try
            {
                glaive.ObserveNativeWalkingGrip = true;
                glaive.RefreshGripForReview();
                var controlRotation = glaive.Model.transform.localRotation;
                bool controlVisible = GlaiveGeometryRendererActive34(renderer) && glaive.WalkingPitch == 0f;
                string control = WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                    "s34-glaive-same-frame-native-grip.png", TheropodVisualPolicy.BodyRendererName);

                glaive.ObserveNativeWalkingGrip = false;
                glaive.RefreshGripForReview();
                var correctedRotation = glaive.Model.transform.localRotation;
                bool correctedVisible = GlaiveGeometryRendererActive34(renderer) && glaive.WalkingPitch == 0f;
                string corrected = WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                    "s34-glaive-same-frame-corrected-grip.png", TheropodVisualPolicy.BodyRendererName);

                var finalSwing = ReadGlaiveSwing34(attack, owner.Body.PrimaryHand.MaybeWeapon);
                bool sameSwing = sourceSwing.HasValue && finalSwing.HasValue && sourceSwing.Value.Continues(finalSwing.Value);
                float gripGap = Quaternion.Angle(controlRotation, correctedRotation);
                float controlGap = Quaternion.Angle(original, controlRotation);
                float correctedGap = Quaternion.Angle(original, correctedRotation);
                bool identicalGrip = gripGap <= .01f && controlGap <= .01f && correctedGap <= .01f;
                receipt["bearded-devil-matched-strike"] = new JObject { ["frame"] = frame, ["sameNativeFrame"] = frame == Time.frameCount,
                    ["contactIndex"] = contactIndex, ["phase"] = phase, ["target"] = target.UniqueId,
                    ["swing"] = DescribeGlaiveSwing34(sourceSwing), ["sameSwing"] = sameSwing, ["gripGapDegrees"] = gripGap,
                    ["gapToOriginalControlDegrees"] = controlGap, ["gapToOriginalCorrectedDegrees"] = correctedGap,
                    ["controlVisible"] = controlVisible, ["correctedVisible"] = correctedVisible,
                    ["nativeGripCapture"] = control, ["correctedGripCapture"] = corrected,
                    ["sameVisibleGrip"] = frame == Time.frameCount && sameSwing && identicalGrip && controlVisible && correctedVisible &&
                        control.Contains("inFrame=true") && corrected.Contains("inFrame=true") &&
                        control.Contains("screenLit=true") && corrected.Contains("screenLit=true") };
            }
            finally
            {
                glaive.ObserveNativeWalkingGrip = intake;
                glaive.RefreshGripForReview();
            }
        }

        private IEnumerable<int> ReviewInfernalMotion34(ExpandedSummoningCorrectionFixture fixture, UnitEntityData owner,
            string key, InfernalEvents34 trace, JObject receipt)
        {
            var target = fixture.Hostile;
            bool iceDevil = IceDevilVisualPolicy40.Handles(key);
            string assertionPrefix = iceDevil ? "sprint40" : "sprint34";
            string capturePrefix = iceDevil ? "s40-" : "s34-";
            string phase = RuntimeTestRequestParser.Sprint32ReviewPhase(_request);
            bool compareAttackGrip = phase == ExpandedSummoningNativeProfilePolicy.TabletopS4GlaiveCorrectedPhase;
            string expected = iceDevil ? ExpandedSummoningNativeProfilePolicy.Sprint40IceDevilPresentationPhase : phase;
            if ((iceDevil && phase != expected) || (!iceDevil && !ExpandedSummoningNativeProfilePolicy.TabletopS4GlaivePhase(phase) &&
                phase != ExpandedSummoningNativeProfilePolicy.Sprint32InfernalBodiesPhase &&
                phase != ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase &&
                phase != ExpandedSummoningNativeProfilePolicy.Sprint39OverhaulMotionPhase))
                throw new InvalidOperationException("Infernal motion requires its exact owned presentation phase.");
            var mode = Cleanup2EnterNativeDefault(fixture, phase);
            var kytonOwnership = phase == ExpandedSummoningNativeProfilePolicy.TabletopS4KytonOutdoorPhase ? _kytonComparisonMode : null;
            var observer = new Sprint16RuleObserver { Owner = owner, Target = target };
            var contacts = new JArray(); receipt[key + "-contacts"] = contacts;
            var errors = new JArray(); receipt[key + "-capture-errors"] = errors;
            int contactFrame = -100, sampledContact = -1;
            object sampledWeapon = null;
            UnitAttack sampledCommand = null;
            GameObject sampledModel = null;
            MeshRenderer sampledRenderer = null;
            InfernalVisualPolicy34.GlaiveSwingFrame? sampledSwing = null;
            var renderedFrames = new JArray(); receipt[key + "-rendered-contact-frames"] = renderedFrames;
            observer.ObserveWeaponContact = rule => {
                if (!ReferenceEquals(rule.Target, target)) return;
                try {
                    if (_kytonProfileRequiresOwnedWorld &&
                        !KytonNativeDefaultObservationCurrent("infernal weapon contact", () => mode.Current)) return;
                    if (kytonOwnership != null && !kytonOwnership.AllowNativeDefault("weapon-contact", () => mode.Current))
                    {
                        receipt[key + "-contact-interruption"] = kytonOwnership.Interruption;
                        return;
                    }
                    var command = owner.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(value => !value.IsFinished && ReferenceEquals(value.Target, target));
                    var chains = owner.View.GetComponent<KytonChainVisual34>();
                    var glaive = owner.View.GetComponent<BarbazuGlaiveView34>();
                    var clip = command?.Animation?.ActiveAnimation?.GetPlayableClip();
                    JObject glaiveState = null;
                    if (key == InfernalVisualPolicy34.Barbazu)
                    {
                        sampledWeapon = rule.Weapon;
                        sampledCommand = command;
                        sampledModel = glaive?.Model;
                        sampledRenderer = glaive?.BladeMesh?.GetComponent<MeshRenderer>();
                        sampledSwing = ReadGlaiveSwing34(command, sampledWeapon);
                        glaiveState = GlaivePresentationState34(owner, target, command);
                        glaiveState["matchesContactReferences"] = ReferenceEquals(owner.Body.PrimaryHand.MaybeWeapon, sampledWeapon);
                        glaiveState["matchesContactSwing"] = sampledSwing.HasValue;
                        glaiveState["swing"] = DescribeGlaiveSwing34(sampledSwing);
                    }
                    var geometry = InfernalRenderedGeometry34(owner, target);
                    int index = contacts.Count;
                    contacts.Add(new JObject { ["weapon"] = rule.Weapon.Blueprint.AssetGuid, ["hit"] = rule.AttackRoll?.IsHit,
                        ["owner"] = owner.UniqueId, ["target"] = target.UniqueId, ["nativeClip"] = clip?.name,
                        ["animationStarted"] = command?.Animation?.IsStarted == true,
                        ["animationTime"] = command?.Animation?.GetTime(),
                        ["powerAttack"] = key == InfernalVisualPolicy34.Barbazu ? Sprint22PowerAttackState(owner,
                            owner.Descriptor.ActivatableAbilities.Enumerable.Single(value => value.Blueprint.AssetGuid == "a7b339e4f6ff93a4697df5d7a87ff619")) : null,
                        ["animationStyle"] = rule.Weapon.GetAnimationStyle(false).ToString(), ["rangeFeet"] = rule.Weapon.AttackRange.Value,
                        ["chain"] = chains?.ContactChain, ["chainContacts"] = chains?.Contacts, ["chainContactGap"] = chains?.ContactGap,
                        ["renderedGeometry"] = geometry,
                        ["glaiveState"] = glaiveState,
                        ["glaiveVisible"] = glaive?.Model?.activeInHierarchy,
                        ["glaiveWalkingPitch"] = glaive?.WalkingPitch,
                        ["glaiveRenderers"] = glaive?.Model == null ? null : new JArray(glaive.Model.GetComponentsInChildren<Renderer>(true)
                            .Select(renderer => new JObject { ["name"] = renderer.name, ["bounds"] = renderer.bounds.ToString(), ["enabled"] = renderer.enabled })),
                        ["capture"] = WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                            capturePrefix + key + "-contact-" + contacts.Count + ".png", TheropodVisualPolicy.BodyRendererName) });
                    contactFrame = Time.frameCount; sampledContact = contacts.Count - 1;
                    if (compareAttackGrip && receipt["bearded-devil-matched-strike"] == null &&
                        InfernalVisualPolicy34.GlaiveContactSample(GlaiveBladeGap34(geometry, glaiveState), target.Corpulence + .65f,
                            GlaiveSameStrike34(glaiveState, glaiveState), (bool?)glaiveState?["visible"] == true, (float?)glaiveState?["pitch"]))
                        CaptureSameFrameGlaiveGrip34(owner, target, command, index, "rule-callback", receipt);
                } catch (Exception error) { errors.Add(error.ToString()); }
            };
            EventBus.Subscribe(observer);
            try {
                Vector3 destination; string lane, direction;
                Vector3 origin = Sprint24AiCombatLane(fixture.Caster, owner, target, 6f, out destination, out lane, out direction);
                PlaceExpandedSummoningUnit(owner, origin, fixture);
                PlaceExpandedSummoningUnit(target, fixture.Caster.Position + Vector3.forward * 40f, fixture);
                // Translocate grounds the view and the native agent settles on a
                // later frame. Reuse the presentation fixture's quiet boundary;
                // never count that placement correction as observed locomotion.
                int quiet = 0; Vector3 previous = owner.Position;
                foreach (int frame in WaitPresentation32(mode, () => quiet >= 3, 8, () => {
                    bool stable = owner.Commands.Empty && owner.View.MovementAgent.Velocity.sqrMagnitude < .0001f &&
                        Vector3.Distance(previous, owner.Position) < .01f && owner.Descriptor.State.CanAct;
                    quiet = stable ? quiet + 1 : 0; previous = owner.Position;
                })) yield return frame;
                origin = owner.Position;
                Vector3 supported; JObject ground;
                bool grounded = Cleanup2CreatureNativeGroundRoot(owner, origin, out supported, out ground) &&
                    Vector3.Distance(supported, origin) < .02f;
                receipt[key + "-move-ground"] = ground;
                if (!grounded) throw new InvalidOperationException("Infernal movement starts outside native ground support.");
                var move = new UnitMoveTo(destination, .5f); move.Init(owner);
                if (!move.CanStart) throw new InvalidOperationException("Native infernal move refused.");
                owner.Commands.Run(move); float velocity = 0; bool movingCapture = false;
                var movement = new JObject { ["start"] = SurveyVector(origin), ["goal"] = SurveyVector(destination),
                    ["lane"] = lane, ["queued"] = owner.Commands.Contains(move), ["before"] = Sprint27AiCommand(move) };
                var carry = key == InfernalVisualPolicy34.Barbazu ? owner.View.GetComponent<BarbazuGlaiveView34>() : null;
                string carryMode = carry == null || !ExpandedSummoningNativeProfilePolicy.TabletopS4GlaivePhase(phase)
                    ? null : phase == ExpandedSummoningNativeProfilePolicy.TabletopS4GlaiveNativeGripPhase ? "native-grip" : "corrected";
                if (carry != null) carry.ObserveNativeWalkingGrip = carryMode == "native-grip";
                var carryFrames = new JArray();
                if (carry != null) movement["glaiveCarry"] = carryFrames;
                receipt[key + "-move"] = movement;
                if (!owner.Commands.Contains(move)) throw new InvalidOperationException("Native move was not queued.");
                string cleanupControl = RuntimeTestRequestParser.KytonCleanupControl(_request, phase);
                if (cleanupControl == "shared-lease-contact" || cleanupControl == "shared-mode-contact")
                    ObserveKytonSharedLeaseAndContact(fixture, owner, target, observer, contacts,
                        cleanupControl == "shared-mode-contact");
                if (cleanupControl == "motion-replacement" || cleanupControl == "shared-two-actor-retirement" ||
                    cleanupControl == "shared-combat-input")
                {
                    fixture.InfernalMotionOwner = owner;
                    fixture.KytonIteratorAtCleanupControl = true;
                    yield return 0;
                    throw new InvalidOperationException("The outdoor motion iterator was not disposed at its control boundary.");
                }
                foreach (int frame in WaitPresentation32(mode, () => move.IsFinished, 25, () => {
                    velocity = Math.Max(velocity, owner.View.MovementAgent.Velocity.magnitude);
                    if (carry?.WalkingCarrySampled == true && (carryFrames.Count == 0 ||
                        (int)carryFrames.Last["frame"] != carry.LastRefreshUnityFrame))
                    {
                        var sample = new JObject { ["frame"] = carry.LastRefreshUnityFrame,
                            ["nativeGripLowEndHeight"] = carry.NativeLowEndHeight, ["renderedLowEndHeight"] = carry.RenderedLowEndHeight,
                            ["pitch"] = carry.WalkingPitch };
                        if (carryMode != null)
                        {
                            sample["butt"] = GlaiveEndFloor34(owner, carry.ButtPosition);
                            sample["tip"] = GlaiveEndFloor34(owner, carry.TipPosition);
                            var bound = new JArray();
                            for (int corner = 0; corner < carry.BoundCornerCount; corner++)
                            {
                                var point = GlaiveEndFloor34(owner, carry.BoundCorner(corner));
                                point["index"] = corner;
                                bound.Add(point);
                            }
                            sample["stockBoundCorners"] = bound;
                        }
                        carryFrames.Add(sample);
                    }
                    if (!movingCapture && Vector3.Distance(origin, owner.Position) > 1f) {
                        movement["movingImage"] = WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                            capturePrefix + key + "-move.png", TheropodVisualPolicy.BodyRendererName);
                        movement["captureFrame"] = Time.frameCount;
                        movement["captureCarryFrame"] = carry?.LastRefreshUnityFrame;
                        movingCapture = true;
                    }
                })) yield return frame;
                movement["after"] = Sprint27AiCommand(move); movement["end"] = SurveyVector(owner.Position);
                movement["travel"] = Vector3.Distance(origin, owner.Position); movement["velocity"] = velocity;
                movement["goalGap"] = Vector3.Distance(destination, owner.Position); movement["movingCapture"] = movingCapture;
                bool moved = move.IsFinished && Vector3.Distance(origin, owner.Position) > 1f && velocity > .01f && movingCapture;
                Sprint25Check(assertionPrefix + "-move-" + key, moved, movement,
                    "Native movement completes on the surveyed lane with actual motion and a retained frame.");
                if (!moved) throw new InvalidOperationException("Native infernal movement incomplete.");
                if (carryMode != null)
                {
                    var recorded = carryFrames.SelectMany(row => (JArray)row["stockBoundCorners"]).ToArray();
                    var missing = recorded.Count(value => value["signedClearance"].Type != JTokenType.Float);
                    bool complete = recorded.Length == carryFrames.Count * carry.BoundCornerCount && recorded.Length > 0 && missing == 0;
                    foreach (var row in carryFrames)
                    {
                        var corners = (JArray)row["stockBoundCorners"];
                        if (!complete) break;
                        var margins = new[] { corners.Take(4), corners.Skip(4) }.Select(end =>
                            end.Min(sample => (float)sample["end"][1]) - end.Max(sample => (float)sample["floor"]["groundHit"][1])).ToArray();
                        row["buttBoundClearance"] = margins[0];
                        row["bladeBoundClearance"] = margins[1];
                    }
                    float? minimum = complete ? (float?)carryFrames.Min(row =>
                        Math.Min((float)row["buttBoundClearance"], (float)row["bladeBoundClearance"])) : null;
                    bool valid = complete && (carryMode == "native-grip" ? minimum < -.005f : minimum >= -.005f);
                    var floorResult = new JObject { ["mode"] = carryMode, ["samples"] = carryFrames.Count,
                        ["missingFloor"] = missing, ["corners"] = recorded.Length,
                        ["meshName"] = carry.BladeMesh.sharedMesh.name,
                        ["meshReadable"] = carry.BladeMesh.sharedMesh.isReadable,
                        ["meshBoundsMin"] = SurveyVector(carry.BladeMesh.sharedMesh.bounds.min),
                        ["meshBoundsMax"] = SurveyVector(carry.BladeMesh.sharedMesh.bounds.max),
                        ["minimumClearance"] = minimum, ["captureCarryFrame"] = movement["captureCarryFrame"].DeepClone() };
                    receipt["bearded-devil-floor"] = floorResult;
                    Sprint25Check(assertionPrefix + "-glaive-local-floor", valid, floorResult,
                        "Control dips below local floor. Both stock bounding ends of every observed corrected sample clear the highest queried floor under their corners within 5 mm.");
                }
                foreach (int frame in WaitPresentation32(mode, () => owner.Commands.Empty && owner.View.MovementAgent.Velocity.sqrMagnitude < .0001f, 12)) yield return frame;
                var profile = InfernalMartialProfile34.For(owner);
                // The owned disposable faction uses the native non-player
                // PowerAttackWatcher, which turns PA on at the first roll.
                // Settle ON before these visual commands; OFF/live scaling
                // is a separate mechanics control, not inferred here.
                foreach (bool alternate in iceDevil ? new[] { false } : new[] { false, true }) {
                    if (alternate && key == InfernalVisualPolicy34.Barbazu) {
                        receipt[key + "-sets-before"] = InfernalEquipment34(owner);
                        int index = Enumerable.Range(0, owner.Body.HandsEquipmentSets.Count).Single(value =>
                            ReferenceEquals(owner.Body.HandsEquipmentSets[value].PrimaryHand.MaybeItem?.Blueprint, profile.Claw));
                        var change = new UnitSwitchHandEquipmentSet(index); owner.Commands.Run(change);
                        foreach (int frame in WaitPresentation32(mode, () => change.IsFinished, 20)) yield return frame;
                        receipt[key + "-sets-after"] = InfernalEquipment34(owner);
                        if (owner.Body.CurrentHandEquipmentSetIndex != index ||
                            !ReferenceEquals(owner.Body.PrimaryHand.MaybeWeapon?.Blueprint, profile.Claw)) throw new InvalidOperationException("Natural set switch failed.");
                    }
                    if (alternate && key == InfernalVisualPolicy34.Kyton) {
                        var blueprint = fixture.Blueprints.OfType<BlueprintAbility>().Single(value => value.name == "KMG_Summoning_Infernal_KytonChainDevil_DancingChains");
                        var ability = new AbilityData(owner.Descriptor.Abilities.GetAbility(blueprint));
                        var activate = new UnitUseAbility(ability, new TargetWrapper(owner)); owner.Commands.Run(activate);
                        foreach (int frame in WaitPresentation32(mode, () => activate.IsFinished, 20)) yield return frame;
                        if (!profile.ControlsOwnChains(owner)) throw new InvalidOperationException("Owned chain control failed.");
                    }
                    InfernalCombatLane34(fixture, owner, target, alternate ? (key == InfernalVisualPolicy34.Kyton ? 20 : 3) : 8);
                    if (key == InfernalVisualPolicy34.Barbazu)
                        foreach (int frame in Sprint22SetPowerAttack(owner, true)) yield return frame;
                    int start = trace.Rows.Count, contactStart = contacts.Count;
                    var attack = new UnitAttack(target) { ForceFullAttack = true, IsSingleAttack = false }; attack.Init(owner);
                    if (!attack.CanStart) throw new InvalidOperationException("Native infernal attack refused.");
                    var costs = new JArray();
                    using (var cost = new FirearmReviewCosts(owner, costs)) {
                        owner.Commands.Run(attack);
                        foreach (int frame in WaitPresentation32(mode, () => attack.IsFinished, 35, () => {
                            int lag = Time.frameCount - contactFrame;
                            if (sampledContact < 0 || lag < 1 || lag > 3) return;
                            kytonOwnership?.Require("weapon-contact follow-through");
                            var rendered = InfernalRenderedGeometry34(owner, target);
                            rendered["contactIndex"] = sampledContact; rendered["framesAfterContact"] = lag;
                            if (key == InfernalVisualPolicy34.Barbazu)
                            {
                                var state = GlaivePresentationState34(owner, target, attack);
                                var heldModel = owner.View.GetComponent<BarbazuGlaiveView34>();
                                var currentSwing = ReadGlaiveSwing34(attack, owner.Body.PrimaryHand.MaybeWeapon);
                                state["matchesContactReferences"] = ReferenceEquals(attack, sampledCommand) &&
                                    ReferenceEquals(owner.Body.PrimaryHand.MaybeWeapon, sampledWeapon) &&
                                    ReferenceEquals(heldModel?.Model, sampledModel) &&
                                    ReferenceEquals(heldModel?.BladeMesh?.GetComponent<MeshRenderer>(), sampledRenderer);
                                state["matchesContactSwing"] = sampledSwing.HasValue && currentSwing.HasValue &&
                                    sampledSwing.Value.Continues(currentSwing.Value);
                                state["swing"] = DescribeGlaiveSwing34(currentSwing);
                                rendered["glaiveState"] = state;
                            }
                            rendered["capture"] = WriteExpandedSummoningPartyCameraCapture(owner, _request.EvidenceDirectory,
                                capturePrefix + key + "-contact-" + sampledContact + "-after-" + lag + ".png", TheropodVisualPolicy.BodyRendererName);
                            renderedFrames.Add(rendered);
                            if (compareAttackGrip && lag == 1 && receipt["bearded-devil-matched-strike"] == null)
                            {
                                var callback = (JObject)contacts[sampledContact]["glaiveState"];
                                var state = (JObject)rendered["glaiveState"];
                                if (InfernalVisualPolicy34.GlaiveContactSample(GlaiveBladeGap34(rendered, state), target.Corpulence + .65f,
                                    GlaiveSameStrike34(callback, state), (bool?)state?["visible"] == true, (float?)state?["pitch"]))
                                    CaptureSameFrameGlaiveGrip34(owner, target, attack, sampledContact, "first-rendered-update", receipt);
                            }
                        })) yield return frame;
                        var rows = trace.Rows.Skip(start).Where(row => (string)row["event"] == "attack" && (string)row["owner"] == owner.UniqueId).ToArray();
                        var observed = contacts.Skip(contactStart).ToArray();
                        int expectedAttacks = iceDevil ? 5 : key == InfernalVisualPolicy34.Kyton ? 4 : 2;
                        var ends = trace.Rows.Skip(start).Where(x => (string)x["event"] == "command-end" &&
                            (int?)x["commandReference"] == System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(attack)).ToArray();
                        bool nativeExhausted = iceDevil && Sprint40NativeExhaustedAttack(attack, ends, expectedAttacks);
                        bool correct = attack.IsFinished && (attack.Result == UnitCommand.ResultType.Success || nativeExhausted) && rows.Length == expectedAttacks &&
                            observed.Length == expectedAttacks && errors.Count == 0 && observed.All(row => (bool)row["animationStarted"] && !string.IsNullOrEmpty((string)row["nativeClip"])) &&
                            (key != InfernalVisualPolicy34.Kyton || observed.All(row => (float)row["chainContactGap"] < .15f)) &&
                            (key != InfernalVisualPolicy34.Barbazu && !iceDevil || observed.All(row => (bool)row["glaiveVisible"] == !alternate));
                        var cell = new JObject { ["owner"] = owner.UniqueId, ["alternate"] = alternate, ["command"] = Sprint27AiCommand(attack),
                            ["nativePlan"] = attack.AllAttacks.Count, ["nativeExhausted"] = nativeExhausted,
                            ["nativeEnds"] = new JArray(ends), ["attacks"] = new JArray(rows), ["contacts"] = new JArray(observed),
                            ["costs"] = new JArray(costs.Select(value => value.DeepClone())) };
                        Sprint25Check(assertionPrefix + "-native-contact-" + key + "-" + alternate, correct, cell,
                            "One native full attack uses the correct alternative routine with actual animation/contact and no extra attacks.");
                        if (!correct) throw new InvalidOperationException("Infernal routine or live contact mismatch.");
                        if (iceDevil)
                        {
                            var profile40 = IceDevilMartialProfile40.For(owner);
                            var packetAttacks = rows.ToList();
                            var packetAttempts = new JArray();
                            int recordedPacketAttacks = 0;
                            for (int packetAttempt = 1; packetAttempt <= 4; packetAttempt++)
                            {
                                var attemptAttacks = packetAttacks.Skip(recordedPacketAttacks).ToArray();
                                recordedPacketAttacks = packetAttacks.Count;
                                var naturalHits = packetAttacks.Where(x => (bool?)x["hit"] == true &&
                                    ((string)x["weapon"] == profile40.Bite.AssetGuid ||
                                     (string)x["weapon"] == profile40.Tail.AssetGuid)).ToArray();
                                var coldNaturalHits = naturalHits.Where(x => ((JArray)x["damagePackets"])
                                    .Any(packet => (string)packet["energy"] == "Cold")).ToArray();
                                var spearHits = packetAttacks.Where(x => (bool?)x["hit"] == true &&
                                    (string)x["weapon"] == profile40.Spear.AssetGuid).ToArray();
                                bool spearFrost = spearHits.Length > 0 && spearHits.All(x =>
                                    ((JArray)x["damagePackets"]).Count(packet =>
                                        (string)packet["energy"] == "Cold" && (string)packet["dice"] == "1d6") == 1);
                                bool witnessedBoth = naturalHits.Any(x => (string)x["weapon"] == profile40.Bite.AssetGuid) &&
                                    naturalHits.Any(x => (string)x["weapon"] == profile40.Tail.AssetGuid);
                                packetAttempts.Add(new JObject {
                                    ["attempt"] = packetAttempt, ["attacks"] = new JArray(attemptAttacks),
                                    ["biteHitObserved"] = naturalHits.Any(x => (string)x["weapon"] == profile40.Bite.AssetGuid),
                                    ["tailHitObserved"] = naturalHits.Any(x => (string)x["weapon"] == profile40.Tail.AssetGuid),
                                    ["coldNaturalPackets"] = coldNaturalHits.Length });
                                bool terminal = witnessedBoth || coldNaturalHits.Length > 0 || packetAttempt == 4;
                                if (terminal)
                                {
                                    var packetRow = new JObject { ["nativeHitsBothNaturals"] = witnessedBoth,
                                        ["nativeSpearHits"] = spearHits.Length, ["spearSingleFrostPacket"] = spearFrost,
                                        ["coldNaturalHits"] = new JArray(coldNaturalHits), ["attempts"] = packetAttempts,
                                        ["attacks"] = new JArray(packetAttacks),
                                        ["classification"] = coldNaturalHits.Length > 0 ? "rules-failure" :
                                            witnessedBoth ? "observed-native-outcome" : "missing-stochastic-precondition" };
                                    bool packetsCorrect = witnessedBoth && coldNaturalHits.Length == 0 && spearFrost;
                                    Sprint25Check("sprint40-natural-cold-packets", packetsCorrect, packetRow,
                                        "Bounded real full attacks witness actual bite and tail hits carrying physical damage only; spear frost remains a separate weapon packet. Missing real hits cannot pass vacuously.");
                                    if (!packetsCorrect) throw new InvalidOperationException("Ice natural cold packets: " + packetRow["classification"]);
                                    break;
                                }

                                int cooldownFrames = 0;
                                DateTime cooldownDeadline = DateTime.UtcNow.AddSeconds(10);
                                while (owner.CombatState.Cooldown.StandardAction > 0f && cooldownFrames < 1200 &&
                                    DateTime.UtcNow < cooldownDeadline)
                                {
                                    cooldownFrames++; Game.Instance.IsPaused = false; yield return 0;
                                }
                                if (owner.CombatState.Cooldown.StandardAction > 0f)
                                    throw new InvalidOperationException("Natural packet retry cooldown did not clear.");
                                owner.Commands.RemoveFinishedAndUpdateQueue();
                                int retryStart = trace.Rows.Count, retryContactStart = contacts.Count;
                                var retry = new UnitAttack(target) { ForceFullAttack = true, IsSingleAttack = false };
                                retry.Init(owner);
                                if (!retry.CanStart) throw new InvalidOperationException("Natural packet retry attack refused.");
                                var retryCosts = new JArray();
                                using (var retryCost = new FirearmReviewCosts(owner, retryCosts))
                                {
                                    owner.Commands.Run(retry);
                                    foreach (int frame in WaitPresentation32(mode, () => retry.IsFinished, 35)) yield return frame;
                                }
                                var retryRows = trace.Rows.Skip(retryStart).Where(row =>
                                    (string)row["event"] == "attack" && (string)row["owner"] == owner.UniqueId).ToArray();
                                var retryContacts = contacts.Skip(retryContactStart).ToArray();
                                var retryEnds = trace.Rows.Skip(retryStart).Where(x => (string)x["event"] == "command-end" &&
                                    (int?)x["commandReference"] == System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(retry)).ToArray();
                                bool retryExhausted = Sprint40NativeExhaustedAttack(retry, retryEnds, expectedAttacks);
                                bool retryExact = retry.IsFinished && (retry.Result == UnitCommand.ResultType.Success || retryExhausted) &&
                                    retryRows.Length == expectedAttacks && retryContacts.Length == expectedAttacks && errors.Count == 0;
                                packetAttempts.Add(new JObject { ["retryAfterAttempt"] = packetAttempt,
                                    ["cooldownFrames"] = cooldownFrames, ["command"] = Sprint27AiCommand(retry),
                                    ["nativeExhausted"] = retryExhausted, ["attacks"] = new JArray(retryRows),
                                    ["contacts"] = new JArray(retryContacts), ["costs"] = retryCosts,
                                    ["exactFullRoutine"] = retryExact });
                                if (!retryExact) throw new InvalidOperationException("Natural packet retry routine mismatch.");
                                packetAttacks.AddRange(retryRows);
                            }
                        }
                        if (key == InfernalVisualPolicy34.Kyton) {
                            var frames = renderedFrames.Where(row => (int)row["contactIndex"] >= contactStart).ToArray();
                            bool followThrough = frames.Any(row => !(bool)row["chainResting"]);
                            Sprint25Check(assertionPrefix + "-chain-rendered-follow-through-" + alternate, followThrough,
                                new JObject { ["owner"] = owner.UniqueId, ["frames"] = new JArray(frames) },
                                "Native contact survives into ordinary rendered frames instead of resetting before the next presentation update.");
                            if (!followThrough) throw new InvalidOperationException("Native chain contact has no rendered follow-through.");
                        }
                        if (!alternate && key == InfernalVisualPolicy34.Barbazu) {
                            // The synchronous rule can precede Unity's presentation update. Keep
                            // the rule sample and only the first following frame of that same event.
                            var perStrike = new JArray();
                            for (int index = contactStart; index < contacts.Count; index++) {
                                var ruleState = (JObject)contacts[index]["glaiveState"];
                                float? atRule = GlaiveBladeGap34(contacts[index]["renderedGeometry"], ruleState);
                                var firstRendered = renderedFrames.FirstOrDefault(row => (int)row["contactIndex"] == index &&
                                    (int)row["framesAfterContact"] == 1);
                                var renderedState = (JObject)firstRendered?["glaiveState"];
                                float? next = GlaiveBladeGap34(firstRendered, renderedState);
                                float limit = target.Corpulence + .65f;
                                bool ruleQualifies = InfernalVisualPolicy34.GlaiveContactSample(atRule, limit,
                                    GlaiveSameStrike34(ruleState, ruleState), (bool?)ruleState?["visible"] == true, (float?)ruleState?["pitch"]);
                                bool renderedQualifies = InfernalVisualPolicy34.GlaiveContactSample(next, limit,
                                    GlaiveSameStrike34(ruleState, renderedState), (bool?)renderedState?["visible"] == true, (float?)renderedState?["pitch"]);
                                bool reaches = ruleQualifies || renderedQualifies;
                                perStrike.Add(new JObject { ["contactIndex"] = index, ["atRule"] = atRule,
                                    ["firstRenderedFrame"] = next, ["ruleQualifies"] = ruleQualifies,
                                    ["renderedQualifies"] = renderedQualifies, ["reaches"] = reaches });
                            }
                            bool contact = perStrike.Count == observed.Length && perStrike.All(row => (bool)row["reaches"]);
                            Sprint25Check(assertionPrefix + "-glaive-measured-contact", contact,
                                new JObject { ["contacts"] = new JArray(observed), ["strikeSamples"] = perStrike },
                                "Every attributed strike reaches in the rule frame or its first rendered frame, with the walking correction inactive.");
                            if (!contact) throw new InvalidOperationException("Native glaive blade misses its visual contact envelope.");
                            if (compareAttackGrip)
                            {
                                var sameFrame = (JObject)receipt["bearded-devil-matched-strike"];
                                Sprint25Check(assertionPrefix + "-glaive-matched-strike-grip", (bool?)sameFrame?["sameVisibleGrip"] == true,
                                    sameFrame ?? new JObject(), "The two walking-control states preserve one visible native strike grip under identical frame lighting.");
                            }
                        }
                        if (alternate && key == InfernalVisualPolicy34.Barbazu) {
                            bool bothHit = rows.All(row => (bool)row["hit"]);
                            var beard = trace.Rows.Skip(start).Where(row => (string)row["event"] == "damage" &&
                                (string)row["owner"] == owner.UniqueId && (string)row["target"] == target.UniqueId &&
                                !(bool)row["hasAttackRoll"] && ((JArray)row["packets"]).Any(packet => (string)packet["dice"] == "1d8")).ToArray();
                            bool conditional = beard.Length == (bothHit ? 1 : 0);
                            Sprint25Check(assertionPrefix + "-beard-observed-condition", conditional, new JObject {
                                ["bothNativeClawsHit"] = bothHit, ["beardEvents"] = new JArray(beard),
                                ["command"] = Sprint27AiCommand(attack) },
                                "Beard's separate native damage packet occurs exactly when both claws of this command hit the same target; natural misses stay recorded.");
                            if (!conditional) throw new InvalidOperationException("Observed Beard condition differs.");
                        }
                    }
                    owner.Commands.InterruptAll(command => true); owner.Commands.RemoveFinishedAndUpdateQueue();
                    foreach (int frame in WaitPresentation32(mode, () => owner.Commands.Empty &&
                        (owner.View.GetComponent<KytonChainVisual34>()?.Resting ?? true), 10)) yield return frame;
                }
            } finally {
                bool ownsCleanup = false;
                try
                {
                    EventBus.Unsubscribe(observer);
                    fixture.InfernalMotionObserverReleased = fixture.OwnedSummonCapture == null ||
                        !InfernalContactObserverRegistered(observer);
                    ownsCleanup = (fixture.OwnedSummonCapture == null || CanUseKytonFixtureWorld(fixture)) &&
                        (kytonOwnership?.Current("motion cleanup") ?? true);
                    if (ownsCleanup)
                    {
                        bool kyton = fixture.OwnedSummonCapture != null;
                        if (kyton) fixture.KytonCombatRefreshPending = true;
                        ownsCleanup = CleanKytonActorCommands(fixture, owner);
                        if (ownsCleanup && target.IsInCombat) target.LeaveCombat();
                        if (kyton) ownsCleanup = ownsCleanup && RefreshKytonCombatIfOwed(fixture);
                        else Game.Instance.Player.UpdateIsInCombat();
                        fixture.InfernalMotionCleanupApplied = ownsCleanup;
                    }
                }
                finally
                {
                    mode.Release(restorePause: ownsCleanup);
                    fixture.InfernalMotionLeaseReleased = !Cleanup2NativeDefaultPending;
                }
            }
        }
    }
}
