using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Unsaved combat fixtures only. Neutral prologue guests are outside PartyCharacters and
        // were striking the one-hit witness before the observed command in 053904Z.
        private static JArray IsolateAttackWitnesses(params UnitEntityData[] keep)
        {
            var isolated = new JArray();
            foreach (var unit in Game.Instance.State.Units.Where(u => u != null && u.IsInGame &&
                u.Descriptor != null && !keep.Contains(u) &&
                (u.Position - keep[0].Position).sqrMagnitude < 45f * 45f).ToArray())
            {
                unit.IsBrainActive = false;
                unit.Commands.InterruptAll(true);
                unit.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.CantAct);
                isolated.Add(new JObject { ["unit"] = unit.Blueprint.name, ["id"] = unit.UniqueId });
            }
            return isolated;
        }

        private IEnumerator<object> GunChemistCombinedAttacks()
        {
            Game.Instance.IsPaused = true;
            var chemist = BoundaryChemist(out var primary, out var resource, out var next, true);
            var target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            var rows = new JObject();
            Record["combined"] = rows;
            rows["otherBrainsDisabled"] = IsolateAttackWitnesses(chemist, target);
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(30, 30, 30);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                PrepareLoad(chemist, primary, resource, next, false);
                foreach (object wait in FireHeld(chemist, target, rows, "warmup")) yield return wait;
                foreach (string mode in new[] { "spentOrdinary", "freeOrdinary", "freeLive", "spentPaid" })
                {
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    Game.Instance.IsPaused = true;
                    // Both preferences persist across orders. Set the preload
                    // policy before touching the item, independently of attack intent.
                    FullAttackArm(chemist).IsOn = false;
                    next.IsOn = false;
                    bool spent = mode.StartsWith("spent");
                    if (spent)
                    {
                        PrepareLoad(chemist, primary, resource, next, true);
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(chemist, target, primary, 0)); }
                        finally { CancelNatural(); }
                    }
                    var row = new JObject { ["spentAtStart"] = UsedAllowance(chemist) };
                    rows[mode] = row;
                    SetState(primary, EmptyNormal());
                    next.IsOn = mode == "freeLive" || mode == "spentPaid";
                    row["reload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    row["prepared"] = ItemProof(primary);
                    bool paid = mode == "freeLive" || mode == "spentPaid";
                    if ((string)row["prepared"]["layerStatus"] != (paid ? "Present" : "Absent") ||
                        (int)row["prepared"]["loadedRounds"] != 1)
                    {
                        Expect(false, mode + " wrong preload");
                        continue;
                    }
                    next.IsOn = false;
                    FullAttackArm(chemist).IsOn = true;
                    Game.Instance.IsPaused = false;
                    foreach (object wait in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true },
                        row, ammo, new[] { primary })) yield return wait;
                    row["markerAfter"] = UsedAllowance(chemist);
                    Expect((bool)row["spentAtStart"] == spent && (bool)row["armAfter"], mode + ": spent marker or arm");
                    if (mode == "spentPaid")
                    {
                        row["liveBefore"] = row["itemsBefore"][0];
                        row["liveAfter"] = row["itemsAfter"][0];
                        Expect(Kept(row, "live") && (long)row["liveDischarges"] == 0 && (int)row["usesSpent"] == 0,
                            "explicit paid preload lost after unrelated use");
                        continue;
                    }
                    int cost = spent ? 0 : 1;
                    Expect((int)row["attackRolls"] == 2 && (long)row["fullAttackInfusions"] == cost &&
                        (long)row["liveDischarges"] == (mode == "freeLive" ? 2 : cost) &&
                        (int)row["usesSpent"] == cost && (long)row["chainsOpened"] == cost &&
                        (long)row["withheld"] == 0 && (int)row["itemsAfter"][0]["loadedRounds"] == 0 &&
                        (bool)row["markerAfter"], mode + ": incorrect repeat, reload, marker or debit");
                }

                // Require actual Quick Draw and Gun Twirling on the actor, then use the reload service
                // with both exact items still held. No stowing, free hand or Lightning injection.
                var choices = new JObject();
                LevelWith(chemist, Blueprint<BlueprintCharacterClass>("class"), 1, new Pick[0], choices, true);
                HandlingFeats(chemist);
                AddFeat(chemist, TwoWeaponFightingFeat);
                AddFeat(chemist, ImprovedTwoWeaponFightingFeat);
                chemist.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"));
                var quick = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ??
                    ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
                rows["quickDraw"] = chemist.Descriptor.HasFact(quick);
                rows["quickDrawId"] = quick.AssetGuid;
                rows["gunTwirling"] = chemist.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(GunTwirlingFeat));
                rows["grit"] = Grit(chemist);
                Expect((bool)rows["quickDraw"] && (bool)rows["gunTwirling"] && Grit(chemist) > 0, "two-hand feat path absent");
                var secondary = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.SecondaryHand.InsertItem(secondary);
                var selector = SelectionToggle(chemist);
                var at = target.Position;
                foreach (string mode in new[] { "consciousOff", "consciousOn", "lossOff", "lossOn", "replacement", "ordinaryReplacement" })
                {
                    bool ordinary = mode == "ordinaryReplacement";
                    bool falls = mode.StartsWith("loss") || mode == "replacement" || ordinary;
                    bool armed = mode.EndsWith("On") || mode == "replacement";
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    target.Position = mode.StartsWith("loss") ? chemist.Position - chemist.OrientationDirection * 40f : at;
                    var victim = falls ? Killable(chemist, at + chemist.OrientationDirection * -0.7f) : target;
                    yield return GameSeconds(0.5);
                    Game.Instance.IsPaused = true;
                    var row = new JObject();
                    rows[mode] = row;
                    if (falls)
                    {
                        if (!ordinary) victim.Descriptor.Stats.Constitution.BaseValue = 100;
                        row["victim"] = ArmKillable(victim);
                    }
                    observer.Units.Add(victim);
                    int firstPacket = observer.Damage.Count;
                    row["unconsciousAtStart"] = victim.Descriptor.State.IsUnconscious;
                    row["target"] = victim.UniqueId;
                    chemist.Descriptor.Resources.Restore(resource);
                    FullAttackArm(chemist).IsOn = false;
                    next.IsOn = false;
                    ammo.Exactly(4, 4, 4);
                    foreach (bool off in new[] { false, true })
                    {
                        SetState(off ? secondary : primary, EmptyNormal());
                        selector.IsOn = off;
                        next.IsOn = !ordinary;
                        row[off ? "off" : "main"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    }
                    selector.IsOn = false;
                    next.IsOn = false;
                    var prepared = new JArray(ItemProof(primary), ItemProof(secondary));
                    row["prepared"] = prepared;
                    if (prepared.Any(p => (string)p["layerStatus"] != (ordinary ? "Absent" : "Present") ||
                        (int)p["loadedRounds"] != 1))
                    {
                        Expect(false, mode + " wrong dual preloads");
                        if (falls) victim.Position = chemist.Position - chemist.OrientationDirection * 50f;
                        continue;
                    }
                    ammo.Exactly(0, 0, 0);
                    FullAttackArm(chemist).IsOn = armed;
                    Game.Instance.IsPaused = false;
                    var command = new UnitAttack(victim) { ForceFullAttack = true };
                    foreach (object wait in BoundaryAttack(chemist, command,
                        row, ammo, new[] { primary, secondary })) yield return wait;
                    Plan17(command, row);
                    row["replacement"] = target.UniqueId;
                    row["targetDamage"] = new JArray(observer.Damage.Skip(firstPacket)
                        .Where(x => (string)x["targetId"] == victim.UniqueId));
                    row["unconsciousAfter"] = victim.Descriptor.State.IsUnconscious;
                    row["deadAfter"] = victim.Descriptor.State.IsDead;
                    if (ordinary)
                    {
                        Expect(ValidReplacement19(row) && (bool?)row["leftOriginal"] == true && (int)row["attackRolls"] == 2 &&
                            RollTarget(row, 0) == victim.UniqueId && RollTarget(row, 1) == target.UniqueId &&
                            (long)row["sequenceBoundaries"] == 1 && (long)row["liveDischarges"] == 0 &&
                            (int)row["usesSpent"] == 0 && row["itemsAfter"].All(i => (int)i["loadedRounds"] == 0),
                            "ordinary replacement lost a legal native attack");
                        victim.Position = chemist.Position - chemist.OrientationDirection * 50f;
                        continue;
                    }
                    Expect(!(bool)row["unconsciousAtStart"] && (long)row["chainsOpened"] == 1 &&
                        (long)row["fullAttackArms"] == (armed ? 1 : 0) && (int)row["usesSpent"] == 0 && (bool)row["armAfter"] == armed &&
                        row["itemsBefore"].All(item => (string)item["layerStatus"] == "Present"), mode + ": two paid preloads or command missing");
                    if (falls)
                    {
                        row["liveBefore"] = row["itemsBefore"][1];
                        row["liveAfter"] = row["itemsAfter"][1];
                        Expect(row["targetDamage"].Any(x => (string)x["sourceId"] == chemist.UniqueId &&
                            (int)x["amount"] > 0) && row["targetDamage"].All(x => (string)x["sourceId"] == chemist.UniqueId) &&
                            !(bool)row["deadAfter"] && RollTarget(row, 0) == victim.UniqueId &&
                            (int)row["attackRolls"] == 1 && (bool?)row["leftOriginal"] == true &&
                            (int?)row["boundaryIndex"] == 1 &&
                            ((string)row["boundaryDecision"] == "paid-repeat-denied" ||
                                (mode != "replacement" && (string)row["boundaryDecision"] == "no-target")) &&
                            (mode != "replacement" || (string)row["boundaryTarget"] == target.UniqueId),
                            mode + ": target loss not isolated to this shooter's hit");
                        Expect((bool)row["unconsciousAfter"] && (long)row["liveDischarges"] == 1 &&
                            (long)row["chainShots"] == 0 && Kept(row, "live") &&
                            JToken.DeepEquals(row["liveBefore"]["deadlineTicks"], row["liveAfter"]["deadlineTicks"]) &&
                            (long)row["sequenceBoundaries"] == 1, mode + ": live repeat after losing original target");
                        victim.Position = chemist.Position - chemist.OrientationDirection * 50f;
                        if (mode == "replacement")
                        {
                            yield return GameSeconds(6.5);
                            var fresh = new JObject();
                            row["freshOrder"] = fresh;
                            foreach (object w in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true },
                                fresh, ammo, new[] { primary, secondary })) yield return w;
                            Expect((int)fresh["attackRolls"] == 1 && RollTarget(fresh, 0) == target.UniqueId &&
                                (long)fresh["liveDischarges"] == 1 && (int)fresh["usesSpent"] == 0 &&
                                (int)fresh["itemsAfter"][1]["loadedRounds"] == 0 &&
                                JToken.DeepEquals(row["liveAfter"]["deadlineTicks"], fresh["itemsBefore"][1]["deadlineTicks"]),
                                "next order did not consume preserved second load");
                        }
                    }
                    else Expect((long)row["liveDischarges"] == 2 && (long)row["chainShots"] == 1 &&
                        row["itemsAfter"].All(item => (int)item["loadedRounds"] == 0), mode + ": valid repeat lost");
                }
            }
        }

        // A single-pistol third attack needs haste. Two-pistol reloads need both handling feats and actual grit.
        private IEnumerator<object> GunChemistSequenceReloads()
        {
            Game.Instance.IsPaused = true;
            var chemist = BoundaryChemist(out var primary, out var resource, out var next, true);
            var slinger = Blueprint<BlueprintCharacterClass>("class");
            var choices = new JObject();
            LevelWith(chemist, slinger, 1, new Pick[0], choices, true);
            HandlingFeats(chemist);
            AddFeat(chemist, TwoWeaponFightingFeat);
            AddFeat(chemist, ImprovedTwoWeaponFightingFeat);
            chemist.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"));
            var target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            var rows = new JObject { ["multiclass"] = choices, ["grit"] = Grit(chemist) };
            Record["sequenceReloads"] = rows;
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(20, 20, 24);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                PrepareLoad(chemist, primary, resource, next, false);
                foreach (object step in FireHeld(chemist, target, rows, "startCombat")) yield return step;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
                var haste = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff);
                var buff = chemist.Descriptor.AddBuff(haste, chemist, TimeSpan.FromMinutes(1));
                PrepareLoad(chemist, primary, resource, next, false);
                chemist.Descriptor.Resources.Spend(resource, Uses(chemist) - 1);
                FullAttackArm(chemist).IsOn = true;
                var last = new JObject { ["usesBefore"] = Uses(chemist) };
                rows["lastUse"] = last;
                foreach (object step in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true }, last, ammo, new[] { primary }))
                    yield return step;
                last["usesAfter"] = Uses(chemist);
                Expect((int)last["usesBefore"] == 1 && (int)last["usesAfter"] == 0 && (long)last["exhaustions"] == 1 &&
                    (int)last["attackRolls"] >= 3 && (long)last["fullAttackInfusions"] == 1 && (long)last["liveDischarges"] == 1 &&
                    (int)last["usesSpent"] == 1 && !(bool)last["armAfter"], "last use: the later ordinary attack or paid infusion was missing");
                if (buff != null) buff.Remove();
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                var secondary = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.SecondaryHand.InsertItem(secondary);
                var row = new JObject { ["activeSet"] = chemist.Body.CurrentHandEquipmentSetIndex,
                    ["main"] = ItemProof(primary), ["off"] = ItemProof(secondary), ["grit"] = Grit(chemist) };
                rows["twoHands"] = row;
                if (!ReferenceEquals(chemist.Body.PrimaryHand.MaybeWeapon, primary) ||
                    !ReferenceEquals(chemist.Body.SecondaryHand.MaybeWeapon, secondary) || Grit(chemist) < 1)
                { findings.Add("two hands: fixture could not equip or handle both exact pistols"); yield break; }
                chemist.Descriptor.Resources.Restore(resource);
                var selector = SelectionToggle(chemist);
                foreach (bool offHand in new[] { false, true })
                {
                    SetState(offHand ? secondary : primary, EmptyNormal());
                    selector.IsOn = offHand;
                    next.IsOn = false;
                    row[offHand ? "loadOff" : "loadMain"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                }
                selector.IsOn = false;
                FullAttackArm(chemist).IsOn = true;
                foreach (object step in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true }, row, ammo, new[] { primary, secondary }))
                    yield return step;
                int[] fired = ((JArray)row["rollItems"]).Values<int>().ToArray();
                int mainId = (int)row["main"]["instanceHash"], offId = (int)row["off"]["instanceHash"];
                Expect((int)row["itemsBefore"][0]["loadedRounds"] == 1 && (int)row["itemsBefore"][1]["loadedRounds"] == 1 &&
                    fired.Count(id => id == mainId) >= 2 && fired.Count(id => id == offId) >= 2 &&
                    (long)row["fullAttackInfusions"] == fired.Length - 2 && (long)row["liveDischarges"] == fired.Length - 2 &&
                    (int)row["usesSpent"] == fired.Length - 2 && (bool)row["armAfter"],
                    "two hands: each exact pistol must discharge its preload, then a separately paid infused reload");
            }
        }
    }
}
