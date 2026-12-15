using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Synthetic feats on disposable witnesses only. Use the native order factory,
        // actual brain and recorded item transitions, never inject a planned attack.
        private IEnumerator<object> GunChemistOrderControls(bool mixed)
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["orderControls"] = rows;
            using (var stock = new AmmunitionScope())
            foreach (bool chemist in mixed ? new[] { true, false } : new[] { true })
            {
                var actor = StarterCompanion(Near(2f, chemist ? 3f : -3f));
                actor.Descriptor.Stats.Intelligence.BaseValue = 18;
                actor.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(actor, chemist ? ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid) :
                    Blueprint<BlueprintCharacterClass>("class"), chemist ?
                    ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid) : null, mixed ? 5 : 8);
                actor.IsBrainActive = false;
                observer.Shooters.Add(actor);
                observer.Units.Add(actor);
                actor.Stats.AdditionalAttackBonus.BaseValue = 100;
                AddFeat(actor, TwoWeaponFightingFeat);
                var target = Dummy(actor, actor.Position + actor.OrientationDirection * (mixed ? 1.7f : 5f));
                var item = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(item);
                SwitchSet(actor, 0);
                try
                {
                    Expect(MayFire(actor), "qualified class fixture missing firing authority");
                    if (mixed)
                    {
                        foreach (object wait in MixedBrainOrders(actor, target, item, stock, rows,
                            chemist ? "chemist" : "gunslinger")) yield return wait;
                    }
                    else
                    {
                        foreach (object wait in PaidHandOrders(actor, target, stock, rows)) yield return wait;
                    }
                }
                finally
                {
                    CancelNatural();
                    actor.IsBrainActive = false;
                    actor.AutoUseAbility = null;
                    actor.Commands.InterruptAll(true);
                    Game.Instance.IsPaused = true;
                    RemoveWitness(target);
                }
            }
        }

        private IEnumerable<object> MixedBrainOrders(UnitEntityData actor, UnitEntityData target,
            ItemEntityWeapon item, AmmunitionScope stock, JObject rows, string prefix)
        {
            var sword = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
            foreach (string mode in new[] { "off", "depleted", "wrecked" })
            {
                actor.Commands.InterruptAll(true);
                actor.Body.PrimaryHand.InsertItem(sword);
                actor.Body.SecondaryHand.InsertItem(item);
                SetState(item, mode == "wrecked" ? WreckedEmpty() : EmptyNormal());
                stock.Exactly(mode == "depleted" ? 0 : 1, mode == "depleted" ? 0 : 1, 0);
                actor.AutoUseAbility = null;
                if (mode != "off") AutoUseReload(actor);
                var row = new JObject { ["actor"] = actor.UniqueId, ["target"] = target.UniqueId,
                    ["before"] = ItemProof(item), ["supply"] = stock.Counts(), ["auto"] = actor.AutoUseAbility != null };
                rows[prefix + "-" + mode] = row;
                Expect((actor.AutoUseAbility != null) == (mode != "off") &&
                    ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, item) &&
                    ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, sword), "mixed fixture setup changed");
                actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                Fight(actor, target);
                int start = observer.Shots.Count;
                using (var window = new BrainWindow(actor))
                {
                    actor.IsBrainActive = true;
                    Game.Instance.IsPaused = false;
                    double began = Now();
                    yield return Until("AI alternative", () => observer.Shots.Skip(start).Any(p => p.Key.Initiator == actor)
                        || Now() > began + 9, 60);
                    yield return GameSeconds(2);
                    Game.Instance.IsPaused = true;
                    actor.IsBrainActive = false;
                    var rolls = observer.Shots.Skip(start).Where(p => p.Key.Initiator == actor).ToArray();
                    row["decision"] = window.Counts();
                    row["rolls"] = new JArray(rolls.Select(p => new JObject { ["target"] = p.Key.Target?.UniqueId,
                        ["item"] = p.Key.Weapon?.Blueprint.AssetGuid, ["hit"] = p.Key.IsHit }));
                    row["after"] = ItemProof(item);
                    row["stockAfter"] = stock.Counts();
                    Expect(window.Questions > 0 && window.Offers > 0 && window.Attempts > 0 && window.Refused == 0 &&
                        rolls.Length > 0 && rolls.All(p => p.Key.Target == target && ReferenceEquals(p.Key.Weapon, sword)) &&
                        JToken.DeepEquals(row["supply"], row["stockAfter"]) &&
                        (int)row["after"]["loadedRounds"] == 0, prefix + "-" + mode + " failed alternative");
                }
                actor.Commands.InterruptAll(true);
                actor.Body.SecondaryHand.RemoveItem(false);
                actor.Body.PrimaryHand.InsertItem(item);
                stock.Exactly(0, 0, 0);
                actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                start = observer.Shots.Count;
                using (var blocked = new BrainWindow(actor))
                {
                    actor.IsBrainActive = true;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(3.5);
                    Game.Instance.IsPaused = true;
                    row["blocked"] = blocked.Counts();
                    row["blockedRolls"] = observer.Shots.Skip(start).Count(p => p.Key.Initiator == actor);
                    Expect(blocked.Questions > 1 && blocked.Offers == 0 && blocked.Attempts == 0 &&
                        (int)row["blockedRolls"] == 0, prefix + "-" + mode + " repeated refused order");
                    if (mode == "wrecked") SetState(item, EmptyNormal());
                    stock.Exactly(1, 1, 0);
                    if (mode == "off") ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                    double began = Now();
                    Game.Instance.IsPaused = false;
                    yield return Until("unchanged-item recovery", () => observer.Shots.Skip(start)
                        .Any(p => p.Key.Initiator == actor) || Now() > began + 14, 90);
                    Game.Instance.IsPaused = true;
                    actor.IsBrainActive = false;
                    row["recovered"] = blocked.Counts();
                    var actual = observer.Shots.Skip(start).Where(p => p.Key.Initiator == actor).ToArray();
                    row["recoveryRolls"] = actual.Length;
                    row["recoveryStock"] = stock.Counts();
                    Expect(blocked.Refused == 0 && actual.Length == 1 && ReferenceEquals(actual[0].Key.Weapon, item) &&
                        actual[0].Key.Target == target && ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, item) &&
                        ((JObject)row["recoveryStock"]).Properties().All(x => (int)x.Value == 0),
                        prefix + "-" + mode + " recovery missing");
                }
            }
        }

        private IEnumerable<object> PaidHandOrders(UnitEntityData actor, UnitEntityData target,
            AmmunitionScope stock, JObject rows)
        {
            actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
            AddFeat(actor, AmateurGunslingerFeat);
            HandlingFeats(actor);
            if (!actor.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolChoice)))
                AddFeat(actor, RapidReloadPistolChoice);
            var set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var pool = (BlueprintAbilityResource)Member(set, "Resource");
            var next = Toggle(actor);
            var selector = SelectionToggle(actor);
            Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
            foreach (var mode in new[] { "twoPaid", "autoPaid", "ordinary", "spent", "fastPaid", "spentEnhanced" })
            {
                bool fast = mode == "fastPaid" || mode == "spentEnhanced";
                if (mode == "fastPaid") actor.Descriptor.AddFact((BlueprintFeature)Member(set, "FastOrdnance"));
                bool spent = mode.StartsWith("spent", StringComparison.Ordinal);
                bool empty = spent || mode == "autoPaid";
                foreach (bool reverse in new[] { false, true })
                {
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    Game.Instance.IsPaused = true;
                    actor.Commands.InterruptAll(true);
                    actor.AutoUseAbility = null;
                    actor.Descriptor.Resources.Restore(pool);
                    actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"), 10);
                    if (FullAttackArm(actor) != null) FullAttackArm(actor).IsOn = false;
                    next.IsOn = false;
                    PaperMode(actor, true);
                    actor.Body.SecondaryHand.RemoveItem(false);
                    actor.Body.PrimaryHand.RemoveItem(false);
                    // Avoid inheriting an unspent layer from the preceding control.
                    var main = new ItemEntityWeapon(Firearm("Pistol"));
                    var other = new ItemEntityWeapon(Firearm("Pistol"));
                    var first = reverse ? other : main;
                    var second = reverse ? main : other;
                    actor.Body.PrimaryHand.InsertItem(first);
                    actor.Body.SecondaryHand.InsertItem(second);
                    SetState(first, EmptyNormal());
                    SetState(second, EmptyNormal());
                    stock.Exactly(0, 0, 5);
                    var row = new JObject { ["actor"] = actor.UniqueId, ["target"] = target.UniqueId };
                    rows[mode + (reverse ? "-reverse" : "-normal")] = row;
                    bool openOff = spent && reverse;
                    if (spent)
                    {
                        LoadHand(actor, next, selector, openOff, true);
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, openOff ? second : first, 0)); }
                        finally { CancelNatural(); }
                    }
                    else if (!empty) LoadHand(actor, next, selector, false, mode != "ordinary");
                    LoadHand(actor, next, selector, !openOff, true);
                    selector.IsOn = false;
                    AutoUseReload(actor);
                    if (fast && spent) FullAttackArm(actor).IsOn = true;
                    else next.IsOn = empty;
                    stock.Exactly(0, 0, empty ? 1 : 0);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    row["openOff"] = openOff;
                    row["primary"] = ItemProof(first);
                    row["secondary"] = ItemProof(second);
                    row["allowance"] = UsedAllowance(actor);
                    row["uses"] = Uses(actor);
                    row["stock"] = stock.Counts();
                    row["cursor"] = AttackCursorText();
                    Expect(UsedAllowance(actor) == spent && (int)row["uses"] > 0 &&
                        (int)row[openOff ? "secondary" : "primary"]["loadedRounds"] == (empty ? 0 : 1) &&
                        (string)row[openOff ? "primary" : "secondary"]["layerStatus"] == "Present" &&
                        (!empty || (fast ? FullAttackArm(actor).IsOn : next.IsOn)), mode + " setup");
                    long withheld = Counter(GunChemistRuntimeType, "WithheldShots");
                    long penalties = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "PenaltiesWithheld");
                    int start = observer.Shots.Count;
                    row["handled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                    var order = actor.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => !c.IsFinished);
                    row["commandId"] = order == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(order);
                    QueueNatural(19);
                    Game.Instance.IsPaused = false;
                    double began = Now();
                    int seen = start;
                    yield return Until(mode, () =>
                    {
                        if (observer.Shots.Count > seen) { seen = observer.Shots.Count; QueueNatural(19); }
                        return order != null && order.IsFinished || Now() - began > 12;
                    }, 90);
                    CancelNatural();
                    Game.Instance.IsPaused = true;
                    int expected = mode == "ordinary" || mode == "fastPaid" ? 2 : 1;
                    var a = DischargesSince(start, actor, first, order);
                    var b = DischargesSince(start, actor, second, order);
                    row["mainRolls"] = a;
                    row["offRolls"] = b;
                    row["bonuses"] = new JArray(observer.Shots.Skip(start).Where(x => x.Key.Initiator == actor)
                        .Select(x => x.Key.AttackBonus));
                    row["withheldPenalties"] = Counter("KingmakerGunslinger.Firing.DualFirearmAttackRuntime", "PenaltiesWithheld") - penalties;
                    row["blocked"] = Counter(GunChemistRuntimeType, "WithheldShots") - withheld;
                    row["kept"] = order == null ? null : new JArray(order.AllAttacks.Select(t => Hand(actor, t.Weapon)));
                    row["result"] = order?.Result.ToString();
                    row["usesAfter"] = Uses(actor);
                    row["stockAfter"] = stock.Counts();
                    row["mainAfter"] = ItemProof(first);
                    row["otherAfter"] = ItemProof(second);
                    var opening = openOff ? b : a;
                    var following = openOff ? a : b;
                    var paidBefore = row[openOff ? "primary" : "secondary"];
                    var paidAfter = row[openOff ? "mainAfter" : "otherAfter"];
                    var openingAfter = row[openOff ? "otherAfter" : "mainAfter"];
                    Expect((bool)row["handled"] && (string)row["result"] == "Success" &&
                        ((string)row["cursor"] ?? "").StartsWith(expected == 2 ? "×2 " : "1 shot ", StringComparison.Ordinal) &&
                        row["kept"].Count() == expected && opening.Count == 1 && following.Count == expected - 1 &&
                        (bool)opening[0]["bound"] && (string)opening[0]["hand"] == (openOff ? "secondary" : "primary") &&
                        (int)opening[0]["ordinal"] == 0 && (string)opening[0]["receipt"] ==
                            (spent || mode == "ordinary" ? "ordinary/1/0" : "live/1/0") &&
                        (int)paidBefore["instanceHash"] == (int)paidAfter["instanceHash"] &&
                        (int)openingAfter["instanceHash"] == (int)row[openOff ? "secondary" : "primary"]["instanceHash"] &&
                        row["bonuses"].Count() == expected &&
                        (expected == 1 ? (string)paidAfter["record"] == (string)paidBefore["record"] &&
                            (int)paidAfter["loadedRounds"] == 1 :
                            (bool)following[0]["bound"] && (string)following[0]["hand"] == "secondary" &&
                            (int)following[0]["ordinal"] == 1 && (string)following[0]["receipt"] == "live/1/0" &&
                            (int)paidAfter["loadedRounds"] == 0) &&
                        (int)openingAfter["loadedRounds"] == 0 && (long)row["blocked"] == 0 &&
                        (int)row["stockAfter"]["paperCartridges"] == 0 &&
                        (int)row["uses"] - (int)row["usesAfter"] == (mode == "autoPaid" ? 1 : 0), mode + " execution mismatch");
                }
            }
        }
    }
}
