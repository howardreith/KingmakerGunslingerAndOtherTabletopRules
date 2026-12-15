using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Use an ordinary mid-range die on the observed creatures. Their native bonuses determine the result.
        private sealed class CartridgeSaves : IGlobalRulebookHandler<RuleSavingThrow>
        {
            internal readonly HashSet<UnitEntityData> Tracked = new HashSet<UnitEntityData>();
            internal readonly JArray Rows = new JArray();
            public void OnEventAboutToTrigger(RuleSavingThrow evt)
            {
                if (Tracked.Contains(evt.Initiator)) UnityEngine.Random.InitState(SeedD20(10));
            }
            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                if (!Tracked.Contains(evt.Initiator)) return;
                Rows.Add(new JObject { ["who"] = evt.Initiator.UniqueId, ["type"] = evt.Type.ToString(),
                    ["dc"] = evt.DifficultyClass, ["natural"] = evt.D20.Value, ["passed"] = evt.IsPassed,
                    ["time"] = Now(), ["caster"] = evt.Reason?.Context?.MaybeCaster?.UniqueId });
            }
            internal int Count(UnitEntityData who, string type, int dc)
            {
                return Rows.Count(r => (string)r["who"] == who.UniqueId && (string)r["type"] == type && (int)r["dc"] == dc);
            }
        }

        private static ItemEntityWeapon attachmentFaultItem;
        private static int attachmentFaults;
        private static void FailAttachedFixture(object item)
        {
            if (!ReferenceEquals(item, attachmentFaultItem)) return;
            attachmentFaults++;
            throw new InvalidOperationException("Gun Chemist fixture fault after attaching the exact item");
        }

        private IEnumerator<object> GunChemistRiderBoundaries()
        {
            var chemist = CartridgeChemist(18, out var pistol, out var blunderbuss);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var next = Toggle(chemist);
            var cartridges = Cartridges();
            var events = new CartridgeSaves();
            var rows = new JObject { ["saves"] = events.Rows };
            Record["riderBoundaries"] = rows;
            Vector3 ahead = chemist.Position + chemist.OrientationDirection * 5f;
            Vector3 side = Vector3.Cross(chemist.OrientationDirection, Vector3.up).normalized;
            EventBus.Subscribe(events);
            try
            {
                using (var ammo = new AmmunitionScope())
                {
                    ammo.Exactly(20, 20, 0);
                    Game.Instance.Player.Inventory.Add((BlueprintItem)Member(cartridges, "Flare"), 4);
                    // Throw only on this fixture item, after its real enchantment and pool debit.
                    SetState(pistol, EmptyNormal());
                    chemist.Descriptor.Resources.Restore(resource);
                    next.IsOn = true;
                    var rollback = new JObject { ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                    rows["attachmentFailure"] = rollback;
                    var method = Product(GunChemistRuntimeType).GetNestedType("Carrier", Any).GetMethod("Attach", Any);
                    var patch = HarmonyInstance.Create("kmg.loadercompat.gunchemist.attachment-fault");
                    attachmentFaults = 0;
                    try
                    {
                        attachmentFaultItem = pistol;
                        patch.Patch(method, null, new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("FailAttachedFixture", Any)));
                        rollback["failedReload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    }
                    finally
                    {
                        attachmentFaultItem = null;
                        patch.Unpatch(method, HarmonyPatchType.Postfix, patch.Id);
                    }
                    rollback["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                    rollback["faultCount"] = attachmentFaults;
                    Expect(attachmentFaults == 1 && Unchanged((JObject)rollback["before"], (JObject)rollback["after"]) &&
                        (bool)rollback["after"]["intentArmed"], "attachment failure did not restore the item, supply, use and intent");
                    rollback["retry"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    rollback["afterRetry"] = ReloadSnapshot(chemist, pistol, next, ammo);
                    Expect((bool)rollback["retry"]["attachmentCommitted"] && (int)rollback["before"]["uses"] -
                        (int)rollback["afterRetry"]["uses"] == 1, "attachment retry did not spend exactly one use");
                    Game.Instance.IsPaused = false;
                    UnitEntityData warm = Dummy(chemist, ahead);
                    yield return GameSeconds(0.5);
                    var warmShot = new JObject();
                    rows["warmup"] = warmShot;
                    foreach (object wait in DeliveryShot(chemist, warm, pistol, resource, next, false, 19, warmShot, reload: false)) yield return wait;
                    RemoveWitness(warm);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);

                    foreach (string test in new[] { "choking", "exploding", "flare" })
                    {
                        Game.Instance.IsPaused = true;
                        var row = new JObject();
                        rows[test] = row;
                        UnitEntityData direct = Dummy(chemist, ahead);
                        bool flare = test == "flare";
                        var left = Dummy(chemist, ahead + side * (flare ? 6.08f : 1.1f));
                        var right = Dummy(chemist, ahead - side * (flare ? 6.12f : 1.1f));
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(0.5);
                        foreach (var unit in new[] { direct, left, right })
                        {
                            Pin(unit, true);
                            events.Tracked.Add(unit);
                        }
                        row["direct"] = direct.UniqueId;
                        row["left"] = left.UniqueId;
                        row["right"] = right.UniqueId;
                        if (flare)
                        {
                            left.Position = direct.Position + side * 6.08f;
                            right.Position = direct.Position - side * 6.12f;
                        }
                        right.Descriptor.Stats.Dexterity.BaseValue = 90;
                        Game.Instance.IsPaused = true;
                        var features = (IDictionary)Member(set, "ConversionFeatures");
                        var modes = (IDictionary)Member(set, "ConversionToggles");
                        ActivatableAbility choice;
                        if (test == "choking")
                        {
                            chemist.Descriptor.AddFact((BlueprintFeature)features["choking-bomb"]);
                            choice = Owned(chemist, (BlueprintActivatableAbility)modes[7]);
                        }
                        else if (test == "exploding")
                        {
                            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
                            choice = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
                        }
                        else choice = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseFlare"));
                        choice.IsOn = true;
                        int previous = observer.Damage.Count;
                        row["edgeInsideMetres"] = Vector3.Distance(direct.Position, left.Position);
                        row["edgeOutsideMetres"] = Vector3.Distance(direct.Position, right.Position);
                        foreach (object step in DeliveryShot(chemist, direct, pistol, resource, next, true, 19, row)) yield return step;
                        choice.IsOn = false;
                        row["cartridgeResolution"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
                        var damage = observer.Damage.Skip(previous).OfType<JObject>().Where(r => (bool?)r["fromShooter"] == true &&
                            (string)r["kind"] == "hitPoints").ToList();
                        row["ownDamage"] = new JArray(damage);
                        if (test == "choking")
                        {
                            var buff = direct.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.AssetGuid == ChokingRiderBuffGuid);
                            row["initialDuration"] = buff == null ? -1 : (buff.EndTime - Game.Instance.TimeController.GameTime).TotalSeconds;
                            direct.Descriptor.Stats.Constitution.BaseValue = 90;
                            Game.Instance.IsPaused = false;
                            yield return GameSeconds(7.0);
                            row["removed"] = !HasBuffGuid(direct, ChokingRiderBuffGuid);
                            Expect(buff != null && events.Count(direct, "Fortitude", 18) >= 2 && (bool)row["removed"] &&
                                (int)row["ownWeaponDamage"] > 0 && (int)row["ownSeparateDamage"] == 0,
                                "Choking: failed initial save, successful repeat save, or preserved base shot missing");
                        }
                        else if (test == "exploding")
                        {
                            Func<UnitEntityData, int[]> splash = u => damage.Where(r => (string)r["target"] == u.Blueprint.name &&
                                !(bool)r["hasAttackRoll"]).Select(r => (int)r["applied"]).ToArray();
                            Expect(events.Count(left, "Reflex", 18) == 1 && events.Count(right, "Reflex", 18) == 1 &&
                                splash(left).SequenceEqual(new[] { 8 }) && splash(right).SequenceEqual(new[] { 4 }) &&
                                splash(direct).Length == 1, "Exploding Bullet: expected adjacent 8 and 4 and one direct ordnance packet");
                        }
                        else
                        {
                            row["conditions"] = new JArray(Conditions2(direct), Conditions2(left), Conditions2(right));
                            Expect((float)row["edgeInsideMetres"] <= 6.096f && (float)row["edgeOutsideMetres"] > 6.096f &&
                                events.Count(direct, "Fortitude", 18) == 1 && events.Count(left, "Fortitude", 18) == 1 &&
                                events.Count(right, "Fortitude", 18) == 0 && Conditions2(left) == "dazzled" &&
                                Conditions2(right) == "none" && (int)row["ownSeparateDamage"] == DeliveryTotal(row) &&
                                DeliveryTotal(row) > 0, "Flare: the burst boundary, distinct saves or independent infusion amount differed");
                        }
                        foreach (var unit in new[] { direct, left, right }) RemoveWitness(unit);
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                    }
                }
            }
            finally { EventBus.Unsubscribe(events); }
        }
    }
}
