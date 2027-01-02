using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS02, the choice of a starting firearm, through the game's own level-up controller and respec: mercenaries for every
    /// choice and archetype, backing out, a failed grant, later levels in both class orders, and the same owner after a load.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ChoiceType = "KingmakerGunslinger.Gunsmithing.StartingFirearmChoice";
        private const string GrantType = "KingmakerGunslinger.Gunsmithing.GunslingerStartingFirearmGrantTransaction";

        private static BlueprintFeatureSelection StarterSelection() => (BlueprintFeatureSelection)Product(ChoiceType).GetProperty("Selection", Any).GetValue(null, null);

        private static BlueprintFeature StarterChoice(string kind) => StarterSelection().AllFeatures.Single(value => value.name == "KMG_StartingFirearm_" + kind);

        private static Pick[] StarterPick(string kind) => kind == null ? new Pick[0] : new[] { new Pick(StarterSelection().AssetGuid, StarterChoice(kind).AssetGuid) };

        private static BlueprintArchetype SlingerArchetype(string name) =>
            (BlueprintArchetype)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), name), "Archetype");

        /// <summary>Everything a grant may touch: each firearm and its owner, the supplies, the money, the receipts and the chosen features.</summary>
        private static JObject StarterLedger(params UnitEntityData[] units)
        {
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            var guns = new JObject();
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss" }) guns[kind] = inventory.Count(Firearm(kind));
            object supplies = ProductStatic(Bootstrap, "BasicAmmunition");
            var result = new JObject
            {
                ["guns"] = guns, ["powder"] = inventory.Count((BlueprintItem)Member(supplies, "BlackPowder")),
                ["balls"] = inventory.Count((BlueprintItem)Member(supplies, "LeadBall")),
                ["kits"] = inventory.Count((BlueprintItem)Member(ProductStatic(Bootstrap, "GunsmithingSupplies"), "GunsmithKit")),
                ["money"] = Game.Instance.Player.Money, ["grants"] = Counter(GrantType, "Grants")
            };
            var owners = new JObject();
            result["owners"] = owners;
            foreach (UnitEntityData unit in units)
                owners[unit.UniqueId] = new JObject
                {
                    ["received"] = (bool)Product(GrantType).GetMethod("HasReceivedStarter", Any).Invoke(null, new object[] { unit.Descriptor }),
                    ["bound"] = new JArray(inventory.Items.OfType<ItemEntityWeapon>().Where(item => EarlyFirearm(item) && ReferenceEquals(ProductItems.BatteredOwner(item), unit))
                        .Select(item => item.Blueprint.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray()),
                    ["choices"] = new JArray(StarterSelection().AllFeatures.Where(choice => unit.Descriptor.Progression.Features.HasFact(choice)).Select(choice => choice.name).ToArray())
                };
            return result;
        }

        private static bool EarlyFirearm(ItemEntityWeapon item) =>
            new[] { "Pistol", "Musket", "Blunderbuss" }.Any(kind => ReferenceEquals(item.Blueprint, Firearm(kind)));

        private static int Delta(JObject before, JObject after, string path) => (int)after.SelectToken(path) - (int)before.SelectToken(path);

        /// <summary>Exactly this firearm with one set of supplies for this owner; null means nothing at all.</summary>
        private void ExpectStarter(string title, UnitEntityData unit, JObject before, JObject after, string kind)
        {
            foreach (string each in new[] { "Pistol", "Musket", "Blunderbuss" })
                Expect(Delta(before, after, "guns." + each) == (each == kind ? 1 : 0), title + ": " + each + " count");
            int supplies = kind == null ? 0 : 20;
            Expect(Delta(before, after, "powder") == supplies && Delta(before, after, "balls") == supplies && Delta(before, after, "kits") == (kind == null ? 0 : 1), title + ": supplies");
            Expect(Delta(before, after, "grants") == (kind == null ? 0 : 1), title + ": number of grants");
            if (kind == null) return;
            JToken owner = after["owners"][unit.UniqueId];
            Expect((bool)owner["received"] && owner["bound"].Count() == 1 && (string)owner["bound"][0] == Firearm(kind).Name, title + ": owner and receipt");
        }

        private static JToken StarterOffer(JObject level) => level["picks"].FirstOrDefault(value => (string)value["selection"] == StarterSelection().AssetGuid);

        /// <summary>A new mercenary, the game's own custom companion, without any level.</summary>
        private UnitEntityData Mercenary(string label, Vector3 at)
        {
            UnitEntityData unit = Game.Instance.CreateUnitVacuum(BlueprintRoot.Instance.CustomCompanion);
            unit.Position = at;
            mercenaries.Add(unit);
            return unit;
        }

        private readonly List<UnitEntityData> mercenaries = new List<UnitEntityData>();

        private IEnumerator<object> StarterChoiceCreation()
        {
            Game.Instance.IsPaused = true;
            Record["status"] = (string)Product(ChoiceType).GetProperty("Status", Any).GetValue(null, null);
            Expect((string)Record["status"] == "offered", "the choice is not offered");
            BlueprintFeatureSelection selection = StarterSelection();
            Record["presentation"] = new JArray(new BlueprintFeature[] { selection }.Concat(selection.AllFeatures).Select(value => (object)new JObject
                { ["name"] = value.Name, ["text"] = value.Description, ["icon"] = value.Icon == null ? null : value.Icon.name }).ToArray());
            Expect(selection.Icon != null && selection.AllFeatures.Length == 3 && selection.AllFeatures.All(value => value.Icon != null), "a choice has no icon");
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            var created = new JObject();
            Record["mercenaries"] = created;
            var cases = new List<Tuple<string, string, string, string>>();
            foreach (string kind in new[] { "Pistol", "Musket", "Blunderbuss" })
            {
                cases.Add(Tuple.Create("base, " + kind, (string)null, kind, kind));
                cases.Add(Tuple.Create("Mysterious Stranger, " + kind, "MysteriousStranger", kind, kind));
            }
            cases.Add(Tuple.Create("Pistolero", "Pistolero", "Blunderbuss", "Pistol"));
            cases.Add(Tuple.Create("Musket Master", "MusketMaster", "Blunderbuss", "Musket"));
            BlueprintItem[] classItems = slinger.StartingItems;
            string listBefore = string.Join(",", classItems.Select(item => item.AssetGuid).ToArray());
            foreach (var one in cases)
            {
                var row = new JObject();
                created[one.Item1] = row;
                UnitEntityData unit = Mercenary("StarterMercenary", Near(2f, 0f));
                JObject before = StarterLedger(unit);
                LevelWith(unit, slinger, 1, StarterPick(one.Item3), row, archetype: one.Item2 == null ? null : SlingerArchetype(one.Item2));
                JObject after = StarterLedger(unit);
                row["before"] = before;
                row["after"] = after;
                bool free = one.Item2 == null || one.Item2 == "MysteriousStranger";
                Expect((bool)StarterOffer(row)["selectionPresent"] == free && (bool)StarterOffer(row)["selected"] == free, one.Item1 + ": choice offered");
                ExpectStarter(one.Item1, unit, before, after, one.Item4);
                ItemEntityWeapon held = unit.Body.PrimaryHand.MaybeWeapon ?? unit.Body.SecondaryHand.MaybeWeapon;
                row["held"] = held == null ? null : held.Blueprint.name;
                Expect(held != null && ReferenceEquals(held.Blueprint, Firearm(one.Item4)), one.Item1 + ": the starter is not in hand");
                row["money"] = Delta(before, after, "money");
                Expect((int)row["money"] == (int)created.Properties().First().Value["money"], one.Item1 + ": starting gold differs by choice");
                // The level 2 page has no second choice.
                var next = new JObject();
                row["level2"] = next;
                LevelWith(unit, slinger, 2, StarterPick("Musket"), next);
                Expect(!(bool)StarterOffer(next)["selectionPresent"], one.Item1 + ": offered again at level 2");
                ExpectStarter(one.Item1 + ", level 2", unit, after, StarterLedger(unit), null);
                yield return null;
            }
            Expect(ReferenceEquals(classItems, slinger.StartingItems) && listBefore == string.Join(",", slinger.StartingItems.Select(item => item.AssetGuid).ToArray()),
                "the class's own list of starting items changed");
        }

        private IEnumerator<object> StarterChoiceChanges()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            var rows = new JObject();
            Record["changes"] = rows;

            // Cancelled: the page was filled in, nothing was committed.
            UnitEntityData unit = Mercenary("StarterCancel", Near(2f, 0f));
            JObject start = StarterLedger(unit);
            var cancelled = Row2(rows, "cancelled");
            LevelWith(unit, slinger, 1, StarterPick("Musket"), cancelled, cancelInsteadOfCommit: true);
            JObject ledger = StarterLedger(unit);
            cancelled["after"] = ledger;
            ExpectStarter("cancelled", unit, start, ledger, null);
            Expect(JToken.DeepEquals(start, ledger) && !ledger["owners"][unit.UniqueId]["choices"].Any(), "cancelling left something behind");

            // The same character: musket, back, blunderbuss, back to the class page, Pistolero, back, base class, pistol.
            var changed = Row2(rows, "changed mind");
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null, LevelUpState.CharBuildMode.CharGen);
            CompleteCharGen(controller, changed);
            controller.SelectClass(slinger, false);
            controller.ApplyClassMechanics();
            changed["musket"] = Choose(controller, "Musket");
            changed["blunderbuss instead"] = Choose(controller, "Blunderbuss");
            changed["Pistolero"] = controller.AddArchetype(SlingerArchetype("Pistolero"));
            controller.ApplyClassMechanics();
            changed["offered to the Pistolero"] = controller.State.Selections.Any(value => ReferenceEquals(value.Selection, StarterSelection()));
            changed["kept by the Pistolero"] = StarterSelection().AllFeatures.Any(value => controller.Preview.Progression.Features.HasFact(value));
            Expect(!(bool)changed["offered to the Pistolero"] && !(bool)changed["kept by the Pistolero"], "a Pistolero kept the choice");
            controller.RemoveArchetype(SlingerArchetype("Pistolero"));
            controller.ApplyClassMechanics();
            controller.Cancel();
            Expect(JToken.DeepEquals(start, StarterLedger(unit)), "changing the choice touched the party");
            var final = Row2(rows, "final choice");
            LevelWith(unit, slinger, 1, StarterPick("Pistol"), final);
            ledger = StarterLedger(unit);
            final["after"] = ledger;
            ExpectStarter("final choice", unit, start, ledger, "Pistol");
            Expect(string.Join(",", ledger["owners"][unit.UniqueId]["choices"].Select(value => (string)value).ToArray()) == "KMG_StartingFirearm_Pistol", "an earlier choice stayed");
            yield return null;

            // A grant that fails after the firearm and the supplies exist: everything goes, the choice too.
            unit = Mercenary("StarterFault", Near(2f, 1.5f));
            start = StarterLedger(unit);
            var fault = Row2(rows, "failed grant");
            Harmony12.HarmonyInstance harmony = Harmony12.HarmonyInstance.Create("KmgLoaderCompat.StarterFault");
            MethodInfo bind = Product("KingmakerGunslinger.Gunsmithing.BatteredFirearmOriginRuntime").GetMethod("Bind", Any);
            var thrower = typeof(DeedLifecycleProbe).GetMethod("RefuseBinding", Any);
            harmony.Patch(bind, new Harmony12.HarmonyMethod(thrower), null, null);
            try { LevelWith(unit, slinger, 1, StarterPick("Blunderbuss"), fault); }
            catch (Exception exception) { fault["error"] = (exception.InnerException ?? exception).Message; }
            finally { harmony.Unpatch(bind, thrower); }
            ledger = StarterLedger(unit);
            fault["after"] = ledger;
            Expect(fault["error"] != null, "the injected failure did not reach the commit");
            Expect(!(bool)ledger["owners"][unit.UniqueId]["received"] && !ledger["owners"][unit.UniqueId]["choices"].Any(), "a failed grant left a receipt or the chosen feature");
            ExpectStarter("failed grant", unit, start, ledger, null);

            unit = Mercenary("StarterAfterFault", Near(2f, 3f));
            start = StarterLedger(unit);
            var later = Row2(rows, "next character after the failure");
            LevelWith(unit, slinger, 1, StarterPick("Blunderbuss"), later);
            ExpectStarter("next character", unit, start, StarterLedger(unit), "Blunderbuss");
        }

        private static JObject Row2(JObject parent, string name)
        {
            var child = new JObject();
            parent[name] = child;
            return child;
        }

        private static void RefuseBinding() { throw new InvalidOperationException("injected binding failure"); }

        private static bool Choose(LevelUpController controller, string kind)
        {
            FeatureSelectionState state = controller.State.Selections.FirstOrDefault(value => ReferenceEquals(value.Selection, StarterSelection()));
            return state != null && controller.SelectFeature(state, StarterChoice(kind));
        }

        private IEnumerator<object> StarterChoiceOrders()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class"), fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            BlueprintArchetype chemist = ChemistArchetype();
            BlueprintCharacterClass alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var rows = new JObject();
            Record["orders"] = rows;

            UnitEntityData late = StarterCompanion(Near(2f, 0f));
            LevelWith(late, fighter, 1, new Pick[0], Row2(rows, "Fighter 1"));
            JObject before = StarterLedger(late);
            var row = Row2(rows, "then Gunslinger 1, Musket");
            LevelWith(late, slinger, 1, StarterPick("Musket"), row, multiclass: true);
            row["after"] = StarterLedger(late);
            Expect((bool)StarterOffer(row)["selected"], "a later first Gunslinger level offers no choice");
            ExpectStarter("later first level", late, before, (JObject)row["after"], "Musket");
            Expect(Delta(before, (JObject)row["after"], "money") == 0, "a later first level paid starting gold");
            yield return null;

            UnitEntityData chemistFirst = StarterCompanion(Near(2f, 1.5f));
            before = StarterLedger(chemistFirst);
            row = Row2(rows, "Gun Chemist 1");
            LevelWith(chemistFirst, alchemist, 1, new Pick[0], row, archetype: chemist, finishAlchemist: true);
            JObject middle = StarterLedger(chemistFirst);
            ExpectStarter("Gun Chemist first", chemistFirst, before, middle, "Pistol");
            row = Row2(rows, "then Gunslinger 1 after Gun Chemist");
            LevelWith(chemistFirst, slinger, 1, StarterPick("Blunderbuss"), row, multiclass: true);
            row["selectionUsable"] = ((JArray)row["unselectedSelectionsBeforeCompletion"]).Any(value => (string)value == StarterSelection().name);
            Expect(!(bool)StarterOffer(row)["offered"] && !(bool)row["selectionUsable"], "a second choice after the shared starter");
            ExpectStarter("Gunslinger after Gun Chemist", chemistFirst, middle, StarterLedger(chemistFirst), null);
            yield return null;

            UnitEntityData slingerFirst = StarterCompanion(Near(2f, 3f));
            before = StarterLedger(slingerFirst);
            LevelWith(slingerFirst, slinger, 1, StarterPick("Blunderbuss"), Row2(rows, "Gunslinger 1, Blunderbuss"));
            middle = StarterLedger(slingerFirst);
            ExpectStarter("Gunslinger first", slingerFirst, before, middle, "Blunderbuss");
            LevelWith(slingerFirst, alchemist, 1, new Pick[0], Row2(rows, "then Gun Chemist 1"), multiclass: true, archetype: chemist, finishAlchemist: true);
            ExpectStarter("Gun Chemist after Gunslinger", slingerFirst, middle, StarterLedger(slingerFirst), null);
        }

        /// <summary>The fixture's main character is retrained in and out twice; the starter is sold in between.</summary>
        private IEnumerator<object> StarterChoiceRespec()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class"), fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            var rows = new JObject();
            Record["respecs"] = rows;
            Func<UnitEntityData> main = () => Game.Instance.Player.MainCharacter.Value;
            foreach (object wait in RespecInto(rows, "to Fighter", new Pick[0], null, fighter)) yield return wait;
            JObject before = StarterLedger(main());
            bool had = (bool)before["owners"][main().UniqueId]["received"];
            rows["receivedBefore"] = had;
            foreach (object wait in RespecInto(rows, "to Gunslinger, Musket", StarterPick("Musket"), null, slinger)) yield return wait;
            JObject first = StarterLedger(main());
            rows["firstLedger"] = first;
            ExpectStarter("first retraining", main(), before, first, had ? null : "Musket");
            ItemEntityWeapon starter = Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>().FirstOrDefault(item => EarlyFirearm(item) && ReferenceEquals(ProductItems.BatteredOwner(item), main()));
            if (starter != null)
            {
                if (starter.HoldingSlot != null) starter.HoldingSlot.RemoveItem();
                Game.Instance.Player.Inventory.Remove(starter);
            }
            JObject sold = StarterLedger(main());
            foreach (var step in new[] { Tuple.Create("out 1", fighter), Tuple.Create("in 1", slinger), Tuple.Create("out 2", fighter), Tuple.Create("in 2", slinger) })
            {
                JObject earlier = StarterLedger(main());
                foreach (object wait in RespecInto(rows, step.Item1, StarterPick("Blunderbuss"), null, step.Item2)) yield return wait;
                JObject now = StarterLedger(main());
                rows[step.Item1 + " ledger"] = now;
                ExpectStarter(step.Item1, main(), earlier, now, null);
                Expect(!rows[step.Item1]["preparation"]["picks"].Any(value => (bool)value["offered"]), step.Item1 + ": a choice was offered again");
            }
            rows["moneyOverFourRetrainings"] = Delta(sold, StarterLedger(main()), "money");
            // A second owner with the same kind of firearm, for the load.
            UnitEntityData second = StarterCompanion(Near(2f, 1f));
            LevelWith(second, slinger, 1, StarterPick("Musket"), Row2(rows, "second owner"));
            Record["secondOwner"] = second.UniqueId;
            Record["ledger"] = StarterLedger(main(), second);
        }

        private IEnumerator<object> StarterChoiceLoaded()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData second = Game.Instance.Player.AllCharacters.Single(unit => unit != main &&
                unit.Descriptor.Progression.Features.HasFact(StarterChoice("Musket")));
            JObject loaded = StarterLedger(main, second);
            Record["ledger"] = loaded;
            Expect((bool)loaded["owners"][main.UniqueId]["received"] && !loaded["owners"][main.UniqueId]["bound"].Any(), "the sold starter's owner");
            Expect((bool)loaded["owners"][second.UniqueId]["received"] && loaded["owners"][second.UniqueId]["bound"].Count() == 1, "the second owner");
            Expect((long)loaded["grants"] == 0, "the load granted a starter");
            // Two identical muskets, each sound for its own owner only.
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            UnitEntityData third = StarterCompanion(Near(2f, 2f));
            var created = new JObject();
            Record["third"] = created;
            LevelWith(third, slinger, 1, StarterPick("Musket"), created);
            var conditions = new JObject();
            Record["effective"] = conditions;
            foreach (UnitEntityData user in new[] { second, third })
                foreach (UnitEntityData owner in new[] { second, third })
                {
                    ItemEntityWeapon gun = Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>().Single(item => EarlyFirearm(item) && ReferenceEquals(ProductItems.BatteredOwner(item), owner));
                    Type resolver = Product("KingmakerGunslinger.Gunsmithing.BatteredFirearmRuntimeUseResolver");
                    object actual = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal");
                    object result = resolver.GetMethod("Evaluate", Any).Invoke(Activator.CreateInstance(resolver, true), new[] { gun, user, actual, (object)1 });
                    string condition = Member(result, "EffectiveCondition").ToString();
                    conditions[(user == second ? "second" : "third") + " holding the gun of " + (owner == second ? "second" : "third")] = condition;
                    Expect(condition == (ReferenceEquals(user, owner) ? "Normal" : "Broken"), "effective condition by owner");
                }
            yield return GameSeconds(0.1);
        }
    }
}
