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
    /// Pistolero playtest repairs, review follow-up: the firearm rule restricts the shot, not the order. A party
    /// character without the grit class feature holds a longsword and a loaded pistol. Its ordinary attacks are made with
    /// the longsword; the pistol's shots are withheld, its round stays loaded and no ammunition is spent. Cases: the single
    /// attack through native attack construction (sword main hand, and sword off hand), the native click's full attack,
    /// and the controls that show the attack bonus with no off-hand item and with an ordinary off-hand weapon.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerable<object> MixedLoadoutCases(Vector3 from, Vector3 to, JObject rows)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var setup = new JObject();
            rows["mixedLoadoutSetup"] = setup;
            setup["fixture"] = "fixture main character (party member, no grit class feature); a disposable hostile within reach; " +
                "attacks are native UnitAttack.CreateAttackCommand orders (single) or native ClickUnitHandler.OnClick orders (full)";
            setup["mayFire"] = MayFire(main);
            setup["classGrit"] = ClassGrit(main);
            BlueprintItemWeapon swordBlueprint = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().FirstOrDefault(b => b.name == "StandardLongsword");
            BlueprintItemWeapon daggerBlueprint = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().FirstOrDefault(b => b.name == "StandardDagger");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            const string withholding = "KingmakerGunslinger.Firing.FirearmShotWithholding";
            observer.Shooters.Add(main);
            foreach (string mode in new[] { "swordMainPistolOffSingle", "swordMainPistolOffFullClick", "swordOnlyFullControl",
                "swordMainDaggerOffFullControl", "pistolMainSwordOffSingle", "pistolMainSwordOffFullClick" })
            {
                var row = new JObject();
                rows["mixed-" + mode] = row;
                Game.Instance.IsPaused = true;
                var ammunition = new AmmunitionScope();
                var warnings = new WarningWitness();
                IDisposable subscription = EventBus.Subscribe(warnings);
                UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 1.6f);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                bool pistolMain = mode.StartsWith("pistolMain");
                ItemEntityWeapon pistol = mode.Contains("Pistol") || pistolMain ? new ItemEntityWeapon(Firearm("Pistol")) : null;
                var sword = new ItemEntityWeapon(swordBlueprint);
                ItemEntityWeapon dagger = mode == "swordMainDaggerOffFullControl" ? new ItemEntityWeapon(daggerBlueprint) : null;
                ItemEntityWeapon primary = pistolMain ? pistol : sword;
                ItemEntityWeapon secondary = pistolMain ? sword : (ItemEntityWeapon)pistol ?? dagger;
                try
                {
                    main.IsBrainActive = false;
                    main.AutoUseAbility = null;
                    main.Commands.InterruptAll(true);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    main.Body.PrimaryHand.InsertItem(primary);
                    if (secondary != null) main.Body.SecondaryHand.InsertItem(secondary);
                    main.View.HandsEquipment.UpdateAll();
                    ammunition.Exactly(4, 4, 0);
                    if (pistol != null) SetRounds(pistol, true);
                    Fight(main, target);
                    yield return GameSeconds(0.5);
                    Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                    main.CombatState.Cooldown.StandardAction = 0f;
                    main.CombatState.Cooldown.MoveAction = 0f;
                    row["hands"] = new JObject { ["primary"] = primary.Blueprint.name, ["secondary"] = secondary == null ? null : secondary.Blueprint.name };
                    row["before"] = new JObject { ["pistol"] = FullState(pistol), ["ammunition"] = ammunition.Counts(),
                        ["standardCooldown"] = main.CombatState.Cooldown.StandardAction };
                    long shotsWithheld = Convert.ToInt64(ProductStatic(withholding, "WithheldShots"));
                    long penaltiesWithheld = Convert.ToInt64(ProductStatic(withholding, "WithheldPenalties"));
                    int shotsBefore = observer.Shots.Count;
                    UnitCommand issued = null;
                    if (mode.EndsWith("Single"))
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
                    yield return Until(mode, () => Now() > started + 6 || (watched != null && watched.IsFinished && Now() > started + 1), 20);
                    Game.Instance.IsPaused = true;
                    var issuedAttack = issued as UnitAttack;
                    row["isFullAttack"] = issuedAttack == null ? (bool?)null : issuedAttack.IsFullAttack;
                    row["commandResult"] = issued == null ? null : issued.Result.ToString();
                    row["after"] = new JObject { ["pistol"] = FullState(pistol), ["ammunition"] = ammunition.Counts(),
                        ["standardCooldown"] = Math.Round(main.CombatState.Cooldown.StandardAction, 2) };
                    row["attackRolls"] = new JArray(observer.Shots.Skip(shotsBefore).Select(s => new JObject
                    {
                        ["weapon"] = s.Key.Weapon == null ? null : s.Key.Weapon.Blueprint.name, ["hand"] = Hand(main, s.Key.Weapon),
                        ["attackBonus"] = s.Key.AttackBonus, ["natural"] = (int)s.Key.Roll, ["result"] = s.Key.Result.ToString(),
                        ["autoMiss"] = s.Key.AutoMiss,
                        ["fullAttack"] = s.Key.RuleAttackWithWeapon != null && s.Key.RuleAttackWithWeapon.IsFullAttack
                    }));
                    row["shotsWithheld"] = Convert.ToInt64(ProductStatic(withholding, "WithheldShots")) - shotsWithheld;
                    row["twoWeaponPenaltiesWithheld"] = Convert.ToInt64(ProductStatic(withholding, "WithheldPenalties")) - penaltiesWithheld;
                    row["warnings"] = warnings.Text;
                }
                finally
                {
                    subscription.Dispose();
                    ammunition.Dispose();
                    main.Commands.InterruptAll(true);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    foreach (ItemEntityWeapon item in new[] { pistol, sword, dagger }) if (item != null) item.Dispose();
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
