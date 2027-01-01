using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "weaponBonusPolymorph": bonuses held only while a weapon is wielded, through real polymorph buffs. Every form in the
    /// loaded library is applied to and removed from a wielder of the heirloom katana; one form of each kind is applied to
    /// wielders of the other heirlooms, of the named weapons with a stat bonus and of two pistols. Nothing is equipped in between, so only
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
            public bool OneHanded;
            /// <summary>How often the bonus itself is on the wielder's statistic now; null where a hidden fact shows it.</summary>
            public Func<UnitEntityData, int> Applied;

            /// <summary>The same bonus, measured the same way, on another weapon.</summary>
            public HeldBonus On(string key, BlueprintItemWeapon weapon)
            {
                var same = (HeldBonus)MemberwiseClone();
                same.Key = key;
                same.Weapon = weapon;
                return same;
            }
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

        /// <summary>Two of these bonuses sit on a feature the item grants, two on a buff its effect adds.</summary>
        private static IEnumerable<HeldBonus> NamedWeaponBonuses()
        {
            foreach (BlueprintUnitFact fact in ResourcesLibrary.GetBlueprints<BlueprintUnitFact>())
                foreach (BlueprintComponent component in fact.ComponentsArray)
                {
                    string type = component == null ? null : component.GetType().Name;
                    if (type != "EasternEquipmentStatBonus" && type != "BoughkeeperArmorClassBonus") continue;
                    bool spear = type == "BoughkeeperArmorClassBonus";
                    StatType stat = spear ? StatType.AC : (StatType)Member(component, "Stat");
                    var buff = fact as BlueprintBuff;
                    BlueprintUnitFact granted = fact;
                    yield return new HeldBonus
                    {
                        Key = fact.name, Weapon = (BlueprintItemWeapon)Member(component, spear ? "Boughkeeper" : "Weapon"),
                        Value = spear ? 1 : (int)Member(component, "Value"), OneHanded = !spear && (bool)Member(component, "RequireOneHanded"),
                        Grant = unit =>
                        {
                            if (unit.Descriptor.HasFact(granted)) return;
                            if (buff == null) throw new InvalidOperationException(granted.name + " was not granted by its weapon");
                            unit.Descriptor.AddBuff(buff, unit, TimeSpan.FromHours(1));
                        },
                        Read = (unit, target) => unit.Stats.GetStat(stat).ModifiedValue,
                        Applied = unit => unit.Stats.GetStat(stat).Modifiers.Count(value => value.SourceComponent != null && value.SourceComponent.EndsWith(type, StringComparison.Ordinal))
                    };
                }
        }

        private void Wield(UnitEntityData unit, HeldBonus bonus)
        {
            Equip(unit, bonus.Weapon);
            if (bonus.OneHanded)
                unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardDagger")));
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

                object nodachi = Member(ProductStatic(Bootstrap, "EasternWeapons"), "HeirloomNodachi");
                var nodachiWeapon = (BlueprintItemWeapon)((BlueprintFeatureSelection)Member(nodachi, "Selection")).ComponentsArray
                    .OfType<Kingmaker.UnitLogic.FactLogic.AddStartingEquipment>().Single().BasicItems.Single();
                Heirloom katana = KatanaHeirloom(), spear = SpearHeirloom();
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                Record["namedBonuses"] = new JArray(named.Select(value => (object)value.Key).ToArray());
                Expect(named.Length == 4, "expected four named weapon bonuses, found " + named.Length);
                foreach (object w in PistolToggle(forms, from, to)) yield return w;
                foreach (object w in ThroughForms(ManeuverHeirloom("heirloomKatana", katana.Maneuver, katana.ManeuverBonus, katana.Masterwork), forms, true, from, to)) yield return w;
                foreach (HeldBonus bonus in new[] { ManeuverHeirloom("heirloomSpear", spear.Maneuver, spear.ManeuverBonus, spear.Masterwork),
                    ManeuverHeirloom("heirloomNodachi", (BlueprintFeature)Member(nodachi, "CombatManeuver"), (BlueprintFeature)Member(nodachi, "CombatManeuverBonus"), nodachiWeapon) }.Concat(named))
                    foreach (object w in ThroughForms(bonus, forms, false, from, to)) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> ThroughForms(HeldBonus bonus, BlueprintBuff[] forms, bool everyForm, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record[bonus.Key] = row;
            UnitEntityData unit = Heir("Form_" + bonus.Key, FighterClass, from, to, out UnitEntityData target);
            yield return Until("the shapechanger", () => unit.IsInState && target.IsInState, 10);
            BlueprintItemWeapon other = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardGreatsword");
            Equip(unit, other);
            int bare = bonus.Read(unit, target);
            Wield(unit, bonus);
            bonus.Grant(unit);
            int held = bonus.Read(unit, target);
            row["bonus"] = held - bare;
            Expect(held - bare == bonus.Value, bonus.Key + ": the bonus before any form is " + (held - bare));
            // Read on the fact or the modifier itself: a changed total could come from the form.
            if (bonus.Hidden == null && bonus.Applied == null) throw new InvalidOperationException(bonus.Key + ": nothing shows whether the bonus is on");
            Func<int> present = () => bonus.Hidden != null ? unit.Descriptor.Progression.Features.Enumerable.Count(fact => ReferenceEquals(fact.Blueprint, bonus.Hidden)) : bonus.Applied(unit);
            var seen = new JObject();
            row["presentBeforeInAndAfter"] = seen;
            var lost = new JArray();
            var refused = new JArray();
            var tried = new JObject();
            row["triedByKind"] = tried;
            row["lostAfter"] = lost;
            row["notApplied"] = refused;
            int suppressed = 0;
            foreach (BlueprintBuff form in forms)
            {
                string kind = FormKind(form.ComponentsArray.OfType<Polymorph>().First());
                if (!everyForm && tried[kind] != null) continue;
                int before = present();
                Buff buff = unit.Descriptor.AddBuff(form, unit, TimeSpan.FromHours(1));
                bool changed = buff != null && unit.Body.IsPolymorphed;
                foreach (object w in Frames(2)) yield return w;
                // In a form that puts the weapon away the bonus has to go with it.
                bool away = changed && (unit.Body.PrimaryHand.MaybeWeapon == null || !ReferenceEquals(unit.Body.PrimaryHand.MaybeWeapon.Blueprint, bonus.Weapon));
                int inside = present();
                bool leaked = changed && inside != 0 && (bonus.Hidden != null || away);
                if (away) suppressed++;
                if (buff != null) buff.Remove();
                foreach (object w in Frames(2)) yield return w;
                if (!changed) { refused.Add(form.name); continue; }
                Expect(!unit.Body.IsPolymorphed, bonus.Key + ": " + form.name + " did not end");
                Expect(!leaked, bonus.Key + ": the bonus stayed on in " + form.name);
                int back = present();
                seen[form.name] = new JArray(before, inside, back, away ? "weapon put away" : "weapon kept");
                Expect(before == 1 && back == 1, bonus.Key + ": the bonus was on " + before + " times before " + form.name + " and " + back + " times after it");
                tried[kind] = (tried[kind] == null ? 0 : (int)tried[kind]) + 1;
                // Some forms leave effects of their own behind, so the bonus is measured against another weapon each time.
                int after = bonus.Read(unit, target), copies = back;
                Equip(unit, other);
                int without = bonus.Read(unit, target);
                Wield(unit, bonus);
                bonus.Grant(unit);
                int again = bonus.Read(unit, target);
                Expect(again - without == bonus.Value, bonus.Key + ": a weapon change after " + form.name + " gives " + (again - without));
                if (after - without != bonus.Value || copies != 1) lost.Add(kind + ": " + form.name + " bonus " + (after - without) + ", copies " + copies);
            }
            row["drift"] = bonus.Read(unit, target) - held;
            foreach (string kind in forms.Select(form => FormKind(form.ComponentsArray.OfType<Polymorph>().First())).Distinct())
                Expect(tried[kind] != null, bonus.Key + ": no form with " + kind + " was applied");
            Expect(lost.Count == 0, bonus.Key + ": the bonus was wrong after " + lost.Count + " forms");
            row["formsThatPutTheWeaponAway"] = suppressed;
            Expect(suppressed > 0, bonus.Key + ": no form put the weapon away");
            // Not only disposed: a later Cleave would still count them as neighbours.
            EmptyHands(unit);
            TakeAway(unit, target);
            yield return null;
        }

        /// <summary>The "Use Off-Hand Pistol" toggle is granted while two pistols are held.</summary>
        private IEnumerable<object> PistolToggle(BlueprintBuff[] forms, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            Record["pistolToggle"] = row;
            var toggle = (BlueprintUnitFact)ProductStatic("KingmakerGunslinger.Actions.DualPistolSelection", "Ability");
            UnitEntityData unit = Heir("Form_pistols", FighterClass, from, to, out UnitEntityData target);
            yield return Until("the pistol wielder", () => unit.IsInState && target.IsInState, 10);
            BlueprintItemWeapon pistol = Firearm("Pistol");
            Equip(unit, pistol);
            unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(pistol));
            // Counts the toggles that are present, switched on and actually choosing the off-hand pistol.
            var marker = (BlueprintBuff)ProductStatic("KingmakerGunslinger.Actions.DualPistolSelection", "Marker");
            Func<int> toggles = () => unit.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>()
                .Count(fact => ReferenceEquals(fact.Blueprint, toggle) && fact.IsOn && unit.Descriptor.HasFact(marker));
            Action switchOn = () =>
            {
                foreach (ActivatableAbility fact in unit.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>())
                    if (ReferenceEquals(fact.Blueprint, toggle)) fact.IsOn = true;
            };
            switchOn();
            foreach (object w in Frames(2)) yield return w;
            foreach (string kind in forms.Select(form => FormKind(form.ComponentsArray.OfType<Polymorph>().First())).Distinct().ToArray())
            {
                int applied = 0;
                foreach (BlueprintBuff form in forms.Where(value => FormKind(value.ComponentsArray.OfType<Polymorph>().First()) == kind))
                {
                    int before = toggles();
                    Buff buff = unit.Descriptor.AddBuff(form, unit, TimeSpan.FromHours(1));
                    bool changed = buff != null && unit.Body.IsPolymorphed;
                    foreach (object w in Frames(2)) yield return w;
                    int during = toggles();
                    bool lasted = unit.Body.IsPolymorphed;
                    string hands = ItemName(unit.Body.PrimaryHand.MaybeWeapon) + " / " + ItemName(unit.Body.SecondaryHand.MaybeWeapon);
                    if (buff != null) buff.Remove();
                    foreach (object w in Frames(2)) yield return w;
                    if (!changed) continue;
                    int after = toggles();
                    row[form.name] = new JObject { ["kind"] = kind, ["beforeDuringAfter"] = new JArray(before, during, after), ["handsInForm"] = hands, ["stillInForm"] = lasted };
                    Expect(before == 1 && after == 1, "off-hand toggle through " + form.name + " (" + kind + "): " + before + "," + during + "," + after);
                    Equip(unit, pistol);
                    unit.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(pistol));
                    switchOn();
                    foreach (object w in Frames(2)) yield return w;
                    if (lasted && ++applied == 3) break;
                }
                Expect(applied > 0, "off-hand toggle: no form with " + kind + " was applied");
            }

            // What loading a save inside a form does to the character's own weapon slots, induced with the engine's own call.
            BlueprintBuff loaded = forms.First(form => FormKind(form.ComponentsArray.OfType<Polymorph>().First()) == "hands only");
            Buff held = unit.Descriptor.AddBuff(loaded, unit, TimeSpan.FromHours(1));
            bool inForm = unit.Body.IsPolymorphed;
            foreach (var set in unit.Body.HandsEquipmentSets) { set.PrimaryHand.UpdateActive(); set.SecondaryHand.UpdateActive(); }
            if (held != null) held.Remove();
            foreach (object w in Frames(2)) yield return w;
            row["inducedLoadInForm"] = new JObject
            {
                ["form"] = loaded.name, ["applied"] = inForm, ["slotActiveAfter"] = unit.Body.PrimaryHand.Active, ["itemStillInSlot"] = unit.Body.PrimaryHand.HasItem,
                ["weaponAfter"] = unit.Body.PrimaryHand.MaybeWeapon == null ? null : unit.Body.PrimaryHand.MaybeWeapon.Blueprint.name
            };
            Discard(unit, target);
            yield return null;
        }
    }
}
