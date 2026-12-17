using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Blueprints.Facts;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Review F17 (effort 4): an item restriction denies its own pistol only. A level-8 Gun Chemist party companion holds
    /// two Normal pistols. Each case loads them (infused through Infuse Next Reload and the product's own reload, or
    /// ordinary), makes a real preceding infused discharge from one of them through the native attack rule with that exact
    /// item (so the wielder's one live infused discharge this round is used), reloads that pistol to its case state, turns
    /// Use Off-Hand Pistol on, and issues the player's order: native ClickUnitHandler.OnClick on a hostile.
    /// Cases: live primary + ordinary secondary; exchanged (ordinary primary + live secondary); both live; both ordinary;
    /// a primary whose infusion expired (game time advanced past its duration); and a companion without firing authority.
    /// Every attack roll is a forced natural 19. The restricted item must keep its round, layer and remaining duration; no
    /// use is spent by the order; no second live discharge happens.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ItemRestrictionFixture =
            "a level-8 Gun Chemist party companion (Int 18, Dex 18, attack bonus +100), two Normal pistols, 20 powder and 20 " +
            "balls; a disposable hostile 5 m away (cannot move, +5000 hp); the preceding infused discharge is the native attack " +
            "rule (RuleAttackWithWeapon) with a third pistol held after preparing both test items (the other hand's " +
            "pistol is put away for each load: a reload needs a free hand); the order is ClickUnitHandler.OnClick on the hostile " +
            "with the companion selected";

        private IEnumerator<object> GunChemistItemRestriction(string route = "desktop")
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            if (set == null) throw new InvalidOperationException("the Gun Chemist did not start");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            UnitEntityData chemist = StarterCompanion(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Units.Add(chemist);
            observer.Shooters.Add(chemist);
            var ammunition = new AmmunitionScope();
            ammunition.Exactly(20, 20, 0);
            var p1 = new ItemEntityWeapon(Firearm("Pistol"));
            var p2 = new ItemEntityWeapon(Firearm("Pistol"));
            var p3 = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(p1);
            chemist.Body.HandsEquipmentSets[0].SecondaryHand.InsertItem(p2);
            SwitchSet(chemist, 0);
            ActivatableAbility next = Toggle(chemist);
            ActivatableAbility selector = SelectionToggle(chemist);
            UnitEntityData target = SpawnHostile(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            Record["setup"] = new JObject
            {
                ["fixture"] = ItemRestrictionFixture,
                ["mayFire"] = MayFire(chemist),
                ["partyMember"] = Game.Instance.Player.PartyCharacters.Any(unit => unit.Value == chemist),
                ["selector"] = selector != null,
                ["infuseNextReload"] = next != null,
                ["distinctItems"] = !ReferenceEquals(p1, p2) && !ReferenceEquals(p2, p3),
                ["sameBlueprint"] = ReferenceEquals(p1.Blueprint, p2.Blueprint)
            };
            Expect(MayFire(chemist) && selector != null && next != null, "the Gun Chemist companion cannot fire or lacks a toggle");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            var rows = new JObject();
            Record["itemRestriction"] = rows;
            Record["inputRoute"] = route;
            bool desktop = route == "desktop";
            try
            {
                if (route == "single")
                {
                    Game.Instance.IsPaused = true;
                    chemist.Body.SecondaryHand.RemoveItem(false);
                    Record["setup"]["fixture"] = "one held Normal pistol, no secondary or limbs, last loose supply spent by a real rule before each interval";
                    foreach (bool automatic in new[] { false, true })
                    {
                        foreach (var wait in SingleBrain(chemist, target, p1, next, ammunition, rows, automatic))
                            yield return wait;
                        if (automatic) break;
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                        Game.Instance.IsPaused = true;
                    }
                    yield break;
                }
                if (route == "blocked")
                {
                    foreach (bool livePrimary in new[] { true, false })
                    {
                        foreach (var wait in BlockedBrain(chemist, target, p1, p2, next, selector, resource,
                            ammunition, rows, livePrimary)) yield return wait;
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                    }
                    yield break;
                }
                foreach (string name in desktop ? new[] { "primaryLive", "exchanged", "bothLive", "bothOrdinary", "expiredPrimary" } : new[] { "primaryLive", "exchanged" })
                {
                    foreach (object wait in RestrictionCase(chemist, target, p1, p2, p3, next, selector, resource, name, rows, route))
                        yield return wait;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                }
                if (desktop) foreach (object wait in NoAuthorityCase(target, rows)) yield return wait;
            }
            finally
            {
                chemist.IsBrainActive = false;
                ammunition.Dispose();
                Game.Instance.IsPaused = true;
            }

            JObject primaryLive = (JObject)rows["primaryLive"], exchanged = (JObject)rows["exchanged"];
            JObject bothLive = (JObject)rows["bothLive"], bothOrdinary = (JObject)rows["bothOrdinary"];
            JObject expired = (JObject)rows["expiredPrimary"], authority = (JObject)rows["noFiringAuthority"];
            foreach (JObject row in new[] { primaryLive, exchanged, bothLive, bothOrdinary, expired }.Where(value => value != null))
                Expect((long)row["preceding"]["liveDischarges"] == 1 && (bool)row["allowanceUsedAtOrder"],
                    (string)row["case"] + ": the preceding infused discharge was not live or the allowance was not used at the order");
            Expect((bool)primaryLive["orderAccepted"] && (int)primaryLive["rollsSecondary"] >= 1 && (int)primaryLive["rollsPrimary"] == 0 &&
                (long)primaryLive["liveDischarges"] == 0 && (long)primaryLive["chemistWithheld"] == 0 && (int)primaryLive["usesSpent"] == 0 &&
                Kept(primaryLive, "p1"), "live primary: the ordinary off-hand attack was not made, or the live primary fired, was debited or lost its load");
            Expect((bool)exchanged["orderAccepted"] && (int)exchanged["rollsPrimary"] >= 1 && (int)exchanged["rollsSecondary"] == 0 &&
                (long)exchanged["liveDischarges"] == 0 && (long)exchanged["chemistWithheld"] == 0 && (int)exchanged["usesSpent"] == 0 &&
                Kept(exchanged, "p2"), "exchanged: the ordinary main-hand attack was not made, or the live secondary fired, was debited or lost its load");
            if (!desktop) yield break;
            Expect((int)bothLive["rollsPrimary"] + (int)bothLive["rollsSecondary"] == 0 && (long)bothLive["refusals"] >= 1 &&
                (long)bothLive["liveDischarges"] == 0 && (int)bothLive["usesSpent"] == 0 && Kept(bothLive, "p1") && Kept(bothLive, "p2"),
                "both live: the order was not refused whole, or a load was spent or lost");
            Expect((bool)bothOrdinary["orderAccepted"] && (int)bothOrdinary["rollsPrimary"] + (int)bothOrdinary["rollsSecondary"] >= 1 &&
                (long)bothOrdinary["liveDischarges"] == 0 && (long)bothOrdinary["refusals"] == 0,
                "both ordinary: the order did not fire ordinarily");
            // The engine's item-enchantment controller removes an expired layer on its next tick, so the layer is judged at
            // the order (p1Before), not in the frame of the time advance.
            Expect((string)expired["p1Before"]["layerStatus"] != "Present" && (int)expired["p1Before"]["loadedRounds"] == 1 &&
                (bool)expired["orderAccepted"] && (int)expired["rollsPrimary"] >= 1 &&
                (long)expired["liveDischarges"] == 0 && (long)expired["chemistWithheld"] == 0,
                "expired primary: the expired layer still restricted the pistol, or it fired live");
            Expect(!(bool)authority["mayFire"] && (int)authority["rolls"] == 0 && (long)authority["refusals"] >= 1 &&
                (int)authority["p1After"]["loadedRounds"] == 1 && (int)authority["p2After"]["loadedRounds"] == 1,
                "no firing authority: a pistol fired or the order was not refused");
        }

        private static bool Kept(JObject row, string item)
        {
            JObject before = (JObject)row[item + "Before"], after = (JObject)row[item + "After"];
            return (int)after["loadedRounds"] == 1 && (string)after["layerStatus"] == "Present" &&
                (string)after["record"] == (string)before["record"] && (int)after["instanceHash"] == (int)before["instanceHash"] &&
                (long)after["remainingSeconds"] <= (long)before["remainingSeconds"];
        }

        private static void SwitchSet(UnitEntityData unit, int index)
        {
            unit.Body.CurrentHandEquipmentSetIndex = index;
            unit.View.HandsEquipment.UpdateAll();
            unit.View.HandsEquipment.ForceSwitch(true);
        }

        /// <summary>
        /// One pistol of the current set loaded through the product's reload. Reloading needs a free hand (the product refuses
        /// with both hands occupied), so the fixture puts the other hand's pistol away for the load and puts the same item
        /// back afterwards; the selector names the hand.
        /// </summary>
        private static JObject LoadHand(UnitEntityData chemist, ActivatableAbility next, ActivatableAbility selector, bool offHand,
            bool infused)
        {
            Kingmaker.Items.HandsEquipmentSet hands = chemist.Body.HandsEquipmentSets[chemist.Body.CurrentHandEquipmentSetIndex];
            Kingmaker.Items.Slots.HandSlot other = offHand ? hands.PrimaryHand : hands.SecondaryHand;
            ItemEntityWeapon away = other.MaybeWeapon;
            if (away != null) other.RemoveItem(false);
            selector.IsOn = offHand;
            next.IsOn = infused;
            JObject result;
            try { result = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall")); }
            finally
            {
                next.IsOn = false;
                if (away != null) other.InsertItem(away);
            }
            result["otherHandPutAway"] = away != null;
            result["otherHandRestored"] = away == null || ReferenceEquals(other.MaybeWeapon, away);
            return result;
        }

        private static bool PreparationSpent(UnitEntityData actor) =>
            (bool)Product(GunChemistRuntimeType).GetMethod("Purchased",Any).Invoke(null,new object[]{actor.Descriptor});

        // Only the native clock advances. Do not touch the marker, purchase deadline or item lifetime.
        private IEnumerable<object> EligiblePreparation(UnitEntityData actor,JObject row,string key,bool tickNormally=false)
        {
            bool paused=Game.Instance.IsPaused;
            var start=Game.Instance.TimeController.GameTime;
            bool bought=PreparationSpent(actor), fired=UsedAllowance(actor);
            var proof=new JObject { ["bought"]=bought, ["fired"]=fired, ["startTicks"]=start.Ticks };
            row[key]=proof;
            // Use the game's elapsed-time API for paused setup. A discharge buff
            // also requires the normal update loop to retire it.
            if(bought && !fired && paused && !tickNormally)
            {
                Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(6.25));
                proof["advancedWhilePaused"]=true;
            }
            else if(bought || fired)
            {
                try
                {
                    Game.Instance.IsPaused=false;
                    yield return GameSeconds(6.25);
                }
                finally { Game.Instance.IsPaused=paused; }
            }
            proof["endTicks"]=Game.Instance.TimeController.GameTime.Ticks;
            proof["eligible"]=!PreparationSpent(actor) && !UsedAllowance(actor);
            Expect((bool)proof["eligible"],key+" preparation allowance did not reopen");
        }

        private static bool LivePreparation(JToken proof) =>
            (int?)proof["loadedRounds"]==1 && (string)proof["layerStatus"]=="Present" &&
            !string.IsNullOrEmpty((string)proof["record"]) && (long?)proof["deadlineTicks"]>(long?)proof["observedTicks"];

        private static bool UsedAllowance(UnitEntityData unit)
        {
            return (bool)Product(GunChemistRuntimeType).GetMethod("UsedAllowance", Any).Invoke(null, new object[] { unit });
        }

        private IEnumerable<object> RestrictionCase(UnitEntityData chemist, UnitEntityData target, ItemEntityWeapon p1,
            ItemEntityWeapon p2, ItemEntityWeapon p3, ActivatableAbility next, ActivatableAbility selector,
            BlueprintAbilityResource resource, string name, JObject rows, string route)
        {
            var row = new JObject { ["case"] = name };
            rows[name] = row;
            Game.Instance.IsPaused = true;
            chemist.Descriptor.Resources.Restore(resource);
            SetState(p1, EmptyNormal());
            SetState(p2, EmptyNormal());
            // Prepare both test hands before firing. A third exact held pistol pays
            // for and spends the discharge without changing either tested layer.
            selector=SelectionToggle(chemist);
            bool finalP1Live=name=="primaryLive" || name=="bothLive";
            bool finalP2Live=name=="exchanged" || name=="bothLive";
            var donor=p3;
            int initial=Uses(chemist);
            row["usesBeforeSetup"]=initial;
            foreach(var w in EligiblePreparation(chemist,row,"primaryWindow"))yield return w;
            row["loadP1"]=LoadHand(chemist,next,selector,false,finalP1Live || name=="expiredPrimary");
            row["preparedP1"]=ItemProof(p1);
            if (name == "expiredPrimary")
            {
                long remaining = (long)ItemProof(p1)["remainingSeconds"];
                Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(remaining + 30));
                row["advancedSeconds"] = remaining + 30;
                // The engine's item-enchantment controller removes the expired layer on its own tick.
                Game.Instance.IsPaused = false;
                for (int frame = 0; frame < 10; frame++) yield return null;
                Game.Instance.IsPaused = true;
                row["p1LayerAfterAdvance"] = ItemProof(p1)["layerStatus"];
            }
            foreach(var w in EligiblePreparation(chemist,row,"secondaryWindow"))yield return w;
            row["loadP2"]=LoadHand(chemist,next,SelectionToggle(chemist),true,finalP2Live);
            row["preparedP2"]=ItemProof(p2);
            foreach(var w in EligiblePreparation(chemist,row,"donorWindow"))yield return w;
            var slot=chemist.Body.PrimaryHand;
            slot.RemoveItem(false);
            slot.InsertItem(donor);
            SetState(donor,EmptyNormal());
            row["donorLoad"]=LoadHand(chemist,next,SelectionToggle(chemist),false,true);
            row["donor"]=ItemProof(donor);
            row["usesAfterSetup"]=Uses(chemist);
            Expect(Uses(chemist)==initial-1-(finalP1Live || name=="expiredPrimary"?1:0)-(finalP2Live?1:0) &&
                LivePreparation(row["donor"]) && ReferenceEquals(slot.MaybeWeapon,donor),name+" donor cost or identity");
            long live0 = Counter(GunChemistRuntimeType, "LiveDischarges");
            QueueNatural(19);
            var preceding = new RuleAttackWithWeapon(chemist, target, donor, 0);
            Kingmaker.RuleSystem.Rulebook.Trigger(preceding);
            CancelNatural();
            row["preceding"] = new JObject
            {
                ["route"] = "native RuleAttackWithWeapon with the donor item",
                ["attackRoll"] = preceding.AttackRoll == null ? null : preceding.AttackRoll.Result.ToString(),
                ["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live0,
                ["donorAfter"] = ItemProof(donor)
            };
            slot.RemoveItem(false);
            slot.InsertItem(p1);
            selector=SelectionToggle(chemist);
            bool LiveMatch(JToken original,ItemEntityWeapon item)
            {
                var current=ItemProof(item);
                return LivePreparation(current) && (long?)current["deadlineTicks"]==(long?)original["deadlineTicks"] &&
                    (string)current["record"]==(string)original["record"] && (int?)original["instanceHash"]==Id19(item);
            }
            Expect(Hands22(chemist,p1,p2) && (!finalP1Live || LiveMatch(row["preparedP1"],p1)) &&
                (!finalP2Live || LiveMatch(row["preparedP2"],p2)),name+" protected hands before order");
            row["p1Loaded"] = ItemProof(p1);
            row["p2Loaded"] = ItemProof(p2);

            // The player's order, Use Off-Hand Pistol on.
            selector.IsOn = true;
            row["selectorOffHand"] = PrefersOffHand(chemist);
            row["allowanceUsedAtOrder"] = UsedAllowance(chemist);
            row["p1Before"] = ItemProof(p1);
            row["p2Before"] = ItemProof(p2);
            long live = Counter(GunChemistRuntimeType, "LiveDischarges");
            long chemistWithheld = Counter(GunChemistRuntimeType, "WithheldShots");
            long shotWithheld = Counter("KingmakerGunslinger.Firing.FirearmShotWithholding", "WithheldShots");
            long filtered = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "FilteredAttacks");
            long refusals = Counter("KingmakerGunslinger.Firing.FirearmUseEligibility", "Denied");
            int uses = Uses(chemist);
            int shots = observer.Shots.Count;
            chemist.CombatState.Cooldown.StandardAction = 0f;
            chemist.CombatState.Cooldown.MoveAction = 0f;
            Game.Instance.UI.SelectionManager.SelectUnit(chemist.View, true, false, false);
            if (route == "controller")
            {
                // The installed OnInteract returns immediately outside Default mode. Let the pause lift,
                // then sample both units and dispatch the input in the same out-of-combat frame.
                Game.Instance.IsPaused = false;
                yield return null;
                yield return null;
                chemist.Commands.InterruptAll(true);
                chemist.CombatState.LeaveCombat();
                target.CombatState.LeaveCombat();
                chemist.CombatState.Cooldown.StandardAction = 0f;
                chemist.CombatState.Cooldown.MoveAction = 0f;
                row["atInput"] = new JObject { ["gameMode"] = Game.Instance.CurrentMode.ToString(),
                    ["cutsceneLock"] = Game.Instance.CutsceneLock, ["actorInCombat"] = chemist.IsInCombat,
                    ["targetInCombat"] = target.IsInCombat, ["enemy"] = target.IsPlayersEnemy };
                Expect(Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Default && !Game.Instance.CutsceneLock &&
                    !chemist.IsInCombat && !target.IsInCombat && target.IsPlayersEnemy, "controller interaction did not reach its native input conditions");
                row["allowanceUsedAtOrder"] = UsedAllowance(chemist);
                using (var input = new ControllerInputScope(chemist)) input.Interact(target);
            }
            else if (route == "brain")
            {
                chemist.Commands.InterruptAll(true);
                Fight(chemist, target);
                chemist.IsBrainActive = true;
            }
            else row["clickHandled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
            UnitAttack order = chemist.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(command => command != null && !command.IsFinished);
            row["orderAccepted"] = order != null;
            QueueNatural(19);
            Game.Instance.IsPaused = false;
            float r0 = Time.realtimeSinceStartup;
            int seen = shots;
            yield return Until(name + ": the player's order", () =>
            {
                if (route == "brain")
                {
                    if (order == null) order = chemist.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => !c.IsFinished);
                    if (observer.Shots.Count > shots || !UsedAllowance(chemist)) return true;
                }
                if (route == "controller" && chemist.CombatState.Cooldown.Initiative > 0f)
                    chemist.CombatState.Cooldown.Initiative = 0f;
                if (observer.Shots.Count != seen)
                {
                    seen = observer.Shots.Count;
                    QueueNatural(19);
                }
                return (order == null ? Time.realtimeSinceStartup > r0 + 3f : order.IsFinished) || Time.realtimeSinceStartup > r0 + 10f;
            }, 90);
            CancelNatural();
            Game.Instance.IsPaused = true;
            var rolls = observer.Shots.Skip(shots).Select(shot => Hand(chemist, shot.Key.Weapon)).ToList();
            if (route == "brain")
            {
                chemist.IsBrainActive = false;
                row["orderAccepted"] = order != null || rolls.Count > 0;
                row["allowanceAtObservation"] = UsedAllowance(chemist);
                Expect((bool)row["allowanceAtObservation"], "AI did not resolve the mixed-hand plan within the original allowance");
                chemist.Commands.InterruptAll(true);
            }
            row["orderResult"] = order == null ? null : order.Result.ToString();
            row["isFullAttack"] = order != null && order.IsFullAttack;
            row["plannedHands"] = order == null ? null : new JArray(order.AllAttacks.Select(attack => Hand(chemist, attack.Weapon)));
            row["rollsPrimary"] = rolls.Count(hand => hand == "primary");
            row["rollsSecondary"] = rolls.Count(hand => hand == "secondary");
            row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["chemistWithheld"] = Counter(GunChemistRuntimeType, "WithheldShots") - chemistWithheld;
            row["shotsWithheldAtList"] = Counter("KingmakerGunslinger.Firing.FirearmShotWithholding", "WithheldShots") - shotWithheld;
            row["dualFiltered"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "FilteredAttacks") - filtered;
            row["refusals"] = Counter("KingmakerGunslinger.Firing.FirearmUseEligibility", "Denied") - refusals;
            row["usesSpent"] = uses - Uses(chemist);
            row["p1After"] = ItemProof(p1);
            row["p2After"] = ItemProof(p2);
            row["allowanceUsedAfter"] = UsedAllowance(chemist);
            selector.IsOn = false;
        }

        /// <summary>A party companion without firing authority holding two loaded Normal pistols: the order is refused.</summary>
        private IEnumerable<object> NoAuthorityCase(UnitEntityData target, JObject rows)
        {
            var row = new JObject { ["case"] = "noFiringAuthority" };
            rows["noFiringAuthority"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData plain = StarterCompanion(Near(-3f, 0f));
            plain.IsBrainActive = false;
            observer.Units.Add(plain);
            observer.Shooters.Add(plain);
            var p1 = new ItemEntityWeapon(Firearm("Pistol"));
            var p2 = new ItemEntityWeapon(Firearm("Pistol"));
            plain.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(p1);
            plain.Body.HandsEquipmentSets[0].SecondaryHand.InsertItem(p2);
            SwitchSet(plain, 0);
            SetRounds(p1, true);
            SetRounds(p2, true);
            row["mayFire"] = MayFire(plain);
            long refusals = Counter("KingmakerGunslinger.Firing.FirearmUseEligibility", "Denied");
            int shots = observer.Shots.Count;
            Game.Instance.UI.SelectionManager.SelectUnit(plain.View, true, false, false);
            row["clickHandled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
            UnitAttack order = plain.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(command => command != null && !command.IsFinished);
            row["orderAccepted"] = order != null;
            Game.Instance.IsPaused = false;
            float r0 = Time.realtimeSinceStartup;
            yield return Until("no firing authority: the order", () =>
                (order == null ? Time.realtimeSinceStartup > r0 + 3f : order.IsFinished) || Time.realtimeSinceStartup > r0 + 10f, 60);
            Game.Instance.IsPaused = true;
            row["rolls"] = observer.Shots.Skip(shots).Count(shot => shot.Key.Initiator == plain);
            row["refusals"] = Counter("KingmakerGunslinger.Firing.FirearmUseEligibility", "Denied") - refusals;
            row["p1After"] = FullState(p1);
            row["p2After"] = FullState(p2);
        }
    }
}
