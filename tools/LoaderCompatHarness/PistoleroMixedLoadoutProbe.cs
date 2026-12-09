using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics.Components;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, review follow-up: the firearm rule restricts the shot, not the character's other
    /// attacks. A party character without the grit class feature holds a firearm beside another way to attack. Its
    /// ordinary attacks are made; every pistol shot is withheld, the pistols keep their state and no ammunition is spent.
    /// Cases: a longsword with a loaded pistol in either hand, a longsword with a Wrecked off-hand pistol, and two loaded
    /// pistols with a bite; each as a single attack through native attack construction and as the native click's full
    /// attack. Controls give the native attack bonus with no off-hand item, with an ordinary off-hand weapon, and the
    /// native number and bonus of bite attacks beside a longsword. A case that does not show its expected attacks, or
    /// shows a pistol roll or a changed pistol, is a finding (the session fails).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private sealed class MixedCase
        {
            internal string Name;
            internal string Primary, Secondary;      // "sword", "pistol", "wrecked", "dagger" or null
            internal bool Bite, Single, Control;
        }

        private IEnumerable<object> MixedLoadoutCases(Vector3 from, Vector3 to, JObject rows)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var setup = new JObject();
            rows["mixedLoadoutSetup"] = setup;
            setup["fixture"] = "fixture main character (party member, no grit class feature); a disposable hostile within reach; " +
                "attacks are native UnitAttack.CreateAttackCommand orders (single) or native ClickUnitHandler.OnClick orders (full); " +
                "the bite is a native additional limb (UnitBody.AddAdditionalLimb, Bite1d6)";
            setup["mayFire"] = MayFire(main);
            setup["classGrit"] = ClassGrit(main);
            var weapons = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().ToList();
            BlueprintItemWeapon swordBlueprint = weapons.FirstOrDefault(b => b.name == "StandardLongsword");
            BlueprintItemWeapon daggerBlueprint = weapons.FirstOrDefault(b => b.name == "StandardDagger");
            BlueprintItemWeapon biteBlueprint = weapons.FirstOrDefault(b => b.name == "Bite1d6");
            setup["bite"] = biteBlueprint == null ? null : biteBlueprint.name;
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            const string withholding = "KingmakerGunslinger.Firing.FirearmShotWithholding";
            observer.Shooters.Add(main);
            var cases = new[]
            {
                new MixedCase { Name = "swordMainPistolOffSingle", Primary = "sword", Secondary = "pistol", Single = true },
                new MixedCase { Name = "swordMainPistolOffFullClick", Primary = "sword", Secondary = "pistol" },
                new MixedCase { Name = "swordOnlyFullControl", Primary = "sword", Control = true },
                new MixedCase { Name = "swordMainDaggerOffFullControl", Primary = "sword", Secondary = "dagger", Control = true },
                new MixedCase { Name = "pistolMainSwordOffSingle", Primary = "pistol", Secondary = "sword", Single = true },
                new MixedCase { Name = "pistolMainSwordOffFullClick", Primary = "pistol", Secondary = "sword" },
                new MixedCase { Name = "swordMainWreckedPistolOffSingle", Primary = "sword", Secondary = "wrecked", Single = true },
                new MixedCase { Name = "swordMainWreckedPistolOffFullClick", Primary = "sword", Secondary = "wrecked" },
                new MixedCase { Name = "swordMainBiteFullControl", Primary = "sword", Bite = true, Control = true },
                new MixedCase { Name = "twoPistolsBiteSingle", Primary = "pistol", Secondary = "pistol", Bite = true, Single = true },
                new MixedCase { Name = "twoPistolsBiteFullClick", Primary = "pistol", Secondary = "pistol", Bite = true }
            };
            JArray controlBites = null;
            foreach (MixedCase mode in cases)
            {
                var row = new JObject();
                rows["mixed-" + mode.Name] = row;
                Game.Instance.IsPaused = true;
                var ammunition = new AmmunitionScope();
                var warnings = new WarningWitness();
                IDisposable subscription = EventBus.Subscribe(warnings);
                UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 1.6f);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                var made = new List<ItemEntityWeapon>();
                Func<string, ItemEntityWeapon> make = kind =>
                {
                    if (kind == null) return null;
                    var item = new ItemEntityWeapon(kind == "sword" ? swordBlueprint : kind == "dagger" ? daggerBlueprint : Firearm("Pistol"));
                    made.Add(item);
                    return item;
                };
                ItemEntityWeapon primary = make(mode.Primary), secondary = make(mode.Secondary);
                var pistols = new List<ItemEntityWeapon>();
                if (mode.Primary == "pistol") pistols.Add(primary);
                if (mode.Secondary == "pistol" || mode.Secondary == "wrecked") pistols.Add(secondary);
                int limb = -1;
                try
                {
                    main.IsBrainActive = false;
                    main.AutoUseAbility = null;
                    main.Commands.InterruptAll(true);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    main.Body.PrimaryHand.InsertItem(primary);
                    if (secondary != null) main.Body.SecondaryHand.InsertItem(secondary);
                    if (mode.Bite) limb = main.Body.AddAdditionalLimb(biteBlueprint);
                    main.View.HandsEquipment.UpdateAll();
                    ammunition.Exactly(4, 4, 0);
                    foreach (ItemEntityWeapon pistol in pistols) SetRounds(pistol, true);
                    if (mode.Secondary == "wrecked") SetState(secondary, WreckedEmpty());
                    Fight(main, target);
                    yield return GameSeconds(0.5);
                    Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                    main.CombatState.Cooldown.StandardAction = 0f;
                    main.CombatState.Cooldown.MoveAction = 0f;
                    row["hands"] = new JObject { ["primary"] = primary.Blueprint.name, ["secondary"] = secondary == null ? null : secondary.Blueprint.name,
                        ["additionalLimbs"] = new JArray(main.Body.AdditionalLimbs.Where(l => l != null && l.HasWeapon).Select(l => l.MaybeWeapon.Blueprint.name)) };
                    var pistolsBefore = new JArray(pistols.Select(p => (object)FullState(p)));
                    row["before"] = new JObject { ["pistols"] = pistolsBefore, ["ammunition"] = ammunition.Counts() };
                    long shotsWithheld = Convert.ToInt64(ProductStatic(withholding, "WithheldShots"));
                    long penaltiesWithheld = Convert.ToInt64(ProductStatic(withholding, "WithheldPenalties"));
                    int shotsBefore = observer.Shots.Count;
                    UnitCommand issued = null;
                    if (mode.Single)
                    {
                        // The general native attack constructor, then a single attack (as after a move).
                        issued = UnitAttack.CreateAttackCommand(main, target);
                        row["constructed"] = issued == null ? null : issued.GetType().Name;
                        var attack = issued as UnitAttack;
                        if (attack != null)
                        {
                            attack.IsSingleAttack = true;
                            main.Commands.Run(attack);
                        }
                    }
                    else
                    {
                        row["clickHandled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                        issued = main.Commands.Raw.FirstOrDefault(c => c != null && !c.IsFinished);
                        row["commandRetained"] = issued == null ? null : issued.GetType().Name;
                    }
                    Game.Instance.IsPaused = false;
                    double started = Now();
                    UnitCommand watched = issued;
                    yield return Until(mode.Name, () => Now() > started + 6 || (watched != null && watched.IsFinished && Now() > started + 1), 20);
                    Game.Instance.IsPaused = true;
                    var issuedAttack = issued as UnitAttack;
                    row["isFullAttack"] = issuedAttack == null ? (bool?)null : issuedAttack.IsFullAttack;
                    row["commandFinished"] = issued != null && issued.IsFinished;
                    row["commandResult"] = issued == null ? null : issued.Result.ToString();
                    var pistolsAfter = new JArray(pistols.Select(p => (object)FullState(p)));
                    JObject ammunitionBefore = (JObject)row["before"]["ammunition"], ammunitionAfter = ammunition.Counts();
                    row["after"] = new JObject { ["pistols"] = pistolsAfter, ["ammunition"] = ammunitionAfter,
                        ["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2) };
                    var rolls = new JArray(observer.Shots.Skip(shotsBefore).Select(s => new JObject
                    {
                        ["weapon"] = s.Key.Weapon == null ? null : s.Key.Weapon.Blueprint.name, ["hand"] = Hand(main, s.Key.Weapon),
                        ["attackBonus"] = s.Key.AttackBonus, ["natural"] = (int)s.Key.Roll, ["result"] = s.Key.Result.ToString(),
                        ["autoMiss"] = s.Key.AutoMiss,
                        ["fullAttack"] = s.Key.RuleAttackWithWeapon != null && s.Key.RuleAttackWithWeapon.IsFullAttack
                    }));
                    row["attackRolls"] = rolls;
                    row["shotsWithheld"] = Convert.ToInt64(ProductStatic(withholding, "WithheldShots")) - shotsWithheld;
                    row["twoWeaponPenaltiesWithheld"] = Convert.ToInt64(ProductStatic(withholding, "WithheldPenalties")) - penaltiesWithheld;
                    row["warnings"] = warnings.Text;

                    // What the case must show; anything else is a finding.
                    var problems = new List<string>();
                    string pistolName = Firearm("Pistol").name;
                    if (issued == null || !issued.IsFinished) problems.Add("the attack command did not finish");
                    else if (issued.Result != UnitCommand.ResultType.Success) problems.Add("the attack command ended " + issued.Result);
                    if (rolls.Count == 0) problems.Add("no attack roll was made");
                    if (rolls.Any(r => (string)r["weapon"] == pistolName)) problems.Add("a pistol attack roll was made");
                    if (!JToken.DeepEquals(pistolsBefore, pistolsAfter)) problems.Add("a pistol's state changed");
                    if (!JToken.DeepEquals(ammunitionBefore, ammunitionAfter)) problems.Add("ammunition changed");
                    string expected = mode.Primary == "sword" || mode.Secondary == "sword" ? swordBlueprint.name : null;
                    if (expected != null && !rolls.Any(r => (string)r["weapon"] == expected)) problems.Add("no " + expected + " attack roll");
                    var bites = new JArray(rolls.Where(r => biteBlueprint != null && (string)r["weapon"] == biteBlueprint.name)
                        .Select(r => (object)new JObject { ["attackBonus"] = r["attackBonus"] }));
                    if (mode.Bite && bites.Count == 0 && !(mode.Single && expected != null)) problems.Add("no bite attack roll");
                    if (mode.Name == "swordMainBiteFullControl") controlBites = bites;
                    if (mode.Name == "twoPistolsBiteFullClick")
                    {
                        row["controlBites"] = controlBites;
                        row["bites"] = bites;
                        // The native number of natural attacks and their native bonus, as beside a longsword.
                        if (controlBites == null || !JToken.DeepEquals(controlBites, bites))
                            problems.Add("the bite attacks differ from the native control (count or attack bonus)");
                        if (rolls.Count != bites.Count) problems.Add("an attack other than the bite was made");
                    }
                    if (mode.Name == "twoPistolsBiteSingle" && (rolls.Count != 1 || bites.Count != 1)) problems.Add("the single attack was not one bite");
                    row["problems"] = new JArray(problems.Cast<object>().ToArray());
                    foreach (string problem in problems) findings.Add("mixed loadout " + mode.Name + ": " + problem);
                }
                finally
                {
                    subscription.Dispose();
                    ammunition.Dispose();
                    main.Commands.InterruptAll(true);
                    if (limb >= 0) main.Body.RemoveAdditionalLimb(limb);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    foreach (ItemEntityWeapon item in made) item.Dispose();
                    main.CombatState.LeaveCombat();
                }
                observer.Units.Remove(target);
                RemoveWitness(target);
                spawned.Remove(target);
                yield return GameSeconds(0.3);
            }
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
            observer.Shooters.Remove(main);
        }
    }
}
