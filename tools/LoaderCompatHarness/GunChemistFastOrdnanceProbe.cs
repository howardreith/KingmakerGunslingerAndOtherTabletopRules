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
    /// <summary>Exercise paid openers and the next native roll independently of the standing preference.</summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string RapidReloadPistolFeat = "070f4f07b5164d8a82d647a93539746d";

        private IEnumerator<object> GunChemistFastOrdnance(bool playerOnly = false)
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
                if (playerOnly)
                {
                    // The paired order comparison can be run without the lower-level attack matrix.
                    foreach (object step in PlayerFollowUps(rows, ammunition, rapid)) yield return step;
                    Game.Instance.IsPaused = false;
                    ammunition.Exactly(20, 20, 20);
                    foreach (object step in ObserveContacts(chemist, target, pistol, resource, nextReload, set, rows, true))
                        yield return step;
                    yield break;
                }
                // Warm-up: an ordinary single shot starts combat.
                SetState(pistol, EmptyNormal());
                nextReload.IsOn = false;
                ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                foreach (object wait in FireHeld(chemist, target, rows, "warmup")) yield return wait;
                yield return GameSeconds(6.5);

                // 1. Chain: an infused preload, Infuse Full Attack armed.
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                FullAttackArm(chemist).IsOn = true;
                Expect(nextReload.ResourceCount == Uses(chemist) && FullAttackArm(chemist).ResourceCount == Uses(chemist),
                    "the two modes did not read the same native balance");
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "chain")) yield return wait;
                JObject chain = (JObject)rows["chain"];
                Expect((int)chain["plannedAttacks"] >= 2 && (long)chain["liveDischarges"] == 2 && (long)chain["deliveries"] == 2 &&
                    (long)chain["chainsOpened"] == 1 && (long)chain["chainShots"] == 1 && (long)chain["fullAttackInfusions"] == 1,
                    "chain: an infused preload and the full attack's infused reload did not give two live shots in one chain");
                Expect((int)chain["usesSpent"] == 1 && (bool)chain["armAfter"] && (int)chain["attackRolls"] == 2 &&
                    (int)chain["paperSpent"] == 1 && CommittedPair(chain, "live", "live"),
                    "chain: the full attack's reload did not spend exactly one use, or the two live discharges and retained preference did not verify");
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

                // Retain the preference, end the exact interrupted order, charge only on fresh demand.
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                fullArm.IsOn = true;
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "interruptedBeforeReload", true)) yield return wait;
                JObject interrupted = (JObject)rows["interruptedBeforeReload"];
                Expect((long)interrupted["fullAttackArms"] == 1 && interrupted["interruptedAtAttackIndex"] != null &&
                    (string)interrupted["commandResult"] == "Interrupt" &&
                    (long)interrupted["fullAttackInfusions"] == 0 && (int)interrupted["usesSpent"] == 0 &&
                    (bool)interrupted["armAfter"],
                    "an armed full attack interrupted before its first reload lost the preference or spent a use");
                yield return GameSeconds(6.5);
                SetState(pistol, EmptyNormal());
                int priorUses = Uses(chemist);
                ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                Expect(Uses(chemist) == priorUses - 1 && fullArm.IsOn, "fresh manual opener did not honor the surviving preference");
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "afterInterruptedNoRearm")) yield return wait;
                JObject later = (JObject)rows["afterInterruptedNoRearm"];
                Expect((long)later["fullAttackArms"] == 1 && (long)later["fullAttackInfusions"] == 1 &&
                    (int)later["usesSpent"] == 1 && (long)later["liveDischarges"] == 2 &&
                    (int)later["paperSpent"] == 1 && CommittedPair(later, "live", "live"),
                    "a fresh command did not acquire independent permission from the retained preference");
                yield return GameSeconds(6.5);

                // 6. Without Fast Ordnance: one live shot; the full attack's reload stays ordinary.
                chemist.Descriptor.RemoveFact(fastOrdnance);
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                nextReload.IsOn = true;
                foreach (object wait in FullAttack(chemist, target, pistol, rows, "withoutFastOrdnance")) yield return wait;
                JObject without = (JObject)rows["withoutFastOrdnance"];
                Expect((long)without["liveDischarges"] == 1 && (long)without["chainsOpened"] == 0 &&
                    (long)without["fullAttackInfusions"] == 0 && (int)without["attackRolls"] == 2 &&
                    (int)without["paperSpent"] == 1 && (int)without["usesSpent"] == 0 && nextReload.IsOn &&
                    CommittedPair(without, "live", "ordinary"),
                    "without Fast Ordnance expected a paid opener, one ordinary follow-up, one Paper debit and a retained preference");
                ammunition.Exactly(20, 20, 20);
                foreach (object step in ObserveContacts(chemist, target, pistol, resource, nextReload, set, rows)) yield return step;
                foreach (object step in PlayerFollowUps(rows, ammunition, rapid)) yield return step;
            }
            finally
            {
                ammunition.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        // Inspect references in memory only. No donor object is instantiated or exported.
        private static JObject InspectCarrier(BlueprintProjectile projectile)
        {
            if (projectile == null) return new JObject { ["missing"] = true };
            var source = projectile.CastFx?.Load();
            return new JObject { ["guid"] = projectile.AssetGuid, ["name"] = projectile.name,
                ["cast"] = projectile.CastFx?.AssetId, ["bone"] = projectile.SourceBone,
                ["duration"] = projectile.CastEffectDuration,
                ["components"] = source == null ? null : new JArray(source.GetComponentsInChildren<Component>(true)
                    .Where(c => c != null).Select(c => c.GetType().Name).Distinct()) };
        }

        private IEnumerable<object> ObserveContacts(UnitEntityData chemist, UnitEntityData target,
            ItemEntityWeapon pistol, BlueprintAbilityResource pool, ActivatableAbility next, object set, JObject rows, bool explosionOnly = false)
        {
            var hands = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("4783c3709a74a794dbe7c8e7e0b1b038");
            Record["hands"] = new JArray(hands.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AbilityDeliverProjectile>()
                .SelectMany(component => component.Projectiles.Select(carrier => new JObject {
                    ["length"] = component.Length.Value, ["type"] = component.Type.ToString(),
                    ["projectile"] = InspectCarrier(carrier) })));
            Record["mephit"] = InspectCarrier(ResourcesLibrary.TryGetBlueprint<BlueprintProjectile>("6dfc5e4c7d9ae3048984744222dbd0fa"));
            var features = (System.Collections.IDictionary)Member(set, "ConversionFeatures");
            var toggles = (System.Collections.IDictionary)Member(set, "ConversionToggles");
            foreach (BlueprintFeature feature in features.Values) chemist.Descriptor.AddFact(feature);
            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            var rig = UnityEngine.Object.FindObjectOfType<Kingmaker.View.CameraRig>();
            Vector3 was = rig == null ? Vector3.zero : rig.GetPosition();
            try
            {
                if (rig != null) rig.ScrollToImmediately((chemist.Position + target.Position) * 0.5f);
                foreach (int code in explosionOnly ? new[] { 1 } : new[] { -1, 0, 2, 3, 4, 1 })
                {
                    yield return GameSeconds(6.5);
                    // Exploding Bullet is a class discovery. Only converted discoveries live in this dictionary.
                    var toggle = code < 1 ? null : Owned(chemist, code == 1 ?
                        (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle") : (BlueprintActivatableAbility)toggles[code]);
                    int rings = Convert.ToInt32(ProductStatic(CueType, "Rings"));
                    if (toggle != null) toggle.IsOn = true;
                    PrepareLoad(chemist, pistol, pool, next, code >= 0);
                    if (toggle != null) toggle.IsOn = false;
                    string label = "cue-" + (code < 0 ? "ordinary" : code.ToString());
                    foreach (var wait in FireHeld(chemist, target, rows, label)) yield return wait;
                    rows[label]["rings"] = Convert.ToInt32(ProductStatic(CueType, "Rings")) - rings;
                    Expect((int)rows[label]["rings"] == (code == 1 ? 1 : 0), "unexpected number of adjacent splash cues");
                    Expect((int)rows[label]["activeAfter"] == 0 && (int)rows[label]["impactCount"] == (code < 0 ? 0 :
                        (long)rows[label]["deliveriesDelta"] > 0 ? 1 : 0), label + " impact or lifetime mismatch");
                }
            }
            finally { if (rig != null) rig.ScrollToImmediately(was); }
        }

        // Native player order. No ForceFullAttack, cooldown bypass or synthetic order queue.
        private IEnumerable<object> PlayerFollowUps(JObject rows, AmmunitionScope stock, BlueprintFeature rapid)
        {
            var controls = new JObject();
            rows["playerOrders"] = controls;
            var craft = Crafting();
            var inventory = Game.Instance.Player.Inventory;
            foreach (bool gunChemist in new[] { false, true })
            {
                Game.Instance.IsPaused = true;
                var unit = StarterCompanion(Near(2f, gunChemist ? 3f : -3f));
                unit.Descriptor.Stats.Intelligence.BaseValue = 16;
                Level(unit, gunChemist ? ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid) :
                    Blueprint<BlueprintCharacterClass>("class"),
                    gunChemist ? ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid) : null, 5);
                if (!unit.Descriptor.HasFact(rapid)) unit.Descriptor.Progression.Features.AddFeature(rapid);
                unit.IsBrainActive = false;
                observer.Shooters.Add(unit);
                observer.Units.Add(unit);
                var item = new ItemEntityWeapon(Firearm("Pistol"));
                unit.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(item);
                SwitchSet(unit, 0);
                var foe = SpawnHostile(unit, unit.Position + unit.OrientationDirection * 5f);
                foe.IsBrainActive = false;
                foe.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.CantMove);
                foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                var haste = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(NativeHasteBuff);
                unit.Descriptor.AddBuff(haste, unit, TimeSpan.FromMinutes(3));
                var ability = unit.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                unit.AutoUseAbility = new AbilityData(ability);
                var toggle = gunChemist ? Toggle(unit) : null;
                if (gunChemist) unit.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource"));
                if (inventory.Count(craft.Flare) < 19) inventory.Add(craft.Flare, 19 - inventory.Count(craft.Flare));
                foreach (string scenario in gunChemist ? new[] { "basic", "paidMiss", "paperMiss", "autoOff" } : new[] { "basic", "paper" })
                {
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.6);
                    Game.Instance.IsPaused = true;
                    unit.Commands.InterruptAll(true);
                    bool paper = scenario.StartsWith("paper") || scenario == "autoOff";
                    bool paid = gunChemist && scenario != "basic";
                    bool miss = scenario.EndsWith("Miss");
                    unit.AutoUseAbility = scenario == "autoOff" ? null : new AbilityData(ability);
                    unit.Stats.AdditionalAttackBonus.BaseValue = miss ? -100 : 100;
                    stock.Exactly(12, 12, paper ? 3 : 0);
                    PaperMode(unit, paper);
                    if (toggle != null) toggle.IsOn = paid;
                    SetState(item, EmptyNormal());
                    ProductReload(unit, Ammo("BlackPowder"), Ammo("LeadBall"));
                    Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, false, false);
                    int n = UnitAttack.EstimateFullAttacks(unit);
                    int available = paper && scenario != "autoOff" ? 2 : 1;
                    string label = (gunChemist ? "chemist-" : "gunslinger-") + scenario;
                    var row = new JObject { ["actorId"] = unit.UniqueId, ["targetId"] = foe.UniqueId,
                        ["input"] = "ClickUnitHandler.OnClick", ["estimate"] = n, ["auto"] = unit.AutoUseAbility != null,
                        ["supply"] = paper ? "paper" : "basic", ["flareBefore"] = inventory.Count(craft.Flare),
                        ["before"] = stock.Counts(), ["usesBefore"] = gunChemist ? Uses(unit) : 0, ["itemBefore"] = ItemProof(item),
                        ["standardBefore"] = unit.CombatState.Cooldown.StandardAction,
                        ["moveBefore"] = unit.CombatState.Cooldown.MoveAction };
                    controls[label] = row;
                    int shots = observer.Shots.Count;
                    int effects = Convert.ToInt32(ProductStatic(CueType, "Impacts"));
                    row["handled"] = new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(foe.View.gameObject, foe.Position, 0);
                    var command = unit.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => !c.IsFinished);
                    int seen = shots;
                    QueueNatural(19);
                    Game.Instance.IsPaused = false;
                    float began = Time.realtimeSinceStartup;
                    yield return Until(label, () =>
                    {
                        if (command == null) command = unit.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => !c.IsFinished);
                        if (observer.Shots.Count > seen)
                        {
                            seen = observer.Shots.Count;
                            unit.Stats.AdditionalAttackBonus.BaseValue = 100;
                            QueueNatural(19);
                        }
                        return (command != null && command.IsFinished) || Time.realtimeSinceStartup - began > 14f;
                    }, 60);
                    CancelNatural();
                    Game.Instance.IsPaused = true;
                    row["after"] = stock.Counts();
                    row["usesAfter"] = gunChemist ? Uses(unit) : 0;
                    row["preference"] = toggle != null && toggle.IsOn;
                    row["itemAfter"] = ItemProof(item);
                    row["impactCount"] = Convert.ToInt32(ProductStatic(CueType, "Impacts")) - effects;
                    row["full"] = command != null && command.IsFullAttack;
                    row["command"] = command == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);
                    row["planned"] = command == null ? null : new JArray(command.AllAttacks.Select(a => Hand(unit, a.Weapon)));
                    row["standardAfter"] = unit.CombatState.Cooldown.StandardAction;
                    row["moveAfter"] = unit.CombatState.Cooldown.MoveAction;
                    var rolls = DischargesSince(shots, unit, item);
                    row["discharges"] = rolls;
                    Expect(n == available && command != null && command.IsFinished && rolls.Count == available &&
                        (available == 2 ? CommittedPair(row, paid ? "live" : "ordinary", "ordinary") :
                        (string)rolls[0]["receipt"] == (paid ? "live" : "ordinary") + "/1/0") &&
                        (!miss || (!(bool)rolls[0]["observed"]["hit"] && (int)row["impactCount"] == 0)) &&
                        (int)row["usesBefore"] == (int)row["usesAfter"] && (!paid || toggle.IsOn) &&
                        (int)row["before"]["paperCartridges"] - (int)row["after"]["paperCartridges"] == available - 1 &&
                        inventory.Count(craft.Flare) == (int)row["flareBefore"], label + " preview or exact committed sequence");
                }
                RemoveWitness(foe);
            }
        }

        private const string CueType = "KingmakerGunslinger.GunChemist.OrdnanceCue";

        private static ActivatableAbility FullAttackArm(UnitEntityData unit)
        {
            var blueprint = (BlueprintActivatableAbility)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "InfuseFullAttack");
            return unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(value => ReferenceEquals(value.Blueprint, blueprint));
        }

        /// <summary>A fresh load (infused with Infuse Reloads, or ordinary) on a full pool.</summary>
        private static void PrepareLoad(UnitEntityData chemist, ItemEntityWeapon pistol, BlueprintAbilityResource resource,
            ActivatableAbility nextReload, bool infused)
        {
            chemist.Descriptor.Resources.Restore(resource);
            SetState(pistol, EmptyNormal());
            var enhanced = FullAttackArm(chemist);
            if (enhanced != null) enhanced.IsOn = false;
            nextReload.IsOn = infused;
            ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
            nextReload.IsOn = false;
        }

        private const string PreviewType = "KingmakerGunslinger.Firing.FirearmAttackPreview";
        private static bool CommittedPair(JObject row, string opener, string follow)
        {
            var rolls = (JArray)row["discharges"];
            return rolls.Count == 2 && (int)rolls[0]["rollId"] != (int)rolls[1]["rollId"] &&
                (string)rolls[0]["receipt"] == opener + "/1/0" && (string)rolls[1]["receipt"] == follow + "/1/0";
        }

        private JArray DischargesSince(int start, UnitEntityData shooter, ItemEntityWeapon item)
        {
            var method = Product(PreviewType).GetMethod("Committed", Any);
            var result = new JArray();
            foreach (var pair in observer.Shots.Skip(start).Where(v =>
                v.Key.Initiator == shooter && ReferenceEquals(v.Key.Weapon, item)))
            {
                result.Add(new JObject
                {
                    ["rollId"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(pair.Key),
                    ["actorId"] = shooter.UniqueId, ["targetId"] = pair.Key.Target.UniqueId,
                    ["itemId"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item),
                    ["receipt"] = (string)method.Invoke(null, new object[] { pair.Key }),
                    ["observed"] = pair.Value.DeepClone()
                });
            }
            return result;
        }

        /// <summary>One real full attack; a forced natural 19 is re-queued for every shot, so each attack hits.</summary>
        private IEnumerable<object> FullAttack(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon pistol,
            JObject rows, string label, bool interruptAfterFirstShot = false)
        {
            var paper = new AmmunitionScope().Paper;
            int paperBefore = Game.Instance.Player.Inventory.Count(paper);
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
            row["discharges"] = DischargesSince(shots, shooter, pistol);
            row["attackRolls"] = ((JArray)row["discharges"]).Count;
            row["paperSpent"] = paperBefore - Game.Instance.Player.Inventory.Count(paper);
            row["commandId"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);
            row["actorId"] = shooter.UniqueId;
            row["targetId"] = target.UniqueId;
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
