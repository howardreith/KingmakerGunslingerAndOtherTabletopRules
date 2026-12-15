using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ReviewCrafter = "Gun Chemist Review";

        private IEnumerator<object> GunChemistPlaythroughSetup()
        {
            Game.Instance.IsPaused = true;
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var craft = Crafting();
            SetMoney(100);
            var actor = StarterCompanion(Near(2f, 0f));
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            var row = new JObject { ["initial"] = Balances(craft, actor) };
            Record["playthrough"] = row;
            LevelWith(actor, alchemist, 1, new Pick[0], row, false, archetype);
            actor.Descriptor.CustomName = ReviewCrafter;
            actor.Descriptor.Stats.Intelligence.BaseValue = 18;
            var morning = new JObject();
            row["restBeforeCraft"] = morning;
            foreach (object step in RestOnce(morning)) yield return step;
            row["usesAfterRest"] = Uses(actor);
            row["creation"] = DescribeLifecycle(actor);
            var pistol = OwnerBoundStarter(actor) as ItemEntityWeapon;
            if (pistol == null) { findings.Add("the new crafter's starter pistol was not present"); yield break; }
            if (actor.Body.PrimaryHand.MaybeItem != pistol)
            {
                if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                actor.Body.PrimaryHand.InsertItem(pistol);
            }
            if (actor.Body.PrimaryHand.MaybeItem != pistol) { findings.Add("could not equip the exact starter"); yield break; }
            var action = new JObject();
            row["craft"] = action;
            foreach (object wait in CraftByCommand(actor, craft.CraftFlare, action)) yield return wait;
            row["crafted"] = Balances(craft, actor);
            Expect((int)row["crafted"]["flare"] - (int)row["initial"]["flare"] == 20 && (int)row["crafted"]["money"] == 80 &&
                actor.Descriptor.HasFact(craft.Marker), "crafting did not produce the expected stack and receipt");
            var flare = Activatable(actor, (BlueprintActivatableAbility)Member(Cartridges(), "UseFlare"));
            var next = Toggle(actor);
            var target = Dummy(actor, actor.Position + actor.OrientationDirection * 5f);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            Fight(actor, target);
            yield return Until("the crafter can act on its turn", () => actor.CombatState.CanActInCombat, 20);
            Game.Instance.IsPaused = true;
            flare.IsOn = true;
            next.IsOn = true;
            row["firstLoad"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
            row["loaded"] = ItemProof(pistol);
            Expect((string)row["loaded"]["loadedAmmunition"] == "kmg.ammunition.flare-cartridge" &&
                (string)row["loaded"]["layerStatus"] == "Present", "the crafter could not load and infuse the crafted Flare");
            var fire = new JObject();
            row["shot"] = fire;
            foreach (object wait in DeliveryShot(actor, target, pistol, resource, next, true, 19, fire, reload: false)) yield return wait;
            Expect((int)fire["attackRolls"] == 1 && (long)fire["liveDischarges"] == 1 &&
                (long)fire["deliveries"] == 1 && (int)fire["itemAfter"]["loadedRounds"] == 0,
                "the crafted round did not deliver one live shot");
            RemoveWitness(target);
            Game.Instance.IsPaused = false;
            yield return Until("combat to end before the crafter saves", () => !actor.IsInCombat, 30);
            Game.Instance.IsPaused = true;
            next.IsOn = true;
            row["secondLoad"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
            row["savedWeapon"] = ItemProof(pistol);
            row["savedBalances"] = Balances(craft, actor);
            Expect((string)row["savedWeapon"]["layerStatus"] == "Present" &&
                (int)row["crafted"]["flare"] - (int)row["savedBalances"]["flare"] == 2, "second crafted round was not on the item");
        }

        private IEnumerator<object> GunChemistPlaythroughCheck()
        {
            Game.Instance.IsPaused = true;
            var actor = NamedCharacter(ReviewCrafter);
            var row = new JObject();
            Record["playthrough"] = row;
            if (actor == null) { findings.Add("saved Gun Chemist unavailable"); yield break; }
            var pistol = actor.Body.PrimaryHand.MaybeItem as ItemEntityWeapon;
            row["weapon"] = ItemProof(pistol);
            var craft = Crafting();
            row["balances"] = Balances(craft, actor);
            Expect((string)row["weapon"]["loadedAmmunition"] == "kmg.ammunition.flare-cartridge" &&
                (string)row["weapon"]["layerStatus"] == "Present" && (int)row["balances"]["money"] == 80 &&
                actor.Descriptor.HasFact(craft.Marker), "the fresh process lost the player's craft or infused load");
            actor.Body.PrimaryHand.RemoveItem(false);
            var opened = new JObject();
            row["inventory"] = opened;
            SelectAsPlayer(actor);
            foreach (object wait in OpenInventoryFor(actor, opened)) yield return wait;
            try
            {
                var slot = StashSlot(pistol);
                if (slot == null) { findings.Add("the saved pistol did not appear in the stash UI"); yield break; }
                RevealIconRow(slot.transform);
                var tip = slot.GetComponentInChildren<TooltipTrigger>(true) ?? slot.GetComponentInParent<TooltipTrigger>();
                tip.ShowTooltipManual(true);
                foreach (object wait in Frames(24)) yield return wait;
                var texts = VisibleTexts().Where(v => v.IndexOf("remaining", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    v.IndexOf("Loaded: Flare", StringComparison.OrdinalIgnoreCase) >= 0).Distinct().ToList();
                row["tooltip"] = new JArray(texts);
                var photos = new JArray();
                row["screenshots"] = photos;
                foreach (object wait in CaptureGc(photos, "saved-crafted-flare-infusion")) yield return wait;
                tip.ShowTooltipManual(false);
                Expect(texts.Any(v => v.Contains("remaining")) && texts.Any(v => v.Contains("Loaded: Flare")),
                    "the saved pistol tooltip omitted its supply or remaining infusion time");
            }
            finally { CloseServiceWindow(); }
        }
    }
}
