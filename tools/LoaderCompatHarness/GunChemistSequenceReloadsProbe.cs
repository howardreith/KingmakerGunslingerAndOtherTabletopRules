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
                    (int)row["usesSpent"] == fired.Length - 2 && !(bool)row["armAfter"],
                    "two hands: each exact pistol must discharge its preload, then a separately paid infused reload");
            }
        }
    }
}
