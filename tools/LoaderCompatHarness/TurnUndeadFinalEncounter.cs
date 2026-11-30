using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string ChannelResistance = "a9ac84c6f48b491438f91bb237bc9212";
        private const double ThirtyFeetMeters = 9.144;
        private Action restoreTurnCombat;

        private IEnumerable<object> FinalTurnBased()
        {
            var game = Game.Instance;
            var caster = game.Player.MainCharacter.Value;
            if (game.Player.IsInCombat || CombatController.IsInTurnBasedCombat())
            {
                problems.Add("the disposable turn-based fixture was already in combat");
                yield break;
            }
            game.IsPaused = true;
            SilenceArea();
            Level(caster, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            var positive = Blueprint<BlueprintFeature>(ChannelPositive);
            if (!caster.Descriptor.HasFact(positive)) caster.Descriptor.AddFact(positive);
            if (!caster.Descriptor.HasFact(Feat)) caster.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            caster.Descriptor.Resources.Restore(pool);
            int poolBefore = caster.Descriptor.Resources.GetResourceAmount(pool);
            caster.Stats.Initiative.BaseValue = 100;
            trace.Tracked.Add(caster);
            var zombie = SpawnNative(ZombieLord, "turnBasedZombie", ObstacleAnalyzer.TraceAlongNavmesh(caster.Position, caster.Position + forward * 2f));
            zombie.Stats.SaveWill.BaseValue = -100;
            zombie.Stats.Initiative.BaseValue = 90;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            var controller = game.TurnBasedCombatController;
            var attacks = new AttackTrace(caster);
            IDisposable attackSubscription = EventBus.Subscribe(attacks);
            restoreTurnCombat = () =>
            {
                TurnUndeadObserverRules.ReleaseHandle(ref attackSubscription);
                zombie.CombatState.LeaveCombat();
                caster.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                if (CombatController.IsInTurnBasedCombat() || game.Player.IsInCombat ||
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue != wasEnabled)
                    throw new InvalidOperationException("native turn-based and party combat state did not restore");
                restoreTurnCombat = null;
            };
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                caster.JoinCombat();
                zombie.JoinCombat();
                zombie.Memory.Add(caster).Visible = true;
                if (!caster.Memory.Contains(zombie)) caster.Memory.Add(zombie);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                Func<bool> ready = () => controller.CurrentTurn?.Unit == caster && !controller.WaitingForUI.Value &&
                    (controller.CurrentTurn.Status == TurnController.TurnStatus.Preparing ||
                        controller.CurrentTurn.Status == TurnController.TurnStatus.Acting);
                foreach (object step in Settle(0, 25, ready)) yield return step;
                var turn = controller.CurrentTurn;
                var observed = new JObject
                {
                    ["combatMode"] = CombatController.IsInTurnBasedCombat(), ["round"] = controller.RoundNumber,
                    ["initialized"] = controller.Initialized, ["waitingForUi"] = controller.WaitingForUI.Value,
                    ["roster"] = Strings(controller.SortedUnits.Select(unit => unit.Blueprint.name)),
                    ["turnStatus"] = turn?.Status.ToString(),
                    ["exactCurrentActor"] = turn != null && turn.Unit == caster,
                    ["standardBefore"] = turn == null ? null : turn.ActionsStates.Standard.Type.ToString(),
                    ["cooldownBefore"] = caster.CombatState.Cooldown.StandardAction
                };
                result["turnBased"] = observed;
                AbilityData action = ActionData(caster, "Cleric");
                if (!(bool)observed["combatMode"] || !ready() || action == null || !action.IsAvailableForCast)
                {
                    problems.Add("the real turn controller did not give the disposable cleric a usable turn");
                    yield break;
                }
                turnSource = action.Blueprint.AssetGuid;
                int seq = Seq;
                var command = new UnitUseAbility(action, new TargetWrapper(caster));
                caster.Commands.Run(command);
                foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
                observed["commandResult"] = command.Result.ToString();
                observed["standardAfter"] = turn.ActionsStates.Standard.Type.ToString();
                observed["roundAfter"] = controller.RoundNumber;
                observed["cooldownAfter"] = caster.CombatState.Cooldown.StandardAction;
                observed["poolBefore"] = poolBefore;
                observed["poolAfter"] = caster.Descriptor.Resources.GetResourceAmount(pool);
                observed["saves"] = Saves(zombie, seq);
                observed["opportunityAttacks"] = attacks.OpportunityAttacks;
                observed["abilityProvokes"] = action.ProvokeAttackOfOpportunity;
                observed["hostileDistance"] = Vector3.Distance(zombie.Position, caster.Position);
                observed["targetVisibleThreat"] = zombie.IsEnemy(caster) && zombie.HasLOS(caster) &&
                    zombie.Memory.ContainsVisible(caster) && caster.Descriptor.State.IsConscious;
                if (!command.IsFinished || command.IsIgnoreCooldown || attackSubscription == null || attacks.OpportunityAttacks != 0 ||
                    action.ProvokeAttackOfOpportunity || !(bool)observed["targetVisibleThreat"] ||
                    (float)observed["cooldownAfter"] <= (float)observed["cooldownBefore"] ||
                    (int)observed["poolBefore"] - (int)observed["poolAfter"] != 1 || Saves(zombie, seq).Count != 1)
                    problems.Add("native turn did not record one save and one standard action without an opportunity attack");
                if (FleeingOn(zombie) == null)
                {
                    problems.Add("the turn did not leave a native flight effect for the recovery observation");
                    yield break;
                }
                var recoverySeq = Seq;
                turn.ForceToEnd(true);
                typeof(TurnController).GetMethod("End", Any).Invoke(turn, null);
                Vector3 start = zombie.Position;
                float startDistance = Vector3.Distance(start, caster.Position);
                UnitMoveTo fleeMove = null;
                bool targetTurnSeen = false;
                bool fledOnOwnTurn = false;
                foreach (object step in Settle(0, 35, () =>
                {
                    if (controller.CurrentTurn?.Unit == zombie)
                    {
                        targetTurnSeen = true;
                        if (zombie.Commands.Move != null) fleeMove = zombie.Commands.Move;
                        fledOnOwnTurn |= FleeingOn(zombie) != null && fleeMove != null &&
                            Vector3.Distance(zombie.Position, caster.Position) > startDistance + 0.5f;
                    }
                    return fledOnOwnTurn && Saves(zombie, recoverySeq).Count > 0;
                })) yield return step;
                observed["flight"] = new JObject
                {
                    ["currentActorObserved"] = targetTurnSeen,
                    ["nativeMove"] = fleeMove?.GetType().Name,
                    ["distanceBefore"] = startDistance,
                    ["distanceAfter"] = Vector3.Distance(zombie.Position, caster.Position),
                    ["movementObservedWhileAffectedOnOwnTurn"] = fledOnOwnTurn
                };
                if (!fledOnOwnTurn) problems.Add("the affected target did not show native flight during its turn");
                observed["recovery"] = Saves(zombie, recoverySeq);
                observed["roundAtRecovery"] = controller.RoundNumber;
                if (Saves(zombie, recoverySeq).Count == 0 ||
                    (int)observed["poolAfter"] != caster.Descriptor.Resources.GetResourceAmount(pool))
                    problems.Add("the native turn-based round did not show owned recovery without an extra charge");
            }
            finally { restoreTurnCombat(); }
        }

        private sealed class AttackTrace : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            private readonly UnitEntityData caster;
            internal int OpportunityAttacks { get; private set; }
            internal AttackTrace(UnitEntityData caster) { this.caster = caster; }
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (evt.IsAttackOfOpportunity && evt.Target == caster) OpportunityAttacks++;
            }
        }

        private IEnumerable<object> FinalEncounter(bool cotw)
        {
            bool providerPublished = ((string)result["cotw"] ?? "").StartsWith("present ", StringComparison.Ordinal);
            if (providerPublished != cotw)
            {
                problems.Add("the native encounter is running in an unexpected Call of the Wild profile");
                yield break;
            }
            Game.Instance.IsPaused = true;
            SilenceArea();
            UnitEntityData caster = FinalCaster("EncounterCleric", Alignment.NeutralGood);
            Level(caster, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            if (!caster.Descriptor.HasFact(Blueprint<BlueprintFeature>(ChannelPositive)))
                caster.Descriptor.AddFact(Blueprint<BlueprintFeature>(ChannelPositive));
            caster.Descriptor.AddFact(Feat);
            caster.Stats.Charisma.BaseValue = 18;
            UnitEntityData inner = SpawnNative(Skeleton, "inside30ft", origin);
            UnitEntityData outer = SpawnNative(Skeleton, "outside30ft", origin);
            inner.Position = BoundarySpot((float)ThirtyFeetMeters + inner.View.Corpulence - 0.30f);
            outer.Position = BoundarySpot((float)ThirtyFeetMeters + outer.View.Corpulence + 0.30f);
            UnitEntityData resistant = SpawnNative(ZombieLord, "resistantLord", Spot(2, -2));
            UnitEntityData living = SpawnFriendly("living", Spot(3, -2));
            UnitEntityData protectedUnit = SpawnNative(Skeleton, "protectedSkeleton", Spot(3, 2));
            UnitEntityData[] targets = { inner, outer, resistant, living, protectedUnit };
            Game.Instance.IsPaused = true;
            var resistance = Blueprint<BlueprintFeature>(ChannelResistance);
            if (!resistant.Descriptor.HasFact(resistance)) resistant.Descriptor.AddFact(resistance);
            foreach (UnitEntityData target in targets) target.Descriptor.Damage = 1;
            // Track protects spawned fixtures by default. This target must be capable of dying.
            inner.Descriptor.State.Immortality.Release();
            inner.Descriptor.Damage = inner.Stats.HitPoints.ModifiedValue - 1;
            foreach (UnitEntityData target in new[] { inner, resistant, protectedUnit }) target.Stats.SaveWill.BaseValue = -100;
            protectedUnit.Descriptor.State.AddConditionImmunity(UnitCondition.Frightened);
            // Xavorn's Cross adds +2 only to the native negative-channel action.
            caster.Descriptor.AddFact(Blueprint<BlueprintFeature>("35f473c44b5a94b42898be80f3248ca0"));

            if (cotw)
            {
                caster.Descriptor.AddFact(Blueprint<BlueprintFeature>("7d889a050d93463190363c878429788c"));
                caster.Descriptor.AddFact(Blueprint<BlueprintFeature>("bb0fe48b8b1b44d4af7457418d1f9299"));
                caster.Descriptor.Buffs.AddBuff(Blueprint<BlueprintBuff>("29309c014a0247ecbcc2db43b6f5acaa"), caster, TimeSpan.FromSeconds(120));
                var affinity = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>()
                    .Where(feature => feature.ComponentsArray.Any(component => component != null &&
                        component.GetType().FullName == "CallOfTheWild.UndeadMechanics.ConsiderUndeadForHealing"))
                    .OrderBy(feature => feature.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
                if (affinity != null) living.Descriptor.AddFact(affinity);
                result["affinityFeature"] = affinity?.AssetGuid;
                result["livingHasUndeadFact"] = living.Descriptor.HasFact(Blueprint<BlueprintUnitFact>(UndeadType));
                result["livingHasNegativeAffinity"] = living.Descriptor.IsUndead;
                if (affinity == null || (bool)result["livingHasUndeadFact"] || !(bool)result["livingHasNegativeAffinity"])
                    problems.Add("the installed provider did not supply a living negative-energy-affinity control");
            }

            yield return null;
            var action = ActionData(caster, "Cleric");
            if (action == null || !action.IsAvailableForCast) { problems.Add("encounter action unavailable"); yield break; }
            turnSource = action.Blueprint.AssetGuid;
            int expectedDc = 10 + 4 / 2 + 4 + (cotw ? 6 : 0);
            var before = targets.ToDictionary(u => u.UniqueId, u => Unit(u, caster));
            var factions = targets.ToDictionary(u => u.UniqueId, u => u.Faction);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            int poolBefore = caster.Descriptor.Resources.GetResourceAmount(pool);
            int seq = Seq;
            float standardBefore = caster.CombatState.Cooldown.StandardAction;
            var command = new UnitUseAbility(action, new TargetWrapper(caster));
            caster.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            double innerDistance = (double)before[inner.UniqueId]["distance"];
            double outerDistance = (double)before[outer.UniqueId]["distance"];
            double innerEffective = innerDistance - inner.View.Corpulence;
            double outerEffective = outerDistance - outer.View.Corpulence;
            var evidence = new JObject
            {
                ["expectedDc"] = expectedDc, ["available"] = true, ["metamagic"] = action.Blueprint.AvailableMetamagic.ToString(),
                ["type"] = action.Blueprint.Type.ToString(), ["commandType"] = command.Type.ToString(), ["commandResult"] = command.Result.ToString(),
                ["standardCooldownBefore"] = standardBefore, ["standardCooldownAfter"] = caster.CombatState.Cooldown.StandardAction,
                ["poolBefore"] = poolBefore, ["poolAfter"] = caster.Descriptor.Resources.GetResourceAmount(pool),
                ["inside"] = Unit(inner, caster), ["outside"] = Unit(outer, caster), ["resistant"] = Unit(resistant, caster),
                ["protected"] = Unit(protectedUnit, caster), ["living"] = Unit(living, caster),
                ["insideDistanceAtQueue"] = innerDistance, ["outsideDistanceAtQueue"] = outerDistance,
                ["insideEffectiveDistance"] = innerEffective, ["outsideEffectiveDistance"] = outerEffective,
                ["protectedSaves"] = Saves(protectedUnit, seq),
                ["resistantInitial"] = Saves(resistant, seq), ["resistantWillWithoutRule"] = before[resistant.UniqueId]["saveWill"],
                ["insideSaves"] = Saves(inner, seq),
                ["insideMortal"] = new JObject
                {
                    ["immortality"] = inner.Descriptor.State.Immortality.Count != 0,
                    ["hpBefore"] = inner.Stats.HitPoints.ModifiedValue - (int)before[inner.UniqueId]["damage"],
                    ["hpAfter"] = inner.Stats.HitPoints.ModifiedValue - inner.Descriptor.Damage,
                    ["alive"] = !inner.Descriptor.State.IsDead && !inner.Destroyed,
                    ["affected"] = FleeingOn(inner) != null
                }
            };
            result["encounter"] = evidence;
            if (innerEffective >= ThirtyFeetMeters || outerEffective <= ThirtyFeetMeters ||
                Math.Abs(innerEffective - ThirtyFeetMeters) > 0.55 || Math.Abs(outerEffective - ThirtyFeetMeters) > 0.55)
                problems.Add("the navmesh did not provide both controls close to the 30-foot boundary");
            Judge("inside 30 feet", inner, true, seq, expectedDc);
            JToken mortal = evidence["insideMortal"];
            if ((bool)mortal["immortality"] || (int)mortal["hpBefore"] != 1 || (int)mortal["hpAfter"] != 1 ||
                !(bool)mortal["alive"] || !(bool)mortal["affected"])
                problems.Add("a mortal one-HP target was not observed alive and fleeing after a failed save");
            Judge("outside 30 feet", outer, false, seq, expectedDc);
            Judge("living control", living, false, seq, expectedDc);
            Judge("channel-resistant undead", resistant, true, seq, expectedDc);
            if (protectedUnit.Descriptor.State.HasCondition(UnitCondition.Frightened))
                problems.Add("Turn put the protected skeleton in the Frightened condition");
            if ((int)evidence["poolBefore"] - (int)evidence["poolAfter"] != 1 || !command.IsFinished || command.IsIgnoreCooldown)
                problems.Add("encounter command did not finish using exactly one use and native cooldown");
            if (targets.Any(u => (int)before[u.UniqueId]["damage"] != u.Descriptor.Damage || factions[u.UniqueId] != u.Faction) ||
                trace.Events.Any(e => (string)e["what"] == "heal" || (string)e["what"] == "damage"))
                problems.Add("a target's HP or faction changed during Turn");

            JObject initial = Saves(resistant, seq).OfType<JObject>().FirstOrDefault();
            if (initial == null || (int)initial["total"] - (int)initial["natural"] - (int)evidence["resistantWillWithoutRule"] != 4)
                problems.Add("the channel resistance initial save did not add exactly +4");
            if (FleeingOn(resistant) != null)
            {
                int recoverySeq = Seq;
                // A successful save removes Frightened and its Will penalty before this wait returns.
                int willBeforeRecovery = resistant.Stats.SaveWill.ModifiedValue;
                foreach (object step in Settle(7, 25f, () => Saves(resistant, recoverySeq).Count > 0)) yield return step;
                var recovery = Saves(resistant, recoverySeq);
                evidence["resistantRecoveryWillWithoutRule"] = willBeforeRecovery;
                evidence["resistantRecovery"] = recovery;
                evidence["resistantRecoveryPool"] = caster.Descriptor.Resources.GetResourceAmount(pool);
                if (recovery.Count == 0 || recovery.Any(s => (int)s["dc"] != expectedDc ||
                    (int)s["total"] - (int)s["natural"] - willBeforeRecovery != 4))
                    problems.Add("intelligent recovery did not preserve the DC and resistance modifier");
                if ((int)evidence["resistantRecoveryPool"] != (int)evidence["poolAfter"])
                    problems.Add("recovery used another channel charge");
            }
            else problems.Add("the channel-resistant target did not fail its initial save, so its recovery coverage is incomplete");

            if (cotw)
            {
                var harm = Blueprint<BlueprintAbility>("279447a6bf2d3544d93a0a39c3b8e91d");
                int nativeSeq;
                turnSource = harm.AssetGuid;
                int beforeNative = caster.Descriptor.Resources.GetResourceAmount(pool);
                var native = CastVariant(caster, harm, out nativeSeq);
                foreach (object step in WaitFor(native)) yield return step;
                var nativeHarm = new JObject
                {
                    ["action"] = harm.AssetGuid, ["available"] = native.Available, ["command"] = native.Command?.Result.ToString(),
                    ["resourceBefore"] = beforeNative, ["resourceAfter"] = caster.Descriptor.Resources.GetResourceAmount(pool),
                    ["livingSaves"] = Saves(living, nativeSeq)
                };
                result["existingNativeHarm"] = nativeHarm;
                if (!native.Available || native.Command?.Result.ToString() != "Success" || (int)nativeHarm["resourceBefore"] -
                    (int)nativeHarm["resourceAfter"] != 1 || Saves(living, nativeSeq).Count != 1)
                    problems.Add("the installed native positive harm variant did not use its existing pool and affinity-aware delivery");

                var healAbility = Blueprint<BlueprintAbility>("f5fc9a1a2a3c1a946a31b320d1dd31b2");
                caster.Descriptor.Damage = 3;
                int beforeHeal = caster.Descriptor.Resources.GetResourceAmount(pool);
                var heal = CastVariant(caster, healAbility, out nativeSeq);
                foreach (object step in WaitFor(heal)) yield return step;
                result["existingNativeHeal"] = new JObject
                {
                    ["action"] = healAbility.AssetGuid, ["available"] = heal.Available, ["command"] = heal.Command?.Result.ToString(),
                    ["resourceBefore"] = beforeHeal, ["resourceAfter"] = caster.Descriptor.Resources.GetResourceAmount(pool),
                    ["damageBefore"] = 3, ["damageAfter"] = caster.Descriptor.Damage
                };
                if (!heal.Available || heal.Command?.Result.ToString() != "Success" ||
                    beforeHeal - caster.Descriptor.Resources.GetResourceAmount(pool) != 1 || caster.Descriptor.Damage >= 3)
                    problems.Add("the installed native positive heal variant did not use its existing pool and heal the living caster");
            }
        }

        private Vector3 BoundarySpot(float meters)
        {
            return Enumerable.Range(0, 32).Select(i => origin + Quaternion.Euler(0, 11.25f * i, 0) * forward * meters)
                .Select(target => ObstacleAnalyzer.TraceAlongNavmesh(origin, target))
                .OrderBy(target => Math.Abs(Vector3.Distance(origin, target) - meters)).First();
        }
    }
}
