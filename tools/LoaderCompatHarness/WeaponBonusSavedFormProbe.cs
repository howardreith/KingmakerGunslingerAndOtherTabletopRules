using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// "weaponBonusSavedFormSetup", "weaponBonusSavedFormKeepPlaying" and "weaponBonusSavedFormCheck": a real save made while
    /// the party is polymorphed, first played on in the same process, then loaded in a fresh one. The main character holds two
    /// pistols with the off-hand choice switched on; companions hold weapons with a bonus that depends on the weapon in hand;
    /// one more companion holds an ordinary game weapon and nothing of this mod. Between them they take a form of each kind.
    /// Both checks end the forms and record what the game and the bonuses report.
    /// What comes back is recorded, never judged: only the setup itself can fail these scenes.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SavedFormPrefix = "KmgForm ";
        private const string PistolKey = "pistols";
        private const string PlainKey = "plainControl";
        private const string ControlWeapon = "StandardLongsword";

        /// <summary>Who takes which form: the game's own forms, one of each kind, the same in every session.</summary>
        private static readonly Dictionary<string, string> SavedForms = new Dictionary<string, string>
        {
            [PistolKey] = "AdventurerDwarfWarrior_IllusionShape", [PlainKey] = "AdventurerDwarfWarrior_IllusionShape",
            ["heirloomKatana"] = "Artifact_TigerArmorSmilodonBuff", ["heirloomSpear"] = "DragonEssenceFormOfTheDragonIIIGreenBuff",
            ["KMG_WayfarersOath_Equipped_Feature"] = "BalefulPolymorphBuff", ["KMG_FallingPetal_AC_Buff"] = "BalefulPolymorphBuff"
        };

        private static BlueprintBuff[] PolymorphBuffs()
        {
            return ResourcesLibrary.GetBlueprints<BlueprintBuff>().Where(buff => buff.ComponentsArray.OfType<Polymorph>().Any())
                .OrderBy(buff => buff.name, StringComparer.Ordinal).ToArray();
        }

        private static string KindOf(BlueprintBuff form) { return FormKind(form.ComponentsArray.OfType<Polymorph>().First()); }

        /// <summary>The companions in order of importance; a full party leaves out the last ones.</summary>
        private static HeldBonus[] SavedFormCast()
        {
            Heirloom katana = KatanaHeirloom(), spear = SpearHeirloom();
            HeldBonus[] named = NamedWeaponBonuses().ToArray();
            return new[]
            {
                ManeuverHeirloom("heirloomKatana", katana.Maneuver, katana.ManeuverBonus, katana.Masterwork),
                ManeuverHeirloom("heirloomSpear", spear.Maneuver, spear.ManeuverBonus, spear.Masterwork)
            }.Concat(named.Where(value => value.Key.Contains("WayfarersOath") || value.Key.Contains("FallingPetal"))).ToArray();
        }

        /// <summary>A named weapon's bonus as armor class or initiative holds it: every modifier whose source is that weapon's feature or buff.</summary>
        private static int NamedModifiers(UnitEntityData unit, string factName)
        {
            return new ModifiableValue[] { unit.Stats.AC, unit.Stats.Initiative }.SelectMany(stat => stat.Modifiers)
                .Where(value => value.Source != null && value.Source.Blueprint != null && value.Source.Blueprint.name == factName).Sum(value => value.ModValue);
        }

        private JObject SavedFormState(UnitEntityData unit, HeldBonus bonus)
        {
            HandSlot own = unit.Body.HandsEquipmentSets[unit.Body.CurrentHandEquipmentSetIndex].PrimaryHand;
            var row = new JObject
            {
                ["inForm"] = unit.Body.IsPolymorphed, ["forms"] = new JArray(unit.Buffs.RawFacts.Where(fact => fact.Blueprint.ComponentsArray.OfType<Polymorph>().Any()).Select(fact => (object)fact.Blueprint.name).ToArray()),
                ["weaponInHand"] = ItemName(unit.Body.PrimaryHand.MaybeWeapon), ["offHand"] = ItemName(unit.Body.SecondaryHand.MaybeWeapon),
                ["ownSlotActive"] = own.Active, ["itemInOwnSlot"] = own.HasItem ? ItemName(own.MaybeItem) : null
            };
            if (bonus == null && unit != Game.Instance.Player.MainCharacter.Value) return row;
            if (bonus == null)
            {
                ActivatableAbility toggle = SelectionToggle(unit);
                row["togglePresent"] = toggle != null;
                row["toggleOn"] = toggle != null && toggle.IsOn;
                row["marksOffHand"] = unit.Descriptor.HasFact((BlueprintBuff)ProductStatic(SelectionType, "Marker"));
            }
            else if (bonus.Hidden != null)
            {
                row["maneuver"] = bonus.Read(unit, Game.Instance.Player.MainCharacter.Value);
                row["hiddenFacts"] = unit.Descriptor.Progression.Features.Enumerable.Count(fact => ReferenceEquals(fact.Blueprint, bonus.Hidden));
            }
            else
            {
                row["bonus"] = NamedModifiers(unit, bonus.Key);
                row["sourceFacts"] = unit.Descriptor.Progression.Features.Enumerable.Count(fact => fact.Blueprint.name == bonus.Key) + unit.Buffs.RawFacts.Count(fact => fact.Blueprint.name == bonus.Key);
            }
            return row;
        }

        private static UnitEntityData FormCompanion(string key, Vector3 at)
        {
            MethodInfo add = typeof(Game).GetMethod("AddUnitToPersistentSate", BindingFlags.Instance | BindingFlags.NonPublic);
            var unit = (UnitEntityData)add.Invoke(Game.Instance, new object[] { BlueprintRoot.Instance.DefaultPlayerCharacter });
            unit.Descriptor.State.CanRemoveFromParty = true;
            unit.Descriptor.CustomName = SavedFormPrefix + key;
            unit.AttachToViewOnLoad(null);
            Game.Instance.Player.AddCompanion(unit);
            unit.IsInGame = true;
            unit.Position = at;
            if (unit.View == null) throw new InvalidOperationException("no view for " + key);
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            unit.IsBrainActive = false;
            return unit;
        }

        /// <summary>"weaponBonusNamedInForm": the four named weapons' bonuses inside one form of each kind.</summary>
        private IEnumerator<object> WeaponBonusNamedInForm()
        {
            Game.Instance.IsPaused = true;
            BlueprintBuff[] forms = PolymorphBuffs();
            var inForm = new JObject();
            Record["namedWeaponsInForm"] = inForm;
            FindProjectileLane(out Vector3 from, out Vector3 _);
            List<UnitEntityData> silenced = SilenceOthers();
            try
            {
                HeldBonus[] named = NamedWeaponBonuses().ToArray();
                Expect(named.Length == 4, "expected four named weapon bonuses, found " + named.Length);
                foreach (HeldBonus bonus in named)
                {
                    var row = new JObject();
                    inForm[bonus.Key] = row;
                    UnitEntityData unit = SpawnFriendly("InForm_" + bonus.Key, from);
                    Level(unit, ClassOf(FighterClass), null, 1);
                    unit.IsBrainActive = false;
                    yield return Until("the named weapon's wielder", () => unit.IsInState, 10);
                    Wield(unit, bonus);
                    bonus.Grant(unit);
                    foreach (object w in Frames(2)) yield return w;
                    row["before"] = NamedModifiers(unit, bonus.Key);
                    Expect((int)row["before"] == bonus.Value, bonus.Key + ": the bonus before any form is " + row["before"]);
                    foreach (string kind in forms.Select(KindOf).Distinct())
                    {
                        bool lasted = false;
                        foreach (BlueprintBuff form in forms.Where(value => KindOf(value) == kind))
                        {
                            Buff buff = unit.Descriptor.AddBuff(form, unit, TimeSpan.FromHours(1));
                            foreach (object w in Frames(2)) yield return w;
                            lasted = buff != null && unit.Body.IsPolymorphed;
                            JObject during = SavedFormState(unit, bonus);
                            if (buff != null) buff.Remove();
                            foreach (object w in Frames(2)) yield return w;
                            if (!lasted) continue;
                            row[kind] = new JObject { ["form"] = form.name, ["during"] = during, ["after"] = SavedFormState(unit, bonus) };
                            break;
                        }
                        Expect(lasted, bonus.Key + ": no form with " + kind + " lasted");
                    }
                    Discard(unit);
                    yield return null;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerator<object> WeaponBonusSavedFormSetup()
        {
            // Party members only: a disposable character of these scenes has no blueprint a save could name, and the game does
            // not save while an enemy keeps the party in combat.
            Game game = Game.Instance;
            game.IsPaused = true;
            BlueprintBuff[] forms = PolymorphBuffs();
            UnitEntityData main = game.Player.MainCharacter.Value;
            Func<bool> maySave = () => !game.Player.IsInCombat && game.SaveManager.IsSaveAllowed();
            Record["maySaveAtStart"] = maySave();
            game.IsPaused = false;
            yield return Until("the game to allow a save", maySave, 40);
            game.IsPaused = true;
            int room = 6 - game.Player.PartyCharacters.Count;
            Record["partyBefore"] = game.Player.PartyCharacters.Count;
            Expect(room >= 1, "the party has no room for the katana's wielder");
            HeldBonus[] cast = SavedFormCast().Take(Math.Max(0, room - 1)).ToArray();
            Expect(cast.Length == 4, "the party has no room for everybody");
            var units = new Dictionary<string, UnitEntityData>();
            BlueprintItemWeapon pistol = Firearm("Pistol");
            Equip(main, pistol);
            main.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(pistol));
            ActivatableAbility toggle = SelectionToggle(main);
            if (toggle == null) throw new InvalidOperationException("two pistols did not grant the off-hand choice");
            toggle.IsOn = true;
            for (int i = 0; i < cast.Length; i++)
            {
                UnitEntityData unit = FormCompanion(cast[i].Key, main.Position + new Vector3(1.2f * (i + 1), 0f, 0.8f));
                units[cast[i].Key] = unit;
                yield return Until(cast[i].Key + " to join", () => unit.IsInState, 15);
                Level(unit, ClassOf(FighterClass), null, 1);
                Wield(unit, cast[i]);
                cast[i].Grant(unit);
            }
            UnitEntityData plain = FormCompanion(PlainKey, main.Position + new Vector3(-1.2f, 0f, 0.8f));
            units[PlainKey] = plain;
            yield return Until(PlainKey + " to join", () => plain.IsInState, 15);
            Level(plain, ClassOf(FighterClass), null, 1);
            Equip(plain, ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == ControlWeapon));
            foreach (object w in Frames(5)) yield return w;

            var before = new JObject { [PistolKey] = SavedFormState(main, null) };
            Record["beforeForm"] = before;
            foreach (HeldBonus bonus in cast)
            {
                before[bonus.Key] = SavedFormState(units[bonus.Key], bonus);
                Expect(bonus.Hidden != null ? (int)before[bonus.Key]["hiddenFacts"] == 1 : (int)before[bonus.Key]["bonus"] == bonus.Value, bonus.Key + ": no bonus before the form");
            }
            before[PlainKey] = SavedFormState(plain, null);
            Expect((string)before[PlainKey]["weaponInHand"] == ControlWeapon, "the control character does not hold the ordinary weapon");
            Expect((bool)before[PistolKey]["toggleOn"] && (bool)before[PistolKey]["marksOffHand"], "the off-hand choice is not switched on before the form");

            var kinds = new JObject();
            Record["formKinds"] = kinds;
            foreach (KeyValuePair<string, UnitEntityData> pair in new Dictionary<string, UnitEntityData>(units) { [PistolKey] = main })
            {
                BlueprintBuff form = forms.Single(value => value.name == SavedForms[pair.Key]);
                kinds[pair.Key] = KindOf(form);
                pair.Value.Descriptor.AddBuff(form, pair.Value, TimeSpan.FromHours(24));
            }
            Expect(kinds.Properties().Select(value => (string)value.Value).Distinct().Count() == 4, "the party does not cover the four kinds of form");
            foreach (object w in Frames(10)) yield return w;
            var during = new JObject { [PistolKey] = SavedFormState(main, null) };
            Record["inFormBeforeSaving"] = during;
            foreach (HeldBonus bonus in cast) during[bonus.Key] = SavedFormState(units[bonus.Key], bonus);
            during[PlainKey] = SavedFormState(plain, null);
            foreach (JProperty row in during.Properties()) Expect((bool)row.Value["inForm"], row.Name + " is not in the form before saving");
            string[] nameless = game.State.LoadedAreaState.MainState.AllEntityData.Concat(game.Player.CrossSceneState.AllEntityData).OfType<UnitEntityData>()
                .Where(unit => ResourcesLibrary.TryGetBlueprint(unit.Blueprint.AssetGuid) != unit.Blueprint).Select(unit => unit.UniqueId).ToArray();
            Expect(nameless.Length == 0, nameless.Length + " characters have no blueprint the save could name");
            Record["atSaving"] = new JObject { ["inCombat"] = game.Player.IsInCombat, ["saveAllowed"] = game.SaveManager.IsSaveAllowed(), ["mode"] = game.CurrentMode.ToString() };
            Expect(maySave(), "the game does not allow a save here");
            game.IsPaused = true;
        }

        /// <summary>Ends the forms and records every moment. <paramref name="first"/> names how the party got here: saved, or loaded.</summary>
        private IEnumerator<object> WeaponBonusSavedFormCheck(string first)
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            foreach (object w in Frames(5)) yield return w;
            UnitEntityData main = game.Player.MainCharacter.Value;
            var bonuses = new Dictionary<string, HeldBonus> { [PistolKey] = null };
            var units = new Dictionary<string, UnitEntityData> { [PistolKey] = main };
            foreach (HeldBonus bonus in SavedFormCast())
            {
                UnitEntityData unit = game.Player.PartyCharacters.Select(value => value.Value).FirstOrDefault(value => value != null && value.Descriptor.CustomName == SavedFormPrefix + bonus.Key);
                if (unit == null) continue;
                bonuses[bonus.Key] = bonus;
                units[bonus.Key] = unit;
            }
            bonuses[PlainKey] = null;
            units[PlainKey] = game.Player.PartyCharacters.Select(value => value.Value).Single(value => value != null && value.Descriptor.CustomName == SavedFormPrefix + PlainKey);
            Record["cast"] = new JArray(units.Keys.Cast<object>().ToArray());
            Expect(units.Count == 6, "the party is not complete: " + units.Count);
            Action<string> observe = moment => Record[moment] = new JObject(units.Select(pair => new JProperty(pair.Key, SavedFormState(pair.Value, bonuses[pair.Key]))));

            observe(first);
            foreach (JProperty row in ((JObject)Record[first]).Properties()) Expect((bool)row.Value["inForm"], row.Name + " is not in the form: " + first);
            foreach (UnitEntityData unit in units.Values)
                foreach (Buff form in unit.Buffs.RawFacts.OfType<Buff>().Where(fact => fact.Blueprint.ComponentsArray.OfType<Polymorph>().Any()).ToArray())
                    form.Remove();
            foreach (object w in Frames(5)) yield return w;
            observe("2 form ended");
            foreach (JProperty row in ((JObject)Record["2 form ended"]).Properties()) Expect(!(bool)row.Value["inForm"], row.Name + " is still in the form");
            game.IsPaused = false;
            foreach (object w in Frames(60)) yield return w;
            game.IsPaused = true;
            observe("3 after some play");

            // The spear's wielder takes the weapon out and puts one back before anybody changes weapon sets.
            if (units.ContainsKey("heirloomSpear")) Wield(units["heirloomSpear"], bonuses["heirloomSpear"]);
            foreach (object w in Frames(3)) yield return w;
            observe("4 spear taken out and put back");

            foreach (UnitEntityData unit in units.Values)
            {
                int set = unit.Body.CurrentHandEquipmentSetIndex;
                unit.Body.CurrentHandEquipmentSetIndex = (set + 1) % 4;
                unit.Body.CurrentHandEquipmentSetIndex = set;
            }
            foreach (object w in Frames(3)) yield return w;
            observe("5 weapon sets switched and back");

            // The yardstick for the maneuver bonus: the same character with another weapon that is really in hand.
            BlueprintItemWeapon other = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardGreatsword");
            foreach (string key in units.Keys.Where(value => value != PistolKey)) Equip(units[key], other);
            foreach (object w in Frames(3)) yield return w;
            observe("6 another weapon in hand");
            var measured = new JObject();
            Record["maneuverBonusAgainstAnotherWeapon"] = measured;
            foreach (string key in units.Keys.Where(value => bonuses[value] != null && bonuses[value].Hidden != null))
            {
                Expect((string)Record["6 another weapon in hand"][key]["weaponInHand"] == other.name, key + ": the other weapon is not in hand, so there is nothing to measure against");
                int without = (int)Record["6 another weapon in hand"][key]["maneuver"];
                measured[key] = new JObject(new[] { "2 form ended", "3 after some play", "4 spear taken out and put back", "5 weapon sets switched and back" }
                    .Select(moment => new JProperty(moment, (int)Record[moment][key]["maneuver"] - without)));
            }
        }
    }
}
