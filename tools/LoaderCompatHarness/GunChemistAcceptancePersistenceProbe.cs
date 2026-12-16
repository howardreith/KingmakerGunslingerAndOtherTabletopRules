using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.Items;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.DragNDrop;
using UnityEngine.EventSystems;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC04 (exact-item persistence) and GC05 (reload transactions).
    /// Setup (saved as gcp1): a level-8 Gun Chemist ("GC Persist Chemist", Int 18) and a level-1 Gunslinger ("GC Persist
    /// Wielder") from the real default-character blueprint. Items: two same-blueprint pistols, one infused and one ordinary
    /// (P1, P2); a third infused by the chemist and handed to the Gunslinger (P3); a fourth infused, then half its lifetime
    /// elapses (P4); a fifth infused, then its lifetime passes (P5); Flare and Dragon's Breath loads in Normal and Broken
    /// state (P6, P7, B1, B2); loose and Paper loads made by the existing reload (P8, P9). The reload step (not saved)
    /// exercises manual, automatic, off-hand and multiclass Lightning reloads with Infuse Next Reload armed, a reload
    /// cancelled before commit, an empty selected stack, an incompatible selected supply, occupied hands, and a supply
    /// switched after loading.
    /// Check (fresh process): every item keeps its own loaded identity, condition, layer, creator record and remaining time;
    /// the infused P1 fires first (live, one packet) and the ordinary P2 after (none); the Gunslinger fires P3 live with the
    /// chemist's values; P5 lost only its layer, with no refund.
    /// Module-off check (fresh process, the Gunslinger module switched off through the loader panel): gcp1 loads and the
    /// items' base loads hydrate.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string PersistChemistName = "GC Persist Chemist";
        private const string PersistWielderName = "GC Persist Wielder";

        private BlueprintAbility[] Recipes24()
        {
            var craft=Crafting();
            return new[] {ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("8d7bb3a3e9444600b636fa58076a219b"),
                ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("936ffac5400b46b3a72fe503e0947288"),
                craft.CraftFlare,craft.CraftDragon};
        }

        private void BarSlots24(UnitEntityData unit,int start,bool place,JObject row)
        {
            var slots=new JArray();
            row["slots"+start]=slots;
            // UnitUISettings.SetSlot is a direct array write. On a newly
            // constructed companion, GetSlot creates and grows the native array.
            // Do not populate a restored bar before inspecting its saved slots.
            if (place) unit.UISettings.GetSlot(start+5,unit);
            foreach(var bp in Recipes24())
            {
                int index=start+slots.Count;
                var fact=unit.Descriptor.Abilities.GetAbility(bp);
                if (place && fact!=null)
                {
                    // Keep direct facts on a legacy producer. Exercise the same child data the submenu pins on new bars.
                    var parent=bp.Parent==null?null:unit.Descriptor.Abilities.GetAbility(bp.Parent);
                    if (start!=0) Expect(parent!=null,"missing Craft Ammunition menu for a new shortcut");
                    var action=parent==null?new AbilityData(fact):new AbilityData(parent.Data,bp);
                    unit.UISettings.SetSlot(new MechanicActionBarSlotAbility{Unit=unit,Ability=action},index);
                }
                var slot=unit.UISettings.GetSlot(index,unit) as MechanicActionBarSlotAbility;
                var icon=slot?.GetIcon();
                var sample=new JObject { ["index"]=index,["blueprint"]=slot?.Ability?.Blueprint?.AssetGuid,
                    ["owner"]=ReferenceEquals(slot?.Ability?.Caster,unit.Descriptor),["fact"]=fact!=null,
                    ["sprite"]=icon?.name,["correctArt"]=icon!=null && icon==bp.Icon };
                slots.Add(sample);
                Expect(fact!=null && (string)sample["blueprint"]==bp.AssetGuid && (bool)sample["owner"] &&
                    (bool)sample["correctArt"],"recipe slot "+index+" "+bp.name);
            }
            foreach(var mode in new[]{Toggle(unit),FullAttackArm(unit)})
            {
                int index=start+slots.Count;
                if(place && mode!=null) unit.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility {
                    Unit=unit,ActivatableAbility=mode}, index);
                var slot=unit.UISettings.GetSlot(index,unit) as MechanicActionBarSlotActivableAbility;
                var icon=slot?.GetIcon();
                slots.Add(new JObject { ["index"]=index,["blueprint"]=slot?.ActivatableAbility?.Blueprint?.AssetGuid,
                    ["instance"]=mode!=null && ReferenceEquals(slot?.ActivatableAbility,mode),["sprite"]=icon?.name,
                    ["resource"]=slot?.GetResource(),["on"]=mode?.IsOn });
                Expect(mode!=null && ReferenceEquals(slot?.ActivatableAbility,mode) && icon!=null &&
                    icon==mode.Blueprint.Icon,"mode slot "+index);
            }
        }

        internal static bool PreWalletInput(JObject input)
        {
            return (string)input["name"] == "Manual_1_gcbar24.zks" &&
                (string)input["sha256"] == "e984863614089eb83cf943d4e00a5d95031c047508fffe0798f7e44cebc8df95";
        }

        private static bool PaidRecipe(JObject row, bool paper)
        {
            return (bool?)row["fresh"] == true && (bool?)row["allReady"] == true &&
                (int?)row["commands"] == 1 && ((int?)row["command"] ?? 0) != 0 &&
                (bool?)row["exact"] == true && (bool?)row["finished"] == true &&
                (string)row["terminal"] == "Success" && (bool?)row["used"] == true &&
                (bool?)row["allBlocked"] == true && (long?)row["before"]?["money"] == 200 &&
                (long?)row["after"]?["money"] == (paper ? 176 : 180) &&
                (int?)row["after"]?["paper"] - (int?)row["before"]?["paper"] == (paper ? 20 : 0) &&
                (int?)row["after"]?["flare"] - (int?)row["before"]?["flare"] == (paper ? 0 : 20) &&
                (int?)row["after"]?["dragon"] - (int?)row["before"]?["dragon"] == 0;
        }

        private IEnumerable<object> PayFromSlot(UnitEntityData actor, ActionBarSlot slot, JObject evidence, bool paper)
        {
            var f = Crafting();
            var bag = Game.Instance.Player.Inventory;
            if (bag.Count(f.Kit) == 0) bag.Add(f.Kit,1);
            // Keep enough for even the most expensive alternative after paying.
            SetMoney(200);
            var recipes = Recipes24();
            var expected = paper ? recipes[1] : f.CraftFlare;
            var menu = actor.Descriptor.Abilities.GetAbility(expected.Parent);
            bool CanUse(BlueprintAbility bp) => new AbilityData(menu.Data,bp).IsAvailableForCast;
            JObject State()
            {
                var s = Balances(f,actor);
                s["paper"] = bag.Count(f.Paper);
                return s;
            }
            evidence["fresh"] = !actor.Descriptor.HasFact(f.Marker);
            evidence["before"] = State();
            evidence["allReady"] = recipes.All(CanUse);
            var source = slot?.MechanicSlot?.GetContentData() as AbilityData;
            var previous = actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>().ToArray();
            if (source == null || source.Blueprint != expected || source.Caster != actor.Descriptor)
            {
                Expect(false,"wrong saved or menu recipe");
                yield break;
            }
            slot.OnClick();
            var commands = actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>()
                .Where(c=>!previous.Contains(c)).Distinct().ToArray();
            var cmd = commands.FirstOrDefault();
            evidence["commands"] = commands.Length;
            evidence["command"] = Id19(cmd);
            evidence["exact"] = cmd != null && cmd.Spell.Blueprint == expected && cmd.Executor == actor &&
                cmd.Spell.Caster == actor.Descriptor;
            Game.Instance.IsPaused = false;
            yield return GameSeconds(2);
            Game.Instance.IsPaused = true;
            evidence["after"] = State();
            evidence["finished"] = cmd?.IsFinished;
            evidence["terminal"] = cmd?.Result.ToString();
            evidence["used"] = actor.Descriptor.HasFact(f.Marker);
            evidence["allBlocked"] = recipes.All(bp=>!CanUse(bp));
            Expect(PaidRecipe(evidence,paper),paper?"Paper menu payment":"Flare shortcut payment");
        }

        private IEnumerable<object> WalletShortcut(UnitEntityData actor, bool produce, JObject row, JArray photos, bool priorWallet)
        {
            var f = Crafting();
            var bar = ActionBarManager.Instance;
            var menuFact = actor.Descriptor.Abilities.GetAbility(
                ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("ad3bd5d24e5844d89181eb660efad9c2"));
            int index = priorWallet ? 2 : 11;
            var evidence = new JObject { ["index"] = index, ["menu"] = menuFact?.Blueprint.AssetGuid };
            row[priorWallet ? "originalShortcut" : "wallet"] = evidence;
            var pin = bar.GetComponentsInChildren<ActionBarIndexSlot>(false)
                .SingleOrDefault(s => (int)Member(s,"m_Index") == index);
            if (menuFact == null || pin == null) { Expect(false,"missing wallet or native bar slot"); yield break; }
            if (produce)
            {
                var group = bar.Group.GroupElements.First(v => v.SlotType == ActionBarSlotType.ActivatableAbility);
                if (!group.ToggleState) group.OnClick();
                foreach (var wait in Frames(22)) yield return wait;
                var top = group.GetComponentsInChildren<ActionBarGroupSlot>(false);
                var wallet = top.SingleOrDefault(s => ReferenceEquals(SlotFact(s),menuFact.Blueprint));
                var recipes = Recipes24();
                Expect(!top.Any(s=>recipes.Any(b=>ReferenceEquals(b,SlotFact(s)))),"loose top-level recipe");
                ActionBarSpellsGroup popup = null;
                try
                {
                    if (wallet == null) { Expect(false,"no visible wallet"); yield break; }
                    var before = Balances(f,actor);
                    RevealIconRow(wallet.transform);
                    wallet.OnToggleGroupClick();
                    foreach(var wait in Frames(20)) yield return wait;
                    popup = (ActionBarSpellsGroup)Member(wallet,"SubGroup");
                    var children = popup == null ? new ActionBarSpontaneousConvertedSlot[0] :
                        popup.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false)
                        .Where(s=>s.MechanicSlot?.GetContentData() is AbilityData).ToArray();
                    var visible = children.Select(s=>((AbilityData)s.MechanicSlot.GetContentData()).Blueprint).ToArray();
                    evidence["children"] = new JArray(visible.Select(bp=>bp.AssetGuid));
                    Expect(visible.SequenceEqual(recipes),"wallet recipe order");
                    var child = children.SingleOrDefault(s=>ReferenceEquals(SlotFact(s),f.CraftFlare));
                    if (child == null) { Expect(false,"Flare drag source missing"); yield break; }
                    foreach(var wait in CaptureGc(photos,"wallet-"+actor.CharacterName.Replace(" ","-"))) yield return wait;
                    var drag = DragNDropManager.Instance;
                    var pointer = new PointerEventData(EventSystem.current) { position=pin.transform.position };
                    drag.OnBeginDrag(pointer,child.gameObject);
                    try
                    {
                        evidence["drag"] = DragNDropManager.IsDraggingSomething &&
                            DragNDropManager.ItemBeingDragged == child.gameObject;
                        drag.OnDrop(pointer,pin.gameObject);
                    }
                    finally { drag.OnEndDrag(pointer); }
                    evidence["costFree"] = JToken.DeepEquals(before,Balances(f,actor));
                    Expect((bool)evidence["drag"] && (bool)evidence["costFree"],"wallet opening or native drag cost");
                }
                finally
                {
                    if (popup != null && popup.gameObject.activeInHierarchy) popup.Hide(true);
                    if (group.ToggleState) group.OnClick();
                }
                foreach(var wait in Frames(12)) yield return wait;
            }
            var saved = actor.UISettings.GetSlot(index,actor);
            var action = saved?.GetContentData() as AbilityData;
            evidence["type"] = saved?.GetType().Name;
            evidence["child"] = action?.Blueprint.AssetGuid;
            evidence["icon"] = saved?.GetIcon() == f.CraftFlare.Icon;
            evidence["owner"] = ReferenceEquals(action?.Caster,actor.Descriptor);
            if (action?.Blueprint != f.CraftFlare || !(bool)evidence["owner"] || !(bool)evidence["icon"] ||
                !ReferenceEquals(SlotFact(pin),f.CraftFlare))
            {
                Expect(false,"native dropped shortcut before/after restart");
                yield break;
            }
            if (produce) yield break;
            if (priorWallet && !(saved is MechanicActionBarSlotAbility))
            {
                Expect(false,"pre-wallet Flare is not the original direct ability");
                yield break;
            }
            foreach (var w in CaptureGc(photos,(priorWallet?"original-":"dropped-")+actor.CharacterName.Replace(" ","-")))
                yield return w;
            foreach (var w in PayFromSlot(actor,pin,evidence,false)) yield return w;
        }

        private IEnumerator<object> GunChemistBars24(bool produce,bool legacy,bool priorWallet=false)
        {
            Game.Instance.IsPaused=true;
            var set=ProductStatic(GunChemistRuntimeType,"Blueprints");
            var pool=(BlueprintAbilityResource)Member(set,"Resource");
            var rows=new JObject { ["produce"]=produce,["legacy"]=legacy,["photos"]=new JArray() };
            Record["coldBars"]=rows;
            using(var ammo = new AmmunitionScope())
            foreach(bool enhanced in new[]{false,true})
            {
                string name=enhanced?"GC Bar Full":"GC Bar Reload";
                var actor=produce?StarterCompanion(Near(3f,enhanced ? 2f : -2f)):NamedCharacter(name);
                if(actor==null) { Expect(false,"missing "+name); continue; }
                var row=new JObject();
                rows[name]=row;
                if(produce)
                {
                    actor.Descriptor.CustomName=name;
                    actor.Descriptor.Stats.Intelligence.BaseValue=18;
                    Level(actor,ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                        ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid),8);
                    actor.Descriptor.AddFact((BlueprintFeature)Member(set,"FastOrdnance"));
                    actor.IsBrainActive=false;
                    actor.Descriptor.Resources.Restore(pool);
                    var item=Equip(actor,Firearm("Pistol"));
                    PaperMode(actor,true);
                    ammo.Exactly(0,0,6);
                    SetState(item,EmptyNormal());
                    Toggle(actor).IsOn=true;
                    row["load"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                    Toggle(actor).IsOn=false;
                    if(enhanced) FullAttackArm(actor).IsOn=true; else Toggle(actor).IsOn=true;
                }
                var held=actor.Body.PrimaryHand.MaybeWeapon;
                row["actor"]=actor.UniqueId;
                row["item"]=ItemProof(held);
                row["uses"]=Uses(actor);
                row["maximum"]=pool.GetMaxAmount(actor.Descriptor);
                row["next"]=Toggle(actor)?.IsOn;
                row["full"]=FullAttackArm(actor)?.IsOn;
                row["party"]=Game.Instance.Player.PartyCharacters.Any(r=>r.Value==actor);
                Expect((bool)row["party"] && (bool?)row["next"]==(!legacy && !enhanced) &&
                    (bool?)row["full"]==(!legacy && enhanced) && (int)row["uses"]==(int)row["maximum"]-1 &&
                    (string)row["item"]?["layerStatus"]=="Present" && (int?)row["item"]?["loadedRounds"]==1 &&
                    (string)row["item"]?["loadedAmmunition"]=="kmg.ammunition.paper-cartridge",name+" preference and paid item");
                BarSlots24(actor,0,produce,row);

                var wallet = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("ad3bd5d24e5844d89181eb660efad9c2");
                if (!legacy || wallet != null)
                {
                    int grants = actor.Descriptor.Abilities.RawFacts.Count(fact => ReferenceEquals(fact.Blueprint,wallet));
                    row["walletCount"] = grants;
                    Expect(grants == 1, name+" missing or duplicate Craft Ammunition grant");
                }
                SelectAsPlayer(actor);
                foreach(var w in Frames(30)) yield return w;
                if (!legacy)
                    foreach (var w in WalletShortcut(actor,produce,row,(JArray)rows["photos"],priorWallet)) yield return w;
                if(!produce) BarSlots24(actor,legacy || priorWallet ? 6 : 12,true,row);
                foreach(var w in CaptureGc((JArray)rows["photos"],(produce?"source-":legacy?"legacy-":"loaded-")+
                    (enhanced?"full-bar":"reload-bar"))) yield return w;
                if(!produce)
                {
                    int balance=Uses(actor);
                    actor.Descriptor.Stats.Intelligence.BaseValue+=4;
                    row["raised"]=Uses(actor);
                    row["raisedMax"]=pool.GetMaxAmount(actor.Descriptor);
                    actor.Descriptor.Stats.Intelligence.BaseValue-=4;
                    row["returned"]=Uses(actor);
                    SelectAsPlayer(Game.Instance.Player.MainCharacter.Value);
                    foreach(var w in Frames(5)) yield return w;
                    row["away"]=Uses(actor);
                    SelectAsPlayer(actor);
                    foreach(var w in Frames(5)) yield return w;
                    row["back"]=Uses(actor);
                    Expect((int)row["raisedMax"]>(int)row["maximum"] && (int)row["raised"]==balance &&
                        (int)row["returned"]==balance && (int)row["away"]==balance && (int)row["back"]==balance &&
                        SamePreviewItem((JObject)row["item"],ItemProof(held)),name+" stat and party selection");
                }
            }
            Game.Instance.IsPaused=false;
            yield return GameSeconds(.3);
        }

        private static JObject Items(UnitEntityData unit)
        {
            var items = new JObject();
            for (int set = 0; set < unit.Body.HandsEquipmentSets.Count; set++)
            {
                var hands = unit.Body.HandsEquipmentSets[set];
                // MaybeWeapon substitutes the unarmed weapon for every inactive set.
                items["set" + set + "Primary"] = ItemProof(hands.PrimaryHand.MaybeItem as ItemEntityWeapon);
                items["set" + set + "Secondary"] = ItemProof(hands.SecondaryHand.MaybeItem as ItemEntityWeapon);
            }
            return items;
        }

        private static JObject AllowanceClock(UnitEntityData actor)
        {
            var marker = Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "RoundMarker");
            var current = actor.Descriptor.Buffs.RawFacts.OfType<Kingmaker.UnitLogic.Buffs.Buff>().SingleOrDefault(buff => ReferenceEquals(buff.Blueprint, marker));
            return new JObject { ["used"] = UsedAllowance(actor), ["observedTicks"] = Game.Instance.TimeController.GameTime.Ticks,
                ["endTicks"] = current == null ? (long?)null : current.EndTime.Ticks };
        }

        private IEnumerator<object> GunChemistAcceptancePersistSetup()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            object cartridges = Cartridges();
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 30;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 9);
            chemist.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(set, "ChemicalStability"));
            chemist.Descriptor.CustomName = PersistChemistName;
            chemist.IsBrainActive = false;
            UnitEntityData wielder = PersistentWitness(Near(3f, 2f));
            Level(wielder, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            wielder.Descriptor.CustomName = PersistWielderName;
            wielder.IsBrainActive = false;
            var ammo = new AmmunitionScope();
            ammo.Exactly(40, 40, 10);
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            inventory.Add((BlueprintItem)Member(cartridges, "Flare"), 4);
            inventory.Add((BlueprintItem)Member(cartridges, "DragonsBreath"), 4);
            chemist.Descriptor.Resources.Restore(resource);
            ActivatableAbility next = Toggle(chemist);
            ActivatableAbility useFlare = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseFlare"));
            ActivatableAbility useDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            var rows = new JObject();
            Record["persistSetup"] = rows;

            // Load retained pistols in their final sets outside combat. Set 3 stages inventory and transfer items.
            var attempts = new JArray();
            rows["loadAttempts"] = attempts;
            int loadSet = 3;
            Func<string, bool, string, ItemEntityWeapon> load = (firearm, infused, supply) =>
            {
                var item = new ItemEntityWeapon(Firearm(firearm));
                Kingmaker.Items.Slots.HandSlot target = chemist.Body.HandsEquipmentSets[loadSet].PrimaryHand;
                if (target.HasItem) target.RemoveItem(false);
                chemist.Body.CurrentHandEquipmentSetIndex = loadSet;
                target.InsertItem(item);
                var attempt = new JObject { ["set"] = loadSet, ["activeSet"] = chemist.Body.CurrentHandEquipmentSetIndex,
                    ["exactItem"] = ReferenceEquals(target.MaybeWeapon, item), ["itemBefore"] = ItemProof(item),
                    ["offHandOccupied"] = chemist.Body.HandsEquipmentSets[loadSet].SecondaryHand.HasItem };
                attempts.Add(attempt);
                if (chemist.IsInCombat || chemist.Body.CurrentHandEquipmentSetIndex != loadSet || !ReferenceEquals(chemist.Body.PrimaryHand.MaybeWeapon, item))
                    throw new InvalidOperationException("Loading fixture did not equip the exact item outside combat in set " + loadSet);
                SetState(item, EmptyNormal());
                useFlare.IsOn = supply == "flare";
                useDragon.IsOn = supply == "dragon";
                PaperMode(chemist, supply == "paper");
                next.IsOn = infused;
                attempt["reload"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                attempt["after"] = ItemProof(item);
                next.IsOn = false;
                useFlare.IsOn = false;
                useDragon.IsOn = false;
                PaperMode(chemist, false);
                // Set 3 is the loading bench: the item goes to the inventory; sets 0-2 keep theirs.
                if (loadSet == 3) chemist.Body.HandsEquipmentSets[3].PrimaryHand.RemoveItem(false);
                return item;
            };
            int usesStart = Uses(chemist);
            ItemEntityWeapon p5 = load("Pistol", true, null);
            int usesBeforeExpiry = Uses(chemist);
            long p5Lifetime = (long)ItemProof(p5)["remainingSeconds"];
            Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(p5Lifetime + 30));
            rows["p5Advanced"] = p5Lifetime + 30;
            // The engine's item-enchantment controller removes an expired layer on its own tick, which needs the game running.
            Game.Instance.IsPaused = false;
            for (int frame = 0; frame < 10; frame++) yield return null;
            Game.Instance.IsPaused = true;
            rows["p5AfterExpiry"] = ItemProof(p5);
            rows["usesAfterExpiry"] = Uses(chemist);
            Expect(Uses(chemist) == usesBeforeExpiry, "expiry refunded or spent ordnance");
            loadSet = 2;
            ItemEntityWeapon p4 = load("Pistol", true, null);
            loadSet = 3;
            long lifetime = (long)ItemProof(p4)["remainingSeconds"];
            Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(Math.Max(1, lifetime / 2)));
            rows["p4Lifetime"] = lifetime;
            rows["p4Elapsed"] = Math.Max(1, lifetime / 2);
            loadSet = 0;
            ItemEntityWeapon p1 = load("Pistol", true, null);
            loadSet = 1;
            ItemEntityWeapon p2 = load("Pistol", false, null);
            loadSet = 3;
            ItemEntityWeapon p3 = load("Pistol", true, null);
            ItemEntityWeapon p6 = load("Pistol", false, "flare"), p7 = load("Pistol", false, "flare");
            ItemEntityWeapon b1 = load("Blunderbuss", false, "dragon"), b2 = load("Blunderbuss", false, "dragon");
            SetLoadedState(p7, "Broken");
            SetLoadedState(b2, "Broken");
            ItemEntityWeapon p8 = load("Pistol", false, null), p9 = load("Pistol", false, "paper");
            rows["usesSpent"] = usesStart - Uses(chemist);

            // Placement: chemist set 0 = P1, set 1 = P2, set 2 = P4; the Gunslinger holds P3; the rest in the inventory. The
            // witness blueprint carries its own items in some weapon sets: each slot is emptied first (an occupied slot
            // refuses the insertion).
            Action<Kingmaker.Items.Slots.HandSlot, ItemEntityWeapon> place = (slot, item) =>
            {
                if (slot.HasItem) slot.RemoveItem(false);
                slot.InsertItem(item);
            };
            place(wielder.Body.HandsEquipmentSets[0].PrimaryHand, p3);
            rows["placed"] = new JObject
            {
                ["p1"] = ReferenceEquals(chemist.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem, p1),
                ["p2"] = ReferenceEquals(chemist.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem, p2),
                ["p4"] = ReferenceEquals(chemist.Body.HandsEquipmentSets[2].PrimaryHand.MaybeItem, p4),
                ["p3"] = ReferenceEquals(wielder.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem, p3)
            };
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            wielder.Body.CurrentHandEquipmentSetIndex = 0;
            var inventoryItems = new JObject
            {
                ["p5Expired"] = ItemProof(p5), ["p6FlareNormal"] = ItemProof(p6), ["p7FlareBroken"] = ItemProof(p7),
                ["b1DragonNormal"] = ItemProof(b1), ["b2DragonBroken"] = ItemProof(b2), ["p8Loose"] = ItemProof(p8), ["p9Paper"] = ItemProof(p9)
            };
            rows["chemistHands"] = Items(chemist);
            rows["wielderHands"] = Items(wielder);
            rows["inventoryItems"] = inventoryItems;
            rows["p4RemainingAtSave"] = (long)ItemProof(p4)["remainingSeconds"];
            rows["uses"] = Uses(chemist);
            // Reproduce the native six-second marker with the same product routine, out of combat
            // so the save command remains legal. Do not extend it or reapply it after loading.
            Product(GunChemistRuntimeType).GetMethod("UseAllowance", Any).Invoke(null, new object[] { wielder });
            rows["marker"] = AllowanceClock(wielder);
            Expect((bool)rows["marker"]["used"], "marker missing at save");
            long beforePause = Game.Instance.TimeController.GameTime.Ticks;
            for (int frame = 0; frame < 5; frame++) yield return null;
            rows["pausedTicks"] = Game.Instance.TimeController.GameTime.Ticks - beforePause;
            rows["afterPause"] = ItemProof(p4);
            Expect((long)rows["pausedTicks"] == 0 && JToken.DeepEquals(rows["afterPause"]["deadlineTicks"],
                rows["chemistHands"]["set2Primary"]["deadlineTicks"]), "pause moved the game deadline");
            rows["gameSecondsAtSave"] = Now();
            Expect((string)rows["chemistHands"]["set0Primary"]["layerStatus"] == "Present" &&
                (string)rows["chemistHands"]["set1Primary"]["layerStatus"] == "Absent" &&
                (string)rows["chemistHands"]["set2Primary"]["layerStatus"] == "Present" &&
                (string)rows["wielderHands"]["set0Primary"]["layerStatus"] == "Present" &&
                (string)inventoryItems["p5Expired"]["layerStatus"] == "Absent" && (int)inventoryItems["p5Expired"]["loadedRounds"] == 1,
                "setup: the infused, ordinary, partially elapsed and expired items are not as arranged");
            Expect((string)inventoryItems["p7FlareBroken"]["condition"] == "Broken" && (string)inventoryItems["b2DragonBroken"]["condition"] == "Broken" &&
                (int)inventoryItems["p7FlareBroken"]["loadedRounds"] == 1 && (int)inventoryItems["b1DragonNormal"]["loadedRounds"] == 1,
                "setup: the Normal and Broken cartridge tokens are not as arranged");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.2);
        }

        private static UnitEntityData NamedUnit(string name)
        {
            return Game.Instance.State.Units.FirstOrDefault(unit => unit != null && unit.CharacterName == name);
        }

        private static ItemEntityWeapon InventoryItem(Func<JObject, bool> match)
        {
            return Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>().FirstOrDefault(item => match(ItemProof(item)));
        }

        private IEnumerator<object> GunChemistAcceptancePersistCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData chemist = NamedUnit(PersistChemistName), wielder = NamedUnit(PersistWielderName);
            var rows = new JObject();
            Record["persistCheck"] = rows;
            rows["found"] = new JObject { ["chemist"] = chemist != null, ["wielder"] = wielder != null };
            if (chemist == null || wielder == null) { findings.Add("check: the saved units were not found by name"); yield break; }
            rows["marker"] = AllowanceClock(wielder);
            Expect((bool)rows["marker"]["used"] && (long)rows["marker"]["endTicks"] > (long)rows["marker"]["observedTicks"],
                "live marker lost before fresh-process observation");
            InspectExistingChoices(chemist, true, rows);
            rows["chemistHands"] = Items(chemist);
            rows["wielderHands"] = Items(wielder);
            var stowed = Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>()
                .Where(item => item.HoldingSlot == null && ExactFirearm(item)).Select(ItemProof).ToArray();
            rows["stowed"] = new JArray(stowed);
            foreach (string supply in new[] { "kmg.ammunition.flare-cartridge", "kmg.ammunition.dragons-breath-cartridge" })
                foreach (string condition in new[] { "Normal", "Broken" })
                    Expect(stowed.Any(item => (string)item["loadedAmmunition"] == supply && (string)item["condition"] == condition &&
                        (int?)item["loadedRounds"] == 1), "fresh load: missing " + condition + " " + supply);
            rows["uses"] = Uses(chemist);
            rows["gameSeconds"] = Now();
            rows["inventory"] = new JArray(Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>()
                .Where(item => ExactFirearm(item)).Select(item => ItemProof(item)));
            JObject hands = (JObject)rows["chemistHands"];
            Expect((string)hands["set0Primary"]["layerStatus"] == "Present" && (string)hands["set1Primary"]["layerStatus"] == "Absent" &&
                (int)hands["set1Primary"]["loadedRounds"] == 1 && (string)hands["set2Primary"]["layerStatus"] == "Present",
                "fresh load: P1/P2/P4 lost their own loaded state or layer");
            // P4 was saved with about half its lifetime left (Intelligence 30: 10 rounds); a fresh load must not restart it.
            Expect((long)hands["set2Primary"]["remainingSeconds"] > 0 && (long)hands["set2Primary"]["remainingSeconds"] <= 40,
                "fresh load: the partially elapsed infusion's lifetime was restarted or lost");
            Expect((string)rows["wielderHands"]["set0Primary"]["layerStatus"] == "Present",
                "fresh load: the transferred infusion (P3) did not persist on the Gunslinger's item");

            UnitEntityData target = SpawnHostile(chemist, chemist.Position + chemist.OrientationDirection * 6f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (Kingmaker.Blueprints.GameLogicComponent)null, ModifierDescriptor.None);
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            wielder.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            observer.Shooters.Add(wielder);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            var shots = new JObject();
            rows["shots"] = shots;
            Game.Instance.IsPaused = false;
            // The reverse order of the first proof: the infused P1 first, then the ordinary P2 in the next round.
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            foreach (object wait in FireHeld(chemist, target, shots, "infusedFirst")) yield return wait;
            Game.Instance.IsPaused = false;
            yield return GameSeconds(6.5);
            chemist.Body.CurrentHandEquipmentSetIndex = 1;
            Game.Instance.IsPaused = false;
            yield return Until("the native set switch before firing P2", () => chemist.Body.CurrentHandEquipmentSetIndex == 1 &&
                ReferenceEquals(chemist.Body.PrimaryHand.MaybeWeapon, chemist.Body.HandsEquipmentSets[1].PrimaryHand.MaybeWeapon) &&
                !chemist.Commands.Raw.OfType<UnitSwitchHandEquipmentSet>().Any(c => !c.IsFinished), 12);
            foreach (object wait in FireHeld(chemist, target, shots, "ordinarySecond")) yield return wait;
            Game.Instance.IsPaused = false;
            yield return GameSeconds(6.5);
            // The Gunslinger fires the chemist's infusion.
            foreach (object wait in FireHeld(wielder, target, shots, "transferred")) yield return wait;
            Game.Instance.IsPaused = true;
            Expect((long)shots["infusedFirst"]["liveDischargesDelta"] == 1 && (long)shots["infusedFirst"]["deliveriesDelta"] == 1,
                "reverse order: the infused P1 did not discharge live with one packet");
            Expect((long)shots["ordinarySecond"]["deliveriesDelta"] == 0 && (int)shots["ordinarySecond"]["itemAfter"]["loadedRounds"] == 0,
                "reverse order: the ordinary P2 delivered ordnance or never fired");
            Expect((long)shots["transferred"]["liveDischargesDelta"] == 1 &&
                ((string)shots["transferred"]["lastDelivery"] ?? "").Contains("creator=" + chemist.UniqueId),
                "transfer: the Gunslinger's shot was not live with the chemist's record");
        }

        // Read older released-format tokens on their original physical pistols, before acting or saving.
        private IEnumerator<object> GunChemistLegacyLoads(bool paper)
        {
            var unit = Game.Instance.Player.MainCharacter.Value;
            var primary = unit.Body.PrimaryHand.MaybeItem as ItemEntityWeapon;
            var secondary = unit.Body.SecondaryHand.MaybeItem as ItemEntityWeapon;
            var first = ItemProof(primary);
            var second = ItemProof(secondary);
            Record["legacyLoads"] = new JObject { ["primary"] = first, ["secondary"] = second };
            Expect(primary != null && secondary != null && !ReferenceEquals(primary, secondary) &&
                primary.Blueprint == secondary.Blueprint, "legacy pistols were not a distinct pair");
            string supply = paper ? "kmg.ammunition.paper-cartridge" : "kmg.debug.lead-ball";
            Expect((int?)first["loadedRounds"] == 1 && (string)first["loadedAmmunition"] == supply &&
                (string)first["condition"] == "Normal" && (string)first["layerStatus"] == "Absent", "legacy primary did not hydrate");
            Expect((int?)second["loadedRounds"] == (paper ? 0 : 1) &&
                (string)second["condition"] == (paper ? "Broken" : "Normal") &&
                (paper || (string)second["loadedAmmunition"] == supply) && (string)second["layerStatus"] == "Absent",
                "legacy secondary did not hydrate");
            yield break;
        }

        private static bool ExactFirearm(ItemEntityWeapon item)
        {
            return (bool)Product("KingmakerGunslinger.Actions.ExactEquippedFirearmResolver").GetMethod("IsMarkedFirearm", Any)
                .Invoke(null, new object[] { item });
        }

        /// <summary>Module off (fresh process): the save loads and the items' base loads hydrate.</summary>
        private IEnumerator<object> GunChemistAcceptancePersistModuleOff()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["persistModuleOff"] = rows;
            UnitEntityData chemist = NamedUnit(PersistChemistName), wielder = NamedUnit(PersistWielderName);
            rows["found"] = new JObject { ["chemist"] = chemist != null, ["wielder"] = wielder != null };
            if (chemist != null) rows["chemistHands"] = Items(chemist);
            if (wielder != null) rows["wielderHands"] = Items(wielder);
            rows["inventory"] = new JArray(Game.Instance.Player.Inventory.Items.OfType<ItemEntityWeapon>()
                .Where(item => ExactFirearm(item)).Select(item => ItemProof(item)));
            rows["archetypePublished"] = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid).Archetypes
                .Any(value => value.AssetGuid == GunChemistArchetypeGuid);
            Expect(chemist != null && wielder != null, "module off: the saved units did not load");
            Expect(chemist != null && (int)rows["chemistHands"]["set1Primary"]["loadedRounds"] == 1,
                "module off: an item's base load did not hydrate");
            if (chemist != null)
            {
                InspectExistingChoices(chemist, false, rows);
                Expect((string)rows["chemistHands"]["set0Primary"]["layerStatus"] == "Present" &&
                    (string)rows["chemistHands"]["set2Primary"]["layerStatus"] == "Present", "off lost paid layer");
            }
            Expect(!(bool)rows["archetypePublished"], "module off: the archetype is still offered");
            foreach (string supply in new[] { "kmg.ammunition.flare-cartridge", "kmg.ammunition.dragons-breath-cartridge" })
                foreach (string condition in new[] { "Normal", "Broken" })
                    Expect(((JArray)rows["inventory"]).Any(item => (string)item["loadedAmmunition"] == supply &&
                        (string)item["condition"] == condition && (int?)item["loadedRounds"] == 1),
                        "module off: missing " + condition + " " + supply);
            yield break;
        }

        private IEnumerator<object> GunChemistRestoredChoices()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["restoredChoices"] = rows;
            var chemist = NamedUnit(PersistChemistName);
            rows["chemistHands"] = Items(chemist);
            InspectExistingChoices(chemist, true, rows);
            yield break;
        }

        // ---- GC05: reload transactions ----

        private static bool Unchanged(JObject before, JObject after)
        {
            return (int)before["uses"] == (int)after["uses"] && (bool)before["intentArmed"] == (bool)after["intentArmed"] &&
                JToken.DeepEquals(before["ammunition"], after["ammunition"]) && (int)before["flare"] == (int)after["flare"] &&
                (int)before["item"]["loadedRounds"] == (int)after["item"]["loadedRounds"] &&
                JToken.DeepEquals(before["item"]["loadedAmmunition"], after["item"]["loadedAmmunition"]);
        }

        private JObject ReloadSnapshot(UnitEntityData unit, ItemEntityWeapon item, ActivatableAbility next, AmmunitionScope ammo)
        {
            return new JObject
            {
                ["uses"] = Uses(unit), ["intentArmed"] = next != null && next.IsOn, ["ammunition"] = ammo.Counts(),
                ["flare"] = Game.Instance.Player.Inventory.Count((BlueprintItem)Member(Cartridges(), "Flare")),
                ["item"] = ItemProof(item)
            };
        }

        /// <summary>The real reload ability as a command on the caster itself, run to its end.</summary>
        private IEnumerable<object> ReloadByCommand(UnitEntityData unit, BlueprintAbility ability, JObject row, bool cancelBeforeStart = false,
            AbilityData shared = null, List<UnitUseAbility> copies = null)
        {
            Ability fact = unit.Descriptor.Abilities.GetAbility(ability);
            row["hasAbility"] = fact != null;
            if (fact == null) yield break;
            var data = shared ?? new AbilityData(fact);
            row["availableForCast"] = data.IsAvailableForCast;
            var command = new UnitUseAbility(data, new TargetWrapper(unit)) { CreatedByPlayer = true };
            copies?.Add(command);
            command.IgnoreCooldown(null);
            unit.CombatState.Cooldown.MoveAction = 0f;
            unit.CombatState.Cooldown.StandardAction = 0f;
            Game.Instance.IsPaused = true;
            unit.Commands.Run(command);
            if (cancelBeforeStart) unit.Commands.InterruptAll(true);
            Game.Instance.IsPaused = false;
            float r0 = Time.realtimeSinceStartup;
            yield return Until("the reload command", () => command.IsFinished || Time.realtimeSinceStartup > r0 + 8f, 60);
            for (int frame = 0; frame < 5; frame++) yield return null;
            Game.Instance.IsPaused = true;
            row["started"] = command.IsStarted;
            row["commandResult"] = command.Result.ToString();
            row["acted"] = command.IsActed;
        }

        private IEnumerator<object> GunChemistAcceptanceReloads()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            object cartridges = Cartridges();
            var flare = (BlueprintItem)Member(cartridges, "Flare");
            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            chemist.Descriptor.Resources.Restore(resource);
            var ammo = new AmmunitionScope();
            ammo.Exactly(20, 20, 10);
            ActivatableAbility next = Toggle(chemist);
            ActivatableAbility useFlare = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseFlare"));
            ActivatableAbility useDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            var rows = new JObject();
            Record["reloads"] = rows;
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            try
            {
                // Manual: the reload ability, intent armed.
                SetState(pistol, EmptyNormal());
                next.IsOn = true;
                var row = new JObject { ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                rows["manual"] = row;
                foreach (object wait in ReloadByCommand(chemist, reload, row)) yield return wait;
                row["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                Expect((string)row["after"]["item"]["layerStatus"] == "Present" && (int)row["after"]["item"]["loadedRounds"] == 1 &&
                    (int)row["before"]["uses"] - (int)row["after"]["uses"] == 1 && (bool)row["after"]["intentArmed"] &&
                    (int)row["before"]["ammunition"]["blackPowder"] - (int)row["after"]["ammunition"]["blackPowder"] == 1 &&
                    (int)row["before"]["ammunition"]["leadBalls"] - (int)row["after"]["ammunition"]["leadBalls"] == 1,
                    "manual reload: the item, ammunition, use and intent did not move together exactly once");

                // Cancelled before it starts: nothing spent, the intent stays armed.
                SetState(pistol, EmptyNormal());
                next.IsOn = true;
                row = new JObject { ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                rows["cancelledBeforeCommit"] = row;
                foreach (object wait in ReloadByCommand(chemist, reload, row, true)) yield return wait;
                row["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                Expect(!(bool)row["started"] && Unchanged((JObject)row["before"], (JObject)row["after"]),
                    "cancelled reload: something was spent or the intent changed");

                // Automatic: the player's attack order on an empty pistol with the reload as auto-use.
                AutoUseReload(chemist);
                row = new JObject { ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                rows["automatic"] = row;
                long live = Counter(GunChemistRuntimeType, "LiveDischarges");
                UnitCommand order = UnitAttack.CreateAttackCommand(chemist, target);
                row["orderType"] = order == null ? null : order.GetType().Name;
                if (order != null)
                {
                    QueueNatural(19);
                    order.IgnoreCooldown(null);
                    chemist.Commands.Run(order);
                    float r0 = Time.realtimeSinceStartup;
                    yield return Until("the automatic reload and shot", () =>
                        (chemist.Commands.Raw.All(command => command == null || command.IsFinished) && Time.realtimeSinceStartup > r0 + 1f) ||
                        Time.realtimeSinceStartup > r0 + 12f, 90);
                    CancelNatural();
                }
                Game.Instance.IsPaused = false;
                yield return GameSeconds(1.0);
                row["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
                Expect((int)row["before"]["uses"] - (int)row["after"]["uses"] == 1 && (long)row["liveDischarges"] == 1 &&
                    (bool)row["after"]["intentArmed"], "automatic reload: the auto-use reload was not infused once and fired live");
                chemist.AutoUseAbility = null;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // An empty selected stack (Flare selected, none held): refused, no fallback to loose, intent kept.
                Game.Instance.IsPaused = true;
                int flares = Game.Instance.Player.Inventory.Count(flare);
                if (flares > 0) Game.Instance.Player.Inventory.Remove(flare, flares);
                SetState(pistol, EmptyNormal());
                useFlare.IsOn = true;
                next.IsOn = true;
                row = new JObject { ["selectedFlare"] = useFlare.IsOn, ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                rows["emptySelectedStack"] = row;
                row["result"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                row["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                Expect((int)row["after"]["item"]["loadedRounds"] == 0 && JToken.DeepEquals(row["before"]["ammunition"], row["after"]["ammunition"]) &&
                    (int)row["before"]["uses"] == (int)row["after"]["uses"] && (bool)row["after"]["intentArmed"],
                    "empty selected stack: the reload fell back to another supply, spent a use or dropped the intent");

                // An incompatible selected supply (Dragon's Breath into a pistol): refused, nothing spent, intent kept.
                useFlare.IsOn = false;
                Game.Instance.Player.Inventory.Add((BlueprintItem)Member(cartridges, "DragonsBreath"), 2);
                useDragon.IsOn = true;
                row = new JObject { ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                rows["incompatibleSupply"] = row;
                row["result"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                row["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                Expect((int)row["after"]["item"]["loadedRounds"] == 0 && JToken.DeepEquals(row["before"]["ammunition"], row["after"]["ammunition"]) &&
                    (int)row["before"]["uses"] == (int)row["after"]["uses"] && (bool)row["after"]["intentArmed"],
                    "incompatible supply: the reload loaded something, spent a use or dropped the intent");
                useDragon.IsOn = false;

                // A supply switched after loading: an infused Flare load stays Flare when Paper is selected afterwards.
                Game.Instance.Player.Inventory.Add(flare, 2);
                useFlare.IsOn = true;
                row = new JObject { ["load"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall")) };
                rows["switchAfterLoading"] = row;
                row["loaded"] = ItemProof(pistol);
                useFlare.IsOn = false;
                PaperMode(chemist, true);
                row["afterSwitch"] = ItemProof(pistol);
                PaperMode(chemist, false);
                Expect((string)row["loaded"]["layerStatus"] == "Present" &&
                    JToken.DeepEquals(row["loaded"]["loadedAmmunition"], row["afterSwitch"]["loadedAmmunition"]) &&
                    (string)row["afterSwitch"]["layerStatus"] == "Present",
                    "switch after loading: the loaded identity or the infusion changed when the supply changed");

                // Occupied hands: two pistols, the off hand empty; refused with nothing spent and the intent kept.
                next.IsOn = true;
                var offhand = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.HandsEquipmentSets[0].SecondaryHand.InsertItem(offhand);
                SetState(offhand, EmptyNormal());
                ActivatableAbility selector = SelectionToggle(chemist);
                if (selector != null) selector.IsOn = true;
                row = new JObject { ["before"] = ReloadSnapshot(chemist, offhand, next, ammo) };
                rows["occupiedHands"] = row;
                row["result"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                row["after"] = ReloadSnapshot(chemist, offhand, next, ammo);
                Expect((int)row["after"]["item"]["loadedRounds"] == 0 && JToken.DeepEquals(row["before"]["ammunition"], row["after"]["ammunition"]) &&
                    (int)row["before"]["uses"] == (int)row["after"]["uses"] && (bool)row["after"]["intentArmed"],
                    "occupied hands: the off-hand reload changed something, spent a use or dropped the intent");

                // The off-hand route: the main hand put away (a reload needs a free hand), Use Off-Hand Pistol on; the reload
                // ability infuses the off-hand pistol; the same main-hand item is put back.
                chemist.Body.HandsEquipmentSets[0].PrimaryHand.RemoveItem(false);
                row = new JObject { ["before"] = ReloadSnapshot(chemist, offhand, next, ammo), ["mainHandFree"] = !chemist.Body.PrimaryHand.HasItem };
                rows["offHandQuickDraw"] = row;
                foreach (object wait in ReloadByCommand(chemist, reload, row)) yield return wait;
                row["after"] = ReloadSnapshot(chemist, offhand, next, ammo);
                chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
                row["primaryAfter"] = ItemProof(pistol);
                Expect((int)row["after"]["item"]["loadedRounds"] == 1 && (string)row["after"]["item"]["layerStatus"] == "Present" &&
                    (int)row["before"]["uses"] - (int)row["after"]["uses"] == 1,
                    "off-hand reload: the off-hand pistol was not infused exactly once");
                if (selector != null) selector.IsOn = false;
                chemist.Body.HandsEquipmentSets[0].SecondaryHand.RemoveItem(false);

                // Multiclass Lightning Reload: Gun Chemist 8 + Gunslinger 1 with the Lightning Reload deed.
                Level2(chemist);
                object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
                chemist.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
                var lightningAbility = (BlueprintAbility)Member(lightning, "Ability");
                chemist.Descriptor.Resources.Restore(resource);
                SetState(pistol, EmptyNormal());
                useFlare.IsOn = false;
                next.IsOn = true;
                row = new JObject { ["gunslingerLevels"] = chemist.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>("class")),
                    ["before"] = ReloadSnapshot(chemist, pistol, next, ammo) };
                rows["lightningMulticlass"] = row;
                foreach (object wait in ReloadByCommand(chemist, lightningAbility, row)) yield return wait;
                row["after"] = ReloadSnapshot(chemist, pistol, next, ammo);
                Expect((int)row["after"]["item"]["loadedRounds"] == 1 && (string)row["after"]["item"]["layerStatus"] == "Present" &&
                    (int)row["before"]["uses"] - (int)row["after"]["uses"] == 1 && (bool)row["after"]["intentArmed"],
                    "Lightning Reload: the multiclass Lightning path did not infuse exactly once");
                // Two drawn early pistols take the dual UnitAttack route for a player attack.
                // Hold a real ordinary *manual* holster ticket here, without manufacturing a pending attack order.
                foreach (var wait in ManualHolster26(chemist, reload, ammo, rows)) yield return wait;
            }
            finally
            {
                ammo.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        private IEnumerable<object> ManualHolster26(UnitEntityData actor, BlueprintAbility reload,
            AmmunitionScope ammo, JObject rows)
        {
            actor.AutoUseAbility = null;
            actor.Commands.InterruptAll(true);
            actor.Descriptor.Stats.HitPoints.AddModifier(2000, (GameLogicComponent)null, ModifierDescriptor.None);
            var item = Equip(actor, Firearm("Pistol"));
            var off = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(off);
            actor.View.HandsEquipment.UpdateAll();
            SetRounds(off, true);
            HandlingFeats(actor);
            SelectionToggle(actor).IsOn = false;
            var foe = ThreateningFoe(actor, actor.Position + Vector3.forward * 1.3f, true);
            foreach (bool change in new[] { true, false })
            {
                var row = new JObject();
                rows[change ? "manualHeldChanged" : "manualHeldKept"] = row;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
                foreach (var w in Engage(actor, foe)) yield return w;
                yield return GameSeconds(0.25);
                Game.Instance.IsPaused = true;
                Toggle(actor).IsOn = true;
                SetState(item, EmptyNormal());
                PaperMode(actor, true);
                ammo.Exactly(3, 3, 3);
                row["actor"] = actor.UniqueId;
                row["foe"] = foe.UniqueId;
                row["engaged"] = actor.CombatState.EngagedBy.Contains(foe) &&
                    Kingmaker.Controllers.Combat.UnitEngagementExtension.IsEngage(foe, actor);
                row["available"] = foe.CombatState.AttackOfOpportunityCount;
                row["off"] = ItemProof(off);
                row["before"] = ReloadSnapshot(actor, item, Toggle(actor), ammo);
                var counter = new RollCounter { Attacker = foe, Target = actor };
                using (EventBus.Subscribe(counter))
                try
                {
                    var command = new UnitUseAbility(new AbilityData(actor.Descriptor.Abilities.GetAbility(reload)),
                        new TargetWrapper(actor)) { CreatedByPlayer = true };
                    row["price"] = command.Type.ToString();
                    var cast = Product(Factory19).GetMethod("Cast",Any).Invoke(null,new object[] { command.Spell });
                    var quote = Product("KingmakerGunslinger.Reloading.ReloadQueuedPlanBinding")
                        .GetMethod("BoundItem",Any).Invoke(null,new object[] { command.Spell });
                    row["selectorBound"] = ReferenceEquals(BoundTo(command.Spell), item);
                    row["bound"] = cast != null && ReferenceEquals(quote, item) && ReferenceEquals(Member(cast,"Item"),item) &&
                        ReferenceEquals(Member(cast,"Command"),command) && ReferenceEquals(Member(cast,"Spell"),command.Spell) &&
                        ReferenceEquals(Member(cast,"Actor"),actor.Descriptor);
                    row["dual"] = ReferenceEquals(item,actor.Body.PrimaryHand.MaybeWeapon) &&
                        ReferenceEquals(off,actor.Body.SecondaryHand.MaybeWeapon);
                    HoldDispatch(true);
                    actor.Commands.Run(command);
                    Game.Instance.IsPaused = false;
                    double start = Now();
                    yield return Until("ordinary holster ticket", () => HolsterPending() || Now() > start + 9, 20);
                    row["ticket"] = HolsterPending() && !LoadingPending() && PendingReservations() == 1;
                    row["atTicket"] = counter.Count;
                    row["ticketFrame"] = Time.frameCount;
                    if (change && (bool)row["ticket"]) PaperMode(actor, false);
                    HoldDispatch(false);
                    yield return Until("ordinary holster delivery", () => command.IsFinished &&
                        (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded) || Now() > start + 22, 42);
                    yield return GameSeconds(1.5);
                    Game.Instance.IsPaused = true;
                    row["terminal"] = command.Result.ToString();
                    row["settled"] = command.IsFinished && PendingReservations() == 0 &&
                        (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded);
                    row["rolls"] = counter.Count;
                    row["committed"] = cast!=null && (bool)Member(cast,"Committed");
                    row["occasion"] = cast==null ? null : Member(cast,"Classification").ToString();
                    row["offAfter"] = ItemProof(off);
                    row["after"] = ReloadSnapshot(actor, item, Toggle(actor), ammo);
                    row["same"] = ReferenceEquals(item,actor.Body.PrimaryHand.MaybeWeapon) &&
                        ReferenceEquals(off,actor.Body.SecondaryHand.MaybeWeapon) &&
                        SamePreviewItem((JObject)row["off"],(JObject)row["offAfter"]);
                    Expect(ManualHeld26(row, change),
                        "ordinary holster, supply " + (change ? "changed" : "kept"));
                }
                finally { HoldDispatch(false); }
            }
        }

        internal static bool ManualHeld26(JObject row, bool change)
        {
            var b = row?["before"];
            var a = row?["after"];
            if (a==null || b==null || (int?)b["item"]?["loadedRounds"]!=0 ||
                (int?)b["ammunition"]?["paperCartridges"]!=3 || (int?)b["ammunition"]?["blackPowder"]!=3 ||
                (int?)b["ammunition"]?["leadBalls"]!=3 || (bool?)b["intentArmed"]!=true ||
                (int?)b["item"]?["instanceHash"]==null || (int?)b["item"]["instanceHash"]!=(int?)a["item"]?["instanceHash"])
                return false;
            bool payload = change
                ? JToken.DeepEquals(b["ammunition"],a["ammunition"]) && SamePreviewItem(b["item"] as JObject,a["item"] as JObject)
                : (int?)a["ammunition"]?["paperCartridges"]==2 && (int?)a["ammunition"]?["blackPowder"]==3 &&
                    (int?)a["ammunition"]?["leadBalls"]==3 && (int?)a["item"]["loadedRounds"]==1 &&
                    (string)a["item"]["loadedAmmunition"]=="kmg.ammunition.paper-cartridge" &&
                    (string)a["item"]["layerStatus"]=="Present";
            return (bool?)row["dual"]==true && (bool?)row["same"]==true && (bool?)row["bound"]==true &&
                (bool?)row["ticket"]==true && (bool?)row["engaged"]==true && (int?)row["available"]>=2 &&
                (int?)row["atTicket"]==0 && (bool?)row["settled"]==true && (int?)row["rolls"]==(change ? 1 : 2) &&
                (bool?)row["committed"]==!change && (string)row["occasion"]==(change ? "Cancelled" : "Manual") &&
                (bool?)a["intentArmed"]==true && (int?)b["uses"]-(int?)a["uses"]==(change ? 0 : 1) && payload;
        }

        /// <summary>Gunslinger 1 on top of the existing class, through the native level-up controller.</summary>
        private void Level2(UnitEntityData unit)
        {
            var row = new JObject();
            LevelWith(unit, Blueprint<BlueprintCharacterClass>("class"), 1, new Pick[0], row, true);
        }
    }
}
