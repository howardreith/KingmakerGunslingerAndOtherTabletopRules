using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "weaponBonusPolymorph": bonuses held only while a weapon is wielded, through real polymorph buffs. Every form in the
    /// loaded library is applied to and removed from a wielder of the heirloom katana; one form of each kind is applied to
    /// wielders of the other heirlooms and of the named weapons with a stat bonus. Nothing is equipped in between, so only
    /// the end of the form can bring a bonus back.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class HeldBonus
        {
            public string Key;
            public BlueprintItemWeapon Weapon;
            public Action<UnitEntityData> Grant;
            public Func<UnitEntityData, UnitEntityData, int> Read;
            public int Value;
            /// <summary>The hidden fact a heirloom holds while its weapon is wielded; null for the named weapons.</summary>
            public BlueprintFeature Hidden;
        }

        private static string FormKind(Polymorph form)
        {
            bool hands = form.MainHand != null || form.OffHand != null;
            bool limbs = form.AdditionalLimbs.Concat(form.SecondaryAdditionalLimbs).Any(limb => limb != null);
            return hands ? limbs ? "hands and limbs" : "hands only" : limbs ? "limbs only" : "no attacks";
        }

        private static HeldBonus ManeuverHeirloom(string key, BlueprintFeature maneuver, BlueprintFeature hidden, BlueprintItemWeapon weapon)
        {
            return new HeldBonus
            {
                Key = key, Weapon = weapon, Hidden = hidden, Value = 2, Grant = unit => unit.Descriptor.Progression.Features.AddFeature(maneuver),
                Read = (unit, target) => Rulebook.Trigger(new RuleCalculateCMB(unit, target, CombatManeuver.Trip)).Result
            };
        }

        private static IEnumerable<HeldBonus> NamedWeaponBonuses()
        {
            foreach (BlueprintBuff buff in ResourcesLibrary.GetBlueprints<BlueprintBuff>())
                foreach (BlueprintComponent component in buff.ComponentsArray)
                {
                    string type = component == null ? null : component.GetType().Name;
                    if (type != "EasternEquipmentStatBonus" && type != "BoughkeeperArmorClassBonus") continue;
                    bool spear = type == "BoughkeeperArmorClassBonus";
                    StatType stat = spear ? StatType.AC : (StatType)Member(component, "Stat");
                    BlueprintBuff granted = buff;
                    yield return new HeldBonus
                    {
                        Key = buff.name, Weapon = (BlueprintItemWeapon)Member(component, spear ? "Boughkeeper" : "Weapon"),
                        Value = spear ? 1 : (int)Member(component, "Value"),
                        Grant = unit => { if (!unit.Descriptor.HasFact(granted)) unit.Descriptor.AddBuff(granted, unit, TimeSpan.FromHours(1)); },
                        Read = (unit, target) => unit.Stats.GetStat(stat).ModifiedValue
                    };
                }
        }

        private IEnumerator<object> WeaponBonusPolymorph()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                var forms = ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(buff => buff.ComponentsArray.OfType<Polymorph>().Any())
                    .OrderBy(buff => buff.name, StringComparer.Ordinal).ToArray();
                Record["forms"] = new JObject(forms.GroupBy(buff => FormKind(buff.ComponentsArray.OfType<Polymorph>().First()))
                    .Select(group => new JProperty(group.Key, group.Count())));
                BlueprintBuff[] oneOfEach = forms.GroupBy(buff => FormKind(buff.ComponentsArray.OfType<Polymorph>().First())).Select(group => group.First()).ToArray();

                object nodachi = Member(ProductStatic(Bootstrap, "EasternWeapons"), "HeirloomNodachi");
                var nodachiWeapon = (BlueprintItemWeapon)((BlueprintFeatureSelection)Member(nodachi, "Selection")).ComponentsArray
                    .OfType<Kingmaker.UnitLogic.FactLogic.AddStartingEquipment>().Single().BasicItems.Single();
                Heirloom katana = KatanaHeirloom(), spear = SpearHeirloom();
                foreach (object w in ThroughForms(ManeuverHeirloom("heirloomKatana", katana.Maneuver, katana.ManeuverBonus, katana.Masterwork), forms, from, to)) yield return w;
                foreach (HeldBonus bonus in new[] { ManeuverHeirloom("heirloomSpear", spear.Maneuver, spear.ManeuverBonus, spear.Masterwork),
                    ManeuverHeirloom("heirloomNodachi", (BlueprintFeature)Member(nodachi, "CombatManeuver"), (BlueprintFeature)Member(nodachi, "CombatManeuverBonus"), nodachiWeapon) }.Concat(NamedWeaponBonuses().ToArray()))
                    foreach (object w in ThroughForms(bonus, oneOfEach, from, to)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> ThroughForms(HeldBonus bonus, BlueprintBuff[] forms, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[bonus.Key] = row;
            UnitEntityData unit = Heir("Form_" + bonus.Key, FighterClass, from, to, out UnitEntityData target);
            yield return Until("the shapechanger", () => unit.IsInState && target.IsInState, 10);
            Equip(unit, bonus.Weapon);
            int bare = bonus.Read(unit, target);
            bonus.Grant(unit);
            int held = bonus.Read(unit, target);
            row["bonus"] = held - bare;
            Expect(held - bare == bonus.Value, bonus.Key + ": the bonus before any form is " + (held - bare));
            var lost = new JArray();
            var refused = new JArray();
            var tried = new JObject();
            row["triedByKind"] = tried;
            row["lostAfter"] = lost;
            row["notApplied"] = refused;
            foreach (BlueprintBuff form in forms)
            {
                string kind = FormKind(form.ComponentsArray.OfType<Polymorph>().First());
                Buff buff = unit.Descriptor.AddBuff(form, unit, TimeSpan.FromHours(1));
                bool changed = buff != null && unit.Body.IsPolymorphed;
                foreach (object w in Frames(2)) yield return w;
                bool leaked = changed && bonus.Hidden != null && unit.Descriptor.HasFact(bonus.Hidden);
                if (buff != null) buff.Remove();
                foreach (object w in Frames(2)) yield return w;
                if (!changed) { refused.Add(form.name); continue; }
                Expect(!unit.Body.IsPolymorphed, bonus.Key + ": " + form.name + " did not end");
                Expect(!leaked, bonus.Key + ": the bonus stayed on in " + form.name);
                tried[kind] = (tried[kind] == null ? 0 : (int)tried[kind]) + 1;
                int after = bonus.Read(unit, target);
                if (after == held) continue;
                lost.Add(kind + ": " + form.name + " " + (after - held));
                // Start the next form from a working bonus again: a weapon change is what a player would do.
                Equip(unit, bonus.Weapon);
                if (bonus.Read(unit, target) != held) bonus.Grant(unit);
            }
            row["afterReequip"] = bonus.Read(unit, target) - bare;
            Expect(tried.Count > 0, bonus.Key + ": no form was applied");
            Expect(lost.Count == 0, bonus.Key + ": the bonus was gone after " + lost.Count + " forms");
            Discard(unit, target);
            yield return null;
        }
    }
}
