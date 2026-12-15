using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 6, real full attacks (native UnitAttack, ForceFullAttack). A level-8 Gun Chemist (two iterative
    /// attacks) with Fast Ordnance, Rapid Reload (pistol) and paper cartridges, so the full attack's own reload before its
    /// second attack is free. Every attack is a forced natural 19 (re-queued per shot). Scenarios:
    /// chain (infused preload + Infuse Full Attack: two live shots, one chain, one full-attack infusion, the arm switched
    /// off after the full attack); ordinary first round (stays ordinary; the infused reload opens the chain on the second
    /// attack); a prior unrelated infused shot this round (the full attack's live discharges are withheld, no chain); and
    /// without Fast Ordnance (one live shot; the full attack's reload stays ordinary).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string RapidReloadPistolFeat = "070f4f07b5164d8a82d647a93539746d";

        private IEnumerator<object> GunChemistFastOrdnance()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            if (set == null) throw new InvalidOperationException("the Gun Chemist did not start");
            var fastOrdnance = (BlueprintFeature)Member(set, "FastOrdnance");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.Descriptor.AddFact(fastOrdnance);
            var rapid = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolFeat);
            if (rapid != null && !chemist.Descriptor.HasFact(rapid)) chemist.Descriptor.Progression.Features.AddFeature(rapid);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            PaperMode(chemist, true);
            var reloadAbility = chemist.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
            chemist.AutoUseAbility = reloadAbility == null ? null : new AbilityData(reloadAbility);
            var ammunition = new AmmunitionScope();
            ammunition.Exactly(20, 20, 20);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility nextReload = Toggle(chemist);
            UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            Record["setup"] = new JObject
            {
                ["rapidReload"] = rapid != null && chemist.Descriptor.HasFact(rapid),
                ["autoUseReload"] = chemist.AutoUseAbility != null,
                ["fastOrdnance"] = chemist.Descriptor.HasFact(fastOrdnance),
                ["infuseFullAttackGranted"] = FullAttackArm(chemist) != null
            };
            Expect((bool)Record["setup"]["rapidReload"] && (bool)Record["setup"]["infuseFullAttackGranted"],
                "the fixture lacks Rapid Reload or the Infuse Full Attack arm");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            var rows = new JObject();
            Record["fullAttacks"] = rows;
            try
            {
                // Warm-up: an ordinary single shot starts combat.
                SetState(pistol, EmptyNormal());
                nextReload.IsOn = false;
                ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                foreach (object wait in FireHeld(chemist, target, rows, "warmup")) yield return wait;
                yield return GameSeconds(6.5);

                // 1. Chain: an infused preload, Infuse Full Attack armed.
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                FullAttackArm(chemist).IsOn = true;
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "chain")) yield return wait;
                JObject chain = (JObject)rows["chain"];
                Expect((int)chain["plannedAttacks"] >= 2 && (long)chain["liveDischarges"] == 2 && (long)chain["deliveries"] == 2 &&
                    (long)chain["chainsOpened"] == 1 && (long)chain["chainShots"] == 1 && (long)chain["fullAttackInfusions"] == 1,
                    "chain: an infused preload and the full attack's infused reload did not give two live shots in one chain");
                Expect((int)chain["usesSpent"] == 1 && !(bool)chain["armAfter"],
                    "chain: the full attack's reload did not spend exactly one use, or the arm stayed on after the full attack");
                yield return GameSeconds(6.5);

                // 2. Ordinary first round: stays ordinary; the infused reload opens the chain on the second attack.
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "ordinaryFirst")) yield return wait;
                JObject ordinary = (JObject)rows["ordinaryFirst"];
                Expect((long)ordinary["liveDischarges"] == 1 && (long)ordinary["deliveries"] == 1 &&
                    (long)ordinary["chainsOpened"] == 1 && (long)ordinary["fullAttackInfusions"] == 1,
                    "ordinary first round: the first shot was not ordinary or the reloaded second shot was not live");
                yield return GameSeconds(6.5);

                // 3. A prior unrelated infused shot this round: the full attack cannot start a chain.
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                foreach (object wait in FireHeld(chemist, target, rows, "priorShot")) yield return wait;
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "afterPriorShot")) yield return wait;
                JObject prior = (JObject)rows["afterPriorShot"];
                Expect((long)rows["priorShot"]["liveDischargesDelta"] == 1, "prior shot: the infused single shot was not live");
                // Review F17 moved the withholding of a restricted item's shot to the attack list (before any roll); the
                // discharge backstop remains for any route that still reaches the attack roll.
                Expect((long)prior["liveDischarges"] == 0 && (long)prior["chainsOpened"] == 0 &&
                    ((long)prior["withheld"] >= 1 || ((long)prior["listRefused"] >= 1 && (int)prior["attackRolls"] == 0)) &&
                    (string)prior["itemAfter"]["layerStatus"] == "Present",
                    "after a prior infused shot: a live discharge or a chain happened in the same round, or the layer was lost");
                yield return GameSeconds(6.5);

                // 4. Review F16: the infusion modes exclude each other in both directions.
                ActivatableAbility fullArm = FullAttackArm(chemist);
                nextReload.IsOn = true;
                fullArm.IsOn = true;
                bool fullSwitchedNextOff = fullArm.IsOn && !nextReload.IsOn;
                nextReload.IsOn = true;
                bool nextSwitchedFullOff = nextReload.IsOn && !fullArm.IsOn;
                nextReload.IsOn = false;
                rows["exclusiveModes"] = new JObject { ["fullAttackSwitchesNextReloadOff"] = fullSwitchedNextOff,
                    ["nextReloadSwitchesFullAttackOff"] = nextSwitchedFullOff };
                Expect(fullSwitchedNextOff && nextSwitchedFullOff, "the two infusion modes did not exclude each other");

                // 5. Review F15: an armed full attack interrupted before its first reload ends the arm; a later full attack
                // without re-arming spends no ordnance.
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                fullArm.IsOn = true;
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "interruptedBeforeReload", true)) yield return wait;
                JObject interrupted = (JObject)rows["interruptedBeforeReload"];
                Expect((long)interrupted["fullAttackArms"] == 1 && interrupted["interruptedAtAttackIndex"] != null &&
                    (string)interrupted["commandResult"] == "Interrupt" &&
                    (long)interrupted["fullAttackInfusions"] == 0 && (int)interrupted["usesSpent"] == 0 &&
                    !(bool)interrupted["armAfter"],
                    "an armed full attack interrupted before its first reload did not end the arm without spending");
                yield return GameSeconds(6.5);
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "afterInterruptedNoRearm")) yield return wait;
                JObject later = (JObject)rows["afterInterruptedNoRearm"];
                Expect((long)later["fullAttackArms"] == 0 && (long)later["fullAttackInfusions"] == 0 &&
                    (int)later["usesSpent"] == 0 && (long)later["liveDischarges"] == 0,
                    "a later full attack without re-arming spent ordnance");
                yield return GameSeconds(6.5);

                // 6. Without Fast Ordnance: one live shot; the full attack's reload stays ordinary.
                chemist.Descriptor.RemoveFact(fastOrdnance);
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "withoutFastOrdnance")) yield return wait;
                JObject without = (JObject)rows["withoutFastOrdnance"];
                Expect((long)without["liveDischarges"] == 1 && (long)without["chainsOpened"] == 0 &&
                    (long)without["fullAttackInfusions"] == 0,
                    "without Fast Ordnance: more than one live shot, a chain, or an infused full-attack reload");
            }
            finally
            {
                ammunition.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        private static ActivatableAbility FullAttackArm(UnitEntityData unit)
        {
            var blueprint = (BlueprintActivatableAbility)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "InfuseFullAttack");
            return unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value => ReferenceEquals(value.Blueprint, blueprint));
        }

        /// <summary>A fresh load (infused with Infuse Next Reload, or ordinary) on a full pool.</summary>
        private static void PrepareLoad(UnitEntityData chemist, ItemEntityWeapon pistol, BlueprintAbilityResource resource,
            ActivatableAbility nextReload, bool infused)
        {
            chemist.Descriptor.Resources.Restore(resource);
            SetState(pistol, EmptyNormal());
            nextReload.IsOn = infused;
            ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            nextReload.IsOn = false;
        }

        /// <summary>One real full attack; a forced natural 19 is re-queued for every shot, so each attack hits.</summary>
        private IEnumerable<object> FullAttack(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon pistol,
            JObject rows, string label, bool interruptAfterFirstShot = false)
        {
            var row = new JObject { ["itemBefore"] = ItemProof(pistol) };
            rows[label] = row;
            long live = Counter(GunChemistRuntimeType, "LiveDischarges");
            long deliveries = Counter(GunChemistRuntimeType, "Deliveries");
            long withheld = Counter(GunChemistRuntimeType, "WithheldShots");
            long opened = Counter(GunChemistRuntimeType, "ChainsOpened");
            long chainShots = Counter(GunChemistRuntimeType, "ChainShots");
            long infusions = Counter(GunChemistRuntimeType, "FullAttackInfusions");
            long arms = Counter(GunChemistRuntimeType, "FullAttackArms");
            long listRefused = Counter("KingmakerGunslinger.Firing.FirearmShotWithholding", "RefusedCommands");
            int uses = Uses(shooter);
            int shots = observer.Shots.Count;
            QueueNatural(19);
            shooter.CombatState.Cooldown.StandardAction = 0f;
            shooter.CombatState.Cooldown.MoveAction = 0f;
            shooter.Commands.InterruptAll(true);
            var command = new UnitAttack(target) { ForceFullAttack = true };
            command.IgnoreCooldown(null);
            shooter.Commands.Run(command);
            float r0 = Time.realtimeSinceStartup;
            int seen = shots;
            yield return Until(label + ": the full attack to end", () =>
            {
                // Interrupted between the first attack (the native attack index has advanced) and the second attack's
                // action, whose prefix makes the full attack's own reload.
                if (interruptAfterFirstShot && !command.IsFinished && command.GetAttackIndex() >= 1 &&
                    row["interruptedAtAttackIndex"] == null)
                {
                    row["interruptedAtAttackIndex"] = command.GetAttackIndex();
                    row["roundsAtInterrupt"] = (int)FullState(pistol)["loadedRounds"];
                    // A player cancel, as the native command queue makes it: a new order (a move to where the shooter
                    // stands) marks the running attack to be interrupted as soon as possible.
                    shooter.Commands.Run(new UnitMoveTo(shooter.Position, 0.3f));
                }
                if (observer.Shots.Count != seen)
                {
                    seen = observer.Shots.Count;
                    if (!interruptAfterFirstShot) QueueNatural(19);
                }
                return command.IsFinished || Time.realtimeSinceStartup > r0 + 15f;
            }, 90);
            CancelNatural();
            yield return GameSeconds(1.0);
            row["commandResult"] = command.Result.ToString();
            row["isFullAttack"] = command.IsFullAttack;
            row["plannedAttacks"] = command.AllAttacks.Count;
            row["attackRolls"] = observer.Shots.Count - shots;
            row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["deliveries"] = Counter(GunChemistRuntimeType, "Deliveries") - deliveries;
            row["withheld"] = Counter(GunChemistRuntimeType, "WithheldShots") - withheld;
            row["chainsOpened"] = Counter(GunChemistRuntimeType, "ChainsOpened") - opened;
            row["chainShots"] = Counter(GunChemistRuntimeType, "ChainShots") - chainShots;
            row["fullAttackInfusions"] = Counter(GunChemistRuntimeType, "FullAttackInfusions") - infusions;
            row["fullAttackArms"] = Counter(GunChemistRuntimeType, "FullAttackArms") - arms;
            row["listRefused"] = Counter("KingmakerGunslinger.Firing.FirearmShotWithholding", "RefusedCommands") - listRefused;
            row["usesSpent"] = uses - Uses(shooter);
            ActivatableAbility arm = FullAttackArm(shooter);
            row["armAfter"] = arm != null && arm.IsOn;
            row["itemAfter"] = ItemProof(pistol);
            row["lastDelivery"] = (string)ProductStatic(GunChemistRuntimeType, "LastDelivery");
        }
    }
}
