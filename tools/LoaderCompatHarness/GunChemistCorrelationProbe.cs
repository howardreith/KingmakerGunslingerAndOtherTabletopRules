using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerable<object> AreaBar26(UnitEntityData unit, JObject row, bool place)
        {
            Game.Instance.IsPaused = true;
            var sample = new JObject();
            row[place ? "barBefore" : "barAfter"] = sample;
            BarSlots24(unit,0,place,sample);
            SelectAsPlayer(unit);
            var rig = UnityEngine.Object.FindObjectOfType<Kingmaker.View.CameraRig>();
            if (rig!=null) rig.ScrollToImmediately(unit.Position);
            foreach(var w in Frames(40)) yield return w;
            sample["selected"]=Kingmaker.UI.Selection.SelectionManager.Instance.GetSingleSelectedUnit()==unit;
            Expect((bool)sample["selected"],"recipe bar selection");
            foreach(var w in CaptureGc((JArray)row["photos"],place?"craft-mansion":"craft-oleg")) yield return w;
        }

        private IEnumerator<object> GunChemistAreaCarry()
        {
            var game = Game.Instance;
            var origin = game.CurrentlyLoadedArea;
            var destination = ResourcesLibrary.TryGetBlueprint<Kingmaker.Globalmap.Blueprints.BlueprintLocation>(
                "758559f44d15fc844bf30a10a83154d5")?.AreaEntrance;
            if (origin == null || destination?.Area == null || origin == destination.Area ||
                game.CurrentMode != Kingmaker.GameModes.GameModeType.Default && game.CurrentMode != Kingmaker.GameModes.GameModeType.Pause)
            { findings.Add("The isolated origin and distinct Oleg entry were unavailable"); yield break; }
            game.IsPaused = true;
            var actor = BoundaryChemist(out var pistol, out var resource, out var next, true);
            var plain = new ItemEntityWeapon(Firearm("Pistol"));
            var row = new JObject { ["origin"] = origin.AssetGuid, ["destination"] = destination.Area.AssetGuid,
                ["entry"] = destination.AssetGuid, ["actor"] = actor.UniqueId };
            Record["areaCarry"] = row;
            var craft = Crafting();
            SetMoney(100);
            if (game.Player.Inventory.Count(craft.Kit) == 0) game.Player.Inventory.Add(craft.Kit, 1);
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(8, 8, 8);
                row["photos"] = new JArray();
                foreach (var w in AreaBar26(actor, row, true)) yield return w;
                var made = new JObject();
                row["craft"] = made;
                foreach (object step in CraftByCommand(actor, craft.CraftFlare, made)) yield return step;
                if (!actor.Descriptor.HasFact(craft.Marker)) { findings.Add("The source craft did not spend the allowance"); yield break; }
                actor.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(plain);
                SwitchSet(actor, 1);
                PrepareLoad(actor, plain, resource, next, false);
                SwitchSet(actor, 0);
                PaperMode(actor, false);
                Activatable(actor, (Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)Member(Cartridges(), "UseFlare")).IsOn = true;
                PrepareLoad(actor, pistol, resource, next, true);
                game.IsPaused = false;
                yield return GameSeconds(2);
                game.IsPaused = true;
                // A separate uninfused cone discharge immediately before
                // the actual transition. Carry the two original items unchanged.
                var carryLight=new JObject();
                row["areaEffect"]=carryLight;
                var cone=new ItemEntityWeapon(Firearm("Blunderbuss"));
                actor.Body.HandsEquipmentSets[2].PrimaryHand.InsertItem(cone);
                SwitchSet(actor,2);
                var dragon=Activatable(actor,(Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)
                    Member(Cartridges(),"UseDragonsBreath"));
                game.Player.Inventory.Add((BlueprintItem)Member(Cartridges(),"DragonsBreath"),1);
                next.IsOn=false;
                dragon.IsOn=true;
                SetState(cone,EmptyNormal());
                carryLight["load"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                carryLight["before"]=ItemProof(cone);
                int fans=Convert.ToInt32(ProductStatic(CueType,"Fans"));
                UnityEngine.Random.InitState(SeedD6Pair(3,5));
                Product(ResolutionRuntimeType).GetMethod("Execute",Any).Invoke(null,new object[]{actor,
                    actor.Position+actor.OrientationDirection*4f});
                carryLight["after"]=ItemProof(cone);
                carryLight["fans"]=Convert.ToInt32(ProductStatic(CueType,"Fans"))-fans;
                carryLight["activeAtLeave"]=Convert.ToInt32(ProductStatic(CueType,"Active"));
                carryLight["outcome"]=(string)ProductStatic(ResolutionRuntimeType,"LastResolution");
                dragon.IsOn=false;
                SwitchSet(actor,0);
                row["before"] = ItemProof(pistol);
                row["otherBefore"] = ItemProof(plain);
                row["usesBefore"] = Uses(actor);
                row["moneyBefore"] = game.Player.Money;
                row["timeBefore"] = Now();
                Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IPartyLeaveAreaHandler>(h =>
                    h.HandlePartyLeaveArea(origin, destination));
                game.LoadArea(destination, Kingmaker.EntitySystem.Persistence.AutoSaveMode.None);
                yield return Until("Oleg's area to finish loading", () => !LoadingProcess.Instance.IsLoadingInProcess &&
                    game.CurrentlyLoadedArea == destination.Area, 150);
                for (int frame = 0; frame < 10; frame++) yield return null;
                row["mode"] = game.CurrentMode.ToString();
                row["area"] = game.CurrentlyLoadedArea?.AssetGuid;
                carryLight["activeAtEntry"]=Convert.ToInt32(ProductStatic(CueType,"Active"));
                Expect((int)carryLight["before"]["loadedRounds"]==1 && (int)carryLight["after"]["loadedRounds"]==0 &&
                    (int)carryLight["fans"]==1 && (int)carryLight["activeAtLeave"]==1 &&
                    (int)carryLight["activeAtEntry"]==0,"fan cleanup on actual area transition");
                if (game.CurrentMode != Kingmaker.GameModes.GameModeType.Default && game.CurrentMode != Kingmaker.GameModes.GameModeType.Pause ||
                    Kingmaker.UI.DialogMessageBox.Instance.IsShown) { findings.Add("Unexpected destination UI: " + game.CurrentMode); yield break; }
                var holder = game.Player.Party.FirstOrDefault(u => u.UniqueId == actor.UniqueId);
                if (holder == null) { findings.Add("The companion did not arrive with the party"); yield break; }
                var first = holder.Body.HandsEquipmentSets[0].PrimaryHand.MaybeItem as ItemEntityWeapon;
                var second = holder.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem as ItemEntityWeapon;
                row["after"] = ItemProof(first);
                row["otherAfter"] = ItemProof(second);
                row["usesAfter"] = Uses(holder);
                row["moneyAfter"] = game.Player.Money;
                row["marker"] = holder.Descriptor.HasFact(craft.Marker);
                row["timeAfter"] = Now();
                Expect((string)row["area"] == destination.Area.AssetGuid && ReferenceEquals(first, pistol) &&
                    ReferenceEquals(second, plain) && (int)row["after"]["loadedRounds"] == 1 &&
                    (string)row["after"]["record"] == (string)row["before"]["record"] &&
                    (string)row["after"]["layerStatus"] == "Present" &&
                    (long)row["after"]["remainingSeconds"] <= (long)row["before"]["remainingSeconds"] &&
                    (int)row["otherAfter"]["loadedRounds"] == 1 && (string)row["otherAfter"]["layerStatus"] == "Absent" &&
                    (int)row["usesAfter"] == (int)row["usesBefore"] && (long)row["moneyBefore"] == (long)row["moneyAfter"] &&
                    (bool)row["marker"], "area carry changed item ownership, lifetime, wallet, allowance or resource");

                foreach (var w in AreaBar26(holder, row, false)) yield return w;

                // Only use existing vendor parts on actual area actors. Story and dialog publication remain native.
                var actors = new JArray();
                row["areaMerchants"] = actors;
                var owners = new HashSet<string> { "5db389e0409ef534d81358555e6ab99d", "67db4b8bacc69e643880f0a4ed6dff6f",
                    "4f5acdb403f6ef642959f6bedc051ac7", "57f84fdde3cc2994284fb3acc4a3cb97" };
                foreach (var merchant in game.State.Units.Where(u => u != null && owners.Contains(u.Blueprint.AssetGuid)))
                {
                    var part = merchant.Get<Kingmaker.UnitLogic.Parts.UnitPartVendor>();
                    var stock = new JObject { ["blueprint"] = merchant.Blueprint.name, ["guid"] = merchant.Blueprint.AssetGuid,
                        ["unit"] = merchant.UniqueId, ["present"] = merchant.IsInGame, ["hasVendorPart"] = part != null };
                    actors.Add(stock);
                    if (!merchant.IsInGame || part == null) continue;
                    var items = part.Inventory;
                    stock["stockedRows"] = items.Items.Count;
                    stock["flare"] = items.Count(craft.Flare);
                    stock["dragon"] = items.Count(craft.Dragon);
                    stock["paper"] = items.Count(craft.Paper);
                    stock["powder"] = items.Count(Ammo("BlackPowder"));
                    stock["balls"] = items.Count(Ammo("LeadBall"));
                    Expect(items.Count(craft.Flare) == 0 && items.Count(craft.Dragon) == 0,
                        "The actual area merchant offered special stock: " + merchant.Blueprint.name);
                }
            }
        }

        private RuleAttackWithWeapon CorrelationRoll(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon item, int natural)
        {
            QueueNatural(natural);
            try { return Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, item, 0)); }
            finally { CancelNatural(); }
        }

        private IEnumerator<object> GunChemistCorrelation()
        {
            Game.Instance.IsPaused = true;
            var actor = CartridgeChemist(18, out var pistol, out var scatter);
            var second = CartridgeChemist(14, out var otherPistol, out var unused);
            var resource = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
            var flare = Cartridges();
            var rows = new JObject();
            Record["correlation"] = rows;
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(20, 20, 0);
                Game.Instance.Player.Inventory.Add((BlueprintItem)Member(flare, "Flare"), 4);
                Vector3 ahead = actor.Position + actor.OrientationDirection * 7f;
                var direct = Dummy(actor, ahead);
                var ordinary = Dummy(second, ahead + new Vector3(2f, 0f, 1f));
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                Game.Instance.IsPaused = true;
                PrepareLoad(actor, pistol, resource, Toggle(actor), true);
                PrepareLoad(second, otherPistol, resource, Toggle(second), false);
                long delivered = Counter(GunChemistRuntimeType, "Deliveries");
                int damageStart = observer.Damage.Count;
                var pair = new JObject { ["infused"] = ItemProof(pistol), ["ordinary"] = ItemProof(otherPistol),
                    ["actorA"] = actor.UniqueId, ["actorB"] = second.UniqueId, ["targetA"] = direct.UniqueId,
                    ["targetB"] = ordinary.UniqueId, ["rollFrame"] = Time.frameCount };
                rows["overlap"] = pair;
                var a = CorrelationRoll(actor, direct, pistol, 19);
                var b = CorrelationRoll(second, ordinary, otherPistol, 19);
                pair["bothInFlight"] = a.Projectile != null && b.Projectile != null && !a.Projectile.IsHit &&
                    !b.Projectile.IsHit && !ReferenceEquals(a.Projectile, b.Projectile);
                pair["deliveriesWhileInFlight"] = Counter(GunChemistRuntimeType, "Deliveries") - delivered;
                pair["rolls"] = new JArray((int)a.AttackRoll.Roll, (int)b.AttackRoll.Roll);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(1.5);
                var hits = observer.Damage.Skip(damageStart).OfType<JObject>().Where(r => (bool?)r["fromShooter"] == true &&
                    (string)r["kind"] == "hitPoints").ToArray();
                pair["events"] = new JArray(hits);
                pair["deliveries"] = Counter(GunChemistRuntimeType, "Deliveries") - delivered;
                pair["afterA"] = ItemProof(pistol);
                pair["afterB"] = ItemProof(otherPistol);
                Expect((bool)pair["bothInFlight"] && (long)pair["deliveriesWhileInFlight"] == 0 &&
                    (long)pair["deliveries"] == 1 && hits.Count(r => (string)r["target"] == direct.Blueprint.name &&
                    !(bool)r["hasAttackRoll"] && (int)r["applied"] > 0) == 1 &&
                    hits.Count(r => (string)r["target"] == ordinary.Blueprint.name && !(bool)r["hasAttackRoll"]) == 0 &&
                    hits.Any(r => (string)r["target"] == ordinary.Blueprint.name && (bool)r["hasAttackRoll"] && (int)r["applied"] > 0) &&
                    (int)pair["afterA"]["loadedRounds"] == 0 && (int)pair["afterB"]["loadedRounds"] == 0,
                    "overlapping projectile rolls lost exact-item or exact-recipient attribution");

                yield return GameSeconds(6.5);
                Game.Instance.IsPaused = true;
                PrepareLoad(actor, pistol, resource, Toggle(actor), true);
                var near = Dummy(actor, actor.Position + actor.OrientationDirection * 0.8f);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                Game.Instance.IsPaused = true;
                int previous = observer.Shots.Count;
                int uses = actor.Descriptor.Resources.GetResourceAmount(resource);
                var reaction = new JObject { ["before"] = ItemProof(pistol),
                    ["pistolThreat"] = actor.GetThreatHand()?.MaybeWeapon?.Blueprint.name,
                    ["actorCanAct"] = actor.Descriptor.State.CanAct };
                rows["reaction"] = reaction;
                actor.CombatState.AttackOfOpportunityCount = 1;
                reaction["pistolAloneAccepted"] = actor.CombatState.AttackOfOpportunity(near);
                var dagger = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().First(w => w.name == "StandardDagger");
                actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(dagger));
                reaction["meleeThreat"] = actor.GetThreatHand()?.MaybeWeapon?.Blueprint.name;
                actor.CombatState.AttackOfOpportunityCount = 1;
                reaction["meleeAccepted"] = actor.CombatState.AttackOfOpportunity(near);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(2.0);
                var reactions = observer.Shots.Skip(previous).Select(s => s.Key).Where(r => r.Initiator == actor &&
                    r.RuleAttackWithWeapon != null && r.RuleAttackWithWeapon.IsAttackOfOpportunity).ToArray();
                reaction["weapons"] = new JArray(reactions.Select(r => r.Weapon.Blueprint.name));
                reaction["after"] = ItemProof(pistol);
                reaction["usesSpent"] = uses - actor.Descriptor.Resources.GetResourceAmount(resource);
                Expect(!(bool)reaction["pistolAloneAccepted"] && (bool)reaction["meleeAccepted"] &&
                    reactions.Any(r => r.Weapon.Blueprint == dagger) && !reactions.Any(r => ReferenceEquals(r.Weapon, pistol)) &&
                    (int)reaction["usesSpent"] == 0 && (string)reaction["after"]["layerStatus"] == "Present" &&
                    (int)reaction["after"]["loadedRounds"] == 1, "legal melee reaction or retained infused main-hand load missing");

                SwitchSet(actor, 1);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(2);
                var selector = Activatable(actor, (Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)Member(flare, "UseFlare"));
                foreach (int natural in new[] { 3, 4 })
                {
                    Game.Instance.IsPaused = true;
                    selector.IsOn = true;
                    PrepareLoad(actor, scatter, resource, Toggle(actor), false);
                    var row = new JObject { ["before"] = ItemProof(scatter) };
                    rows["flareBlunderbuss" + natural] = row;
                    var attack = CorrelationRoll(actor, ordinary, scatter, natural);
                    row["natural"] = (int)attack.AttackRoll.Roll;
                    row["after"] = ItemProof(scatter);
                    Expect((int)row["natural"] == natural && (int)row["before"]["loadedRounds"] == 1 &&
                        (int)row["after"]["loadedRounds"] == 0 && (string)row["after"]["condition"] ==
                        (natural == 3 ? "Broken" : "Normal"), "Flare blunderbuss threshold should include 3 and exclude 4");
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(1);
                }
            }
        }
    }
}
