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
            foreach (bool chemist in new[] { true, false })
            {
                var actor = StarterCompanion(Near(2f, chemist ? 3f : -3f));
                actor.Descriptor.Stats.Intelligence.BaseValue = 18;
                actor.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(actor, chemist ? ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid) :
                    Blueprint<BlueprintCharacterClass>("class"), chemist ?
                    ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid) : null, mixed ? 5 : chemist ? 8 : 7);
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
                        var trace = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.Opening17");
                        var method = Product(GunChemistRuntimeType).GetMethod("Occasion", Any);
                        try
                        {
                            trace.Patch(method, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("ObserveOccasion17", Any)));
                            foreach (object wait in Recover17(actor, target, stock, rows, chemist)) yield return wait;
                        }
                        finally
                        {
                            trace.Unpatch(method, Harmony12.HarmonyPatchType.Prefix, trace.Id);
                            reloadWatch17 = null;
                            watchedActor17 = null;
                            watchedReload17 = null;
                        }
                        actor.Body.PrimaryHand.InsertItem(item);
                        foreach (object wait in MixedBrainOrders(actor, target, item, stock, rows,
                            chemist ? "chemist" : "gunslinger")) yield return wait;
                    }
                    else
                    {
                        foreach (object wait in PaidHandOrders(actor, target, stock, rows, chemist)) yield return wait;
                        if (!chemist)
                        {
                            foreach (var step in OrdinaryChange17(actor, target, stock, rows)) yield return step;
                        }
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
            if (!mixed)
            {
                FindProjectileLane(out var from, out var to);
                var silenced = SilenceOthers();
                try
                {
                    foreach (var step in LightningRegainedCase(from, to, rows)) yield return step;
                    var lightning = rows["lightningOnRegainedGrit"];
                    Expect((int)lightning["gritBefore"] == 0 && (bool)lightning["lightningUsedMarker"] &&
                        lightning["attackRolls"].Count() == 2 && (int)lightning["attackRolls"][0]["natural"] == 20 &&
                        (string)lightning["attackRolls"][0]["hand"] == "primary" &&
                        (string)lightning["attackRolls"][1]["hand"] == "secondary" &&
                        (int)lightning["ammunitionAfter"]["paperCartridges"] == 3, "Lightning after actual recovery");
                }
                finally { CancelNatural(); Restore(silenced); }
            }
        }

        private IEnumerable<object> OrdinaryChange17(UnitEntityData actor, UnitEntityData replacement,
            AmmunitionScope stock, JObject rows)
        {
            var row = new JObject();
            rows["gunslinger-replacement"] = row;
            row["replacement"] = replacement.UniqueId;
            row["isolated"] = IsolateAttackWitnesses(actor, replacement);
            var first = Killable(actor, replacement.Position - actor.OrientationDirection * 0.7f);
            var main = actor.Body.PrimaryHand.MaybeWeapon;
            var off = actor.Body.SecondaryHand.MaybeWeapon;
            actor.Commands.InterruptAll(true);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(6.5);
            row["victim"] = ArmKillable(first);
            row["originalId"] = first.UniqueId;
            row["actorCanAct"] = actor.Descriptor.State.CanAct;
            row["canAttack"] = actor.CanAttack(first);
            row["deadBefore"] = first.Descriptor.State.IsDead;
            row["unconsciousBefore"] = first.Descriptor.State.IsUnconscious;
            if (!(bool)row["actorCanAct"] || !(bool)row["canAttack"] || (bool)row["deadBefore"] ||
                (bool)row["unconsciousBefore"] || first.HPLeft != 1)
            {
                Expect(false, "Gunslinger replacement invalid initial actor or victim");
                yield break;
            }
            SetRounds(main, true);
            SetRounds(off, true);
            stock.Exactly(0, 0, 0);
            var command = new UnitAttack(first) { ForceFullAttack = true };
            foreach (var w in BoundaryAttack(actor, command, row, stock, new[] { main, off })) yield return w;
            Plan17(command, row);
            Expect((bool?)row["leftOriginal"] == true && (int)row["attackRolls"] == 2 &&
                RollTarget(row, 0) == first.UniqueId && RollTarget(row, 1) == replacement.UniqueId &&
                row["itemsAfter"].All(i => (int)i["loadedRounds"] == 0),
                "ordinary Gunslinger lost a legal replacement attack");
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
                // The preceding mixed attack deliberately displayed a different
                // warning. Let its three-real-second throttle expire before this
                // independent unavailable transition. Keep game time paused.
                float lastMixed = UnityEngine.Time.realtimeSinceStartup;
                yield return Until("mixed warning throttle", () =>
                    UnityEngine.Time.realtimeSinceStartup - lastMixed > 3.2f, 15);
                long banners = Counter(Eligibility17, "BannerCount");
                AttackCursorText();
                row["previewWarnings"] = Counter(Eligibility17, "BannerCount") - banners;
                using (var blocked = new BrainWindow(actor))
                {
                    actor.IsBrainActive = true;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(3.5);
                    Game.Instance.IsPaused = true;
                    row["blocked"] = blocked.Counts();
                    row["banners"] = Counter(Eligibility17, "BannerCount") - banners;
                    row["lastBanner"] = (string)ProductStatic(Eligibility17, "LastBanner");
                    row["bannerActor"] = (string)ProductStatic(Eligibility17, "LastBannerActor");
                    Expect((long)row["previewWarnings"] == 0 && (long)row["banners"] == 1 &&
                        (string)row["bannerActor"] == actor.UniqueId && ((string)row["lastBanner"] ?? "").EndsWith(
                            mode == "wrecked" ? "This firearm is Wrecked." : "This firearm is unloaded."),
                        prefix + "-" + mode + " missing, technical or repeated warning");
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

        private const string DualType17 = "KingmakerGunslinger.Firing.DualFirearmAttackRuntime";
        private const string Eligibility17 = "KingmakerGunslinger.Firing.FirearmUseEligibility";

        private static bool ClassGrant17(UnitEntityData actor) =>
            (bool)Product("KingmakerGunslinger.Grit.GritOwnership").GetMethod("HasClassGrit", Any)
                .Invoke(null, new object[] { actor.Descriptor });

        private static bool Holster17(UnitEntityData actor, ItemEntityWeapon item) =>
            (bool)Product("KingmakerGunslinger.Reloading.FirearmHandlingCapabilities")
                .GetMethod("HasFreeFirearmHolster", Any).Invoke(null, new object[] { actor.Descriptor, item });

        private static bool Free17(UnitEntityData actor, ItemEntityWeapon item) =>
            Product(DualType17).GetMethod("LegalFreeReload", Any, null,
                new[] { typeof(UnitEntityData), typeof(ItemEntityWeapon), typeof(bool) }, null)
                .Invoke(null, new object[] { actor, item, true }) != null;

        private static string Cursor17(JObject row, string key)
        {
            var visible = AttackCursorText();
            var text = (UnityEngine.Component)Member(Kingmaker.UI.AbilityTarget.PCCursor.Instance, "Text");
            var selected = Game.Instance.UI.SelectionManagerPC.SelectedUnits;
            row[key + "Readback"] = new JObject
            {
                ["selected"] = new JArray(selected.Select(unit => unit.UniqueId)),
                ["gamepad"] = Game.Instance.IsControllerGamepad,
                ["activeSelf"] = text.gameObject.activeSelf,
                ["activeInHierarchy"] = text.gameObject.activeInHierarchy,
                ["rawText"] = (string)Member(text, "text")
            };
            return visible;
        }

        private static JArray Order17(UnitEntityData actor)
        {
            var counts = Kingmaker.RuleSystem.Rulebook.Trigger(new RuleCalculateAttacksCount(actor));
            var method = typeof(UnitAttack).GetMethod("EnumerateAttacks", Any, null,
                new[] { typeof(RuleCalculateAttacksCount) }, null);
            var steps = (System.Collections.IEnumerable)method.Invoke(null, new object[] { counts });
            return new JArray(steps.Cast<object>().Select(t => new JObject
            {
                ["hand"] = ReferenceEquals(Member(t, "Hand"), actor.Body.PrimaryHand) ? "primary" :
                    ReferenceEquals(Member(t, "Hand"), actor.Body.SecondaryHand) ? "secondary" : "other",
                ["penalty"] = (int)Member(t, "AttackBonusPenalty")
            }));
        }

        private static void Plan17(UnitAttack order, JObject row)
        {
            var state = order == null ? null : Product(DualType17).GetMethod("PlanFor", Any).Invoke(null, new object[] { order });
            if (state == null) return;
            var plan = Member(state, "Plan");
            row["leftOriginal"] = (bool)Member(state, "LeftOriginal");
            row["boundaryDecision"] = (string)Member(state, "BoundaryDecision");
            row["boundaryTarget"] = (string)Member(state, "BoundaryTarget");
            row["boundaryIndex"] = (int)Member(state, "BoundaryIndex");
            row["pendingCancelled"] = (bool)Member(state, "PendingCancelled");
            if (plan == null) return;
            JArray Names(object owner, string key) =>
                new JArray(((System.Collections.IEnumerable)Member(owner, key)).Cast<object>().Select(x => x.ToString().ToLowerInvariant()));
            row["native"] = Names(state, "NativeOrder");
            row["retained"] = new JArray((IEnumerable<int>)Member(plan, "Kept"));
            row["sources"] = Names(plan, "Sources");
            row["promised"] = (int)Member(plan, "AvailableCount");
            row["claim"] = (bool)Member(plan, "OffHandAttackClaimed");
            row["contingent"] = new JArray(((JArray)row["retained"]).Values<int>()
                .Where((v, i) => (string)row["sources"][i] == "contingent"));
            row["skipped"] = new JArray((IEnumerable<int>)Member(state, "Skipped"));
            row["skipReasons"] = new JArray((IEnumerable<string>)Member(state, "Reasons"));
        }

        // Compare each actual rule with an independent target-specific calculation
        // using the same item, buffs and original native iterative modifier.
        private static bool Twf17(BonusSource src) => src.Source != null &&
            src.Source.Blueprint.ComponentsArray.Any(c => c is Kingmaker.Designers.Mechanics.Facts.TwoWeaponFightingAttackPenalty);

        private static int Base17(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon item, int penalty)
        {
            var rule = Kingmaker.RuleSystem.Rulebook.Trigger(new RuleCalculateAttackBonus(actor, target, item, penalty));
            return rule.Result - rule.BonusSources.Where(Twf17).Sum(x => x.Bonus);
        }

        private static bool ValidHand17(JObject row, int expected, bool claimed)
        {
            var native = row["native"] as JArray;
            var retained = row["retained"] as JArray;
            var steps = row["beforeOrder"] as JArray;
            var rolls = row["rolls"] as JArray;
            var skipped = row["skipped"] as JArray;
            var contingent = row["contingent"] as JArray;
            var sources = row["sources"] as JArray;
            if (native == null || steps == null || retained == null || rolls == null || skipped == null ||
                contingent == null || sources == null || sources.Count != retained.Count ||
                !contingent.Values<int>().SequenceEqual(retained.Values<int>()
                    .Where((x, i) => (string)sources[i] == "contingent")) ||
                rolls.Count != expected || (int?)row["allRolls"] != expected ||
                (int?)row["promised"] != expected || (bool?)row["claim"] != claimed ||
                (int?)row["commandId"] == null || (int)row["commandId"] == 0 ||
                (string)row["actor"] == null || (string)row["target"] == null ||
                !native.Values<string>().SequenceEqual(steps.Select(x => (string)x["hand"])) ||
                !retained.Values<int>().SequenceEqual(retained.Values<int>().Distinct().OrderBy(x => x)) ||
                retained.Any(x => (int)x < 0 || (int)x >= native.Count) ||
                !contingent.Values<int>().SequenceEqual(skipped.Values<int>()) ||
                retained.Count != expected + skipped.Count ||
                !retained.Values<int>().SequenceEqual(rolls.Select(r => (int?)r["sourceIndex"] ?? -1)
                    .Concat(skipped.Values<int>()).OrderBy(x => x)) ||
                rolls.Select(r => (long?)r["receiptId"]).Distinct().Count() != expected) return false;
            foreach (var roll in rolls)
            {
                int i = (int?)roll["sourceIndex"] ?? -1;
                if (i < 0 || i >= native.Count) return false;
                string slot = (string)native[i];
                int modifier = claimed ? ((bool?)row["light"] == true ? -2 : -4) : 0;
                if ((bool?)roll["bound"] != true || (long?)roll["receiptId"] == null || (long)roll["receiptId"] <= 0 ||
                    (int?)roll["ordinal"] != retained.Values<int>().ToList().IndexOf(i) ||
                    (int?)roll["commandId"] != (int)row["commandId"] || (string)roll["hand"] != slot ||
                    (string)roll["targetId"] != (string)row["target"] || (string)roll["actorId"] != (string)row["actor"] ||
                    (int?)roll["itemId"] == null || (int)roll["itemId"] != (int?)row[slot]?["instanceHash"] ||
                    (int?)roll["iterative"] == null || (int)roll["iterative"] != (int?)steps[i]["penalty"] ||
                    (int?)roll["twf"] != modifier || (int?)roll["sources"] != (claimed ? 1 : 0) ||
                    (int?)roll["bonus"] == null || (int)roll["bonus"] != (int?)steps[i]["base"] + modifier) return false;
            }
            return true;
        }

        private void Rolls17(UnitEntityData actor, UnitAttack command, ItemEntityWeapon main, ItemEntityWeapon off,
            int start, JObject row)
        {
            var rolls = new JArray();
            row["rolls"] = rolls;
            var events = observer.Shots.Skip(start).Where(x => x.Key.Initiator == actor).ToArray();
            row["allRolls"] = events.Length;
            foreach (var item in new[] { main, off })
            {
                var selected = events.Where(x => ReferenceEquals(x.Key.Weapon, item)).ToArray();
                int n = 0;
                foreach (JObject roll in DischargesSince(start, actor, item, command))
                {
                    var rule = selected[n++].Key;
                    int ordinal = (int)roll["ordinal"];
                    var kept = row["retained"] as JArray;
                    roll["sourceIndex"] = kept == null || ordinal < 0 || ordinal >= kept.Count ? -1 : (int)kept[ordinal];
                    roll["bonus"] = rule.AttackBonus;
                    roll["iterative"] = rule.AttackBonusPenalty;
                    if (rule.AttackBonusRule != null)
                    {
                        var bonuses = rule.AttackBonusRule.BonusSources;
                        roll["breakdown"] = new JArray(bonuses.Select(s => new JObject
                            { ["source"] = s.Source?.Name, ["value"] = s.Bonus, ["twf"] = Twf17(s) }));
                        roll["twf"] = bonuses.Where(Twf17).Sum(b => b.Bonus);
                        roll["sources"] = bonuses.Count(Twf17);
                    }
                    rolls.Add(roll);
                }
            }
        }

        private static JObject reloadWatch17;
        private static UnitEntityData watchedActor17;
        private static UnitUseAbility watchedReload17;

        private static void ObserveOccasion17(UnitDescriptor __0, ItemEntityWeapon __1, Kingmaker.UnitLogic.Abilities.AbilityData __2)
        {
            if (reloadWatch17 == null || __0.Unit != watchedActor17) return;
            var cmd = watchedReload17;
            var detail = new JObject { ["intent"] = Toggle(__0.Unit)?.IsOn, ["used"] = UsedAllowance(__0.Unit),
                ["item"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(__1),
                ["hasReload"] = cmd != null, ["started"] = cmd?.IsStarted, ["finished"] = cmd?.IsFinished,
                ["createdByPlayer"] = cmd?.CreatedByPlayer, ["sameSpell"] = ReferenceEquals(cmd?.Spell, __2),
                ["inRaw"] = cmd != null && __0.Unit.Commands.Raw.Contains(cmd) };
            if (cmd != null)
            {
                object precedes = Product("KingmakerGunslinger.Firing.EmptyFirearmAttackCommandPatch")
                    .GetMethod("PrecedesAttack", Any).Invoke(null, new object[] { cmd, __0.Unit, __1 });
                detail["precedes"] = precedes == null ? null : (JToken)(bool)precedes;
            }
            reloadWatch17["occasion"] = detail;
        }

        private IEnumerable<object> Recover17(UnitEntityData actor, UnitEntityData target, AmmunitionScope stock,
            JObject rows, bool chemist)
        {
            const string factory = "KingmakerGunslinger.Firing.EmptyFirearmAttackCommandPatch";
            const string native = "KingmakerGunslinger.Firing.NativeFirearmAttackOrder";
            if (!actor.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolChoice)))
                AddFeat(actor, RapidReloadPistolChoice);
            Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
            foreach (bool limb in new[] { false, true })
            {
                string key = (chemist ? "chemist" : "gunslinger") + (limb ? "-other" : "-single");
                var row = new JObject { ["actor"] = actor.UniqueId, ["target"] = target.UniqueId };
                rows[key] = row;
                actor.Commands.InterruptAll(true);
                actor.AutoUseAbility = null;
                var item = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.PrimaryHand.InsertItem(item);
                SetState(item, EmptyNormal());
                PaperMode(actor, true);
                stock.Exactly(0, 0, 2);
                if (chemist) Toggle(actor).IsOn = false;
                row["load"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                Fight(actor, target);
                var first = new RuleAttackWithWeapon(actor, target, item, 0);
                QueueNatural(1);
                try { Kingmaker.RuleSystem.Rulebook.Trigger(first); }
                finally { CancelNatural(); }
                row["misfire"] = first.AttackRoll == null ? -1 : (int)first.AttackRoll.Roll;
                row["broken"] = ItemProof(item);
                int index = limb ? actor.Body.AddAdditionalLimb(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLargeBite)) : -1;
                try
                {
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    Game.Instance.IsPaused = true;
                    actor.Commands.InterruptAll(true);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    AutoUseReload(actor);
                    if (chemist) Toggle(actor).IsOn = true;
                    row["armedBefore"] = chemist && Toggle(actor).IsOn;
                    row["spentBefore"] = chemist && UsedAllowance(actor);
                    reloadWatch17 = row;
                    watchedActor17 = actor;
                    watchedReload17 = null;
                    row["ready"] = actor.GetAvailableAutoUseAbility() != null;
                    row["before"] = ItemProof(item);
                    row["stock"] = stock.Counts();
                    row["uses"] = chemist ? Uses(actor) : 0;
                    row["alternative"] = Product(Eligibility17).GetMethod("OtherAttackSlot", Any)
                        .Invoke(null, new object[] { actor }) != null;
                    long resumed = Counter(factory, "AutoReloadResumedAttacks");
                    long cancelled = Counter(factory, "AutoReloadCanceledAttacks");
                    int start = observer.Shots.Count;
                    row["handled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                    var reload = actor.Commands.Raw.OfType<UnitUseAbility>().FirstOrDefault(x => !x.IsFinished);
                    watchedReload17 = reload;
                    row["armedAfterClick"] = chemist && Toggle(actor).IsOn;
                    var get = Product(native).GetMethod("Get", Any);
                    var binding = reload == null ? null : get.Invoke(null, new object[] { reload });
                    var order = binding == null ? null : Member(binding, "Order");
                    row["accepted"] = order != null && (bool)Member(order, "Accepted") &&
                        ReferenceEquals(Member(order, "Owner"), reload) && ReferenceEquals(Member(order, "Weapon"), item) &&
                        ReferenceEquals(Member(order, "Target"), target) && ReferenceEquals(Member(order, "Actor"), actor);
                    QueueNatural(19);
                    Game.Instance.IsPaused = false;
                    double began = Now();
                    yield return Until(key, () => observer.Shots.Skip(start)
                        .Any(p => p.Key.Initiator == actor && ReferenceEquals(p.Key.Weapon, item)) || Now() - began > 12, 65);
                    yield return GameSeconds(1.0);
                    CancelNatural();
                    Game.Instance.IsPaused = true;
                    row["armedAfter"] = chemist && Toggle(actor).IsOn;
                    reloadWatch17 = null;
                    var command = order == null ? null : Member(order, "Owner") as UnitAttack;
                    row["resumed"] = Counter(factory, "AutoReloadResumedAttacks") - resumed;
                    row["cancelled"] = Counter(factory, "AutoReloadCanceledAttacks") - cancelled;
                    row["reloadResult"] = reload?.Result.ToString();
                    row["after"] = ItemProof(item);
                    row["rolls"] = DischargesSince(start, actor, item, command);
                    row["stockAfter"] = stock.Counts();
                    row["usesAfter"] = chemist ? Uses(actor) : 0;
                    Expect((int)row["misfire"] == 1 && (string)row["before"]["condition"] == "Broken" &&
                        (int)row["before"]["loadedRounds"] == 0 && (bool)row["alternative"] == limb &&
                        (bool)row["ready"] && (bool)row["handled"] && (bool)row["accepted"] &&
                        (long)row["resumed"] == 1 && (long)row["cancelled"] == 0 &&
                        (string)row["reloadResult"] == "Success" && row["rolls"].Count() == 1 &&
                        (bool)row["rolls"][0]["bound"] && (string)row["rolls"][0]["targetId"] == target.UniqueId &&
                        (string)row["rolls"][0]["receipt"] == (chemist ? "live/1/0" : "ordinary/1/0") &&
                        (int)row["stock"]["paperCartridges"] == 1 && (int)row["stockAfter"]["paperCartridges"] == 0 &&
                        (int)row["uses"] - (int)row["usesAfter"] == (chemist ? 1 : 0) &&
                        (int)row["after"]["loadedRounds"] == 0, key + " accepted continuation");
                }
                finally
                {
                    CancelNatural();
                    actor.Commands.InterruptAll(true);
                    if (index >= 0) actor.Body.RemoveAdditionalLimb(index);
                    if (chemist) Toggle(actor).IsOn = false;
                }
            }
            actor.AutoUseAbility = null;
            PaperMode(actor, false);
        }

        private IEnumerable<object> PaidHandOrders(UnitEntityData actor, UnitEntityData target,
            AmmunitionScope stock, JObject rows, bool chemist)
        {
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            var set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var pool = (BlueprintAbilityResource)Member(set, "Resource");
            string prefix = chemist ? "chemist-" : "gunslinger-";
            if (chemist)
            {
                var proof = new JObject();
                rows["pure"] = proof;
                actor.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(Firearm("Pistol")));
                stock.Exactly(0, 0, 2);
                PaperMode(actor, true);
                AutoUseReload(actor);
                proof["class"] = ClassGrant17(actor);
                proof["handling"] = Holster17(actor, actor.Body.PrimaryHand.MaybeWeapon);
                proof["free"] = Free17(actor, actor.Body.PrimaryHand.MaybeWeapon);
                proof["main"] = ItemProof(actor.Body.PrimaryHand.MaybeWeapon);
                proof["off"] = ItemProof(actor.Body.SecondaryHand.MaybeWeapon);
                Expect(!(bool)proof["class"] && !(bool)proof["handling"] && !(bool)proof["free"], "pure class gained free handling");
                actor.Body.SecondaryHand.RemoveItem(false);
                actor.AutoUseAbility = null;
                var choices = new JObject();
                rows["multiclass"] = choices;
                LevelWith(actor, Blueprint<BlueprintCharacterClass>("class"), 1, new Pick[0], choices, true);
            }
            actor.IsBrainActive = false;
            HandlingFeats(actor);
            if (!actor.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolChoice)))
                AddFeat(actor, RapidReloadPistolChoice);
            var next = chemist ? Toggle(actor) : null;
            Fight(actor, target);
            var modes = new List<string>();
            if (chemist) modes.AddRange(new[] { "twoPaid", "autoPaid", "ordinary", "spent", "fastPaid", "spentEnhanced" });
            modes.AddRange(new[] { "both", "single", "dry", "wrecked", "grit", "regain" });
            foreach (string mode in modes)
            {
                if (mode == "fastPaid") actor.Descriptor.AddFact((BlueprintFeature)Member(set, "FastOrdnance"));
                bool spent = mode.StartsWith("spent", StringComparison.Ordinal);
                bool empty = spent || mode == "autoPaid";
                bool inactive = mode == "dry" || mode == "wrecked";
                bool single = mode == "single";
                bool ordinary = inactive || single || mode == "both" || mode == "grit" || mode == "regain";
                if (mode == "wrecked") AddFeat(actor, ImprovedTwoWeaponFightingFeat);
                bool reverseStates = empty || inactive || mode == "ordinary";
                foreach (bool reverse in reverseStates ? new[] { false, true } : new[] { false })
                {
                    string key = prefix + mode + (reverse ? "-reverse" : "-normal");
                    var row = new JObject { ["actor"] = actor.UniqueId, ["target"] = target.UniqueId };
                    rows[key] = row;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    Game.Instance.IsPaused = true;
                    actor.Commands.InterruptAll(true);
                    actor.AutoUseAbility = null;
                    if (chemist) actor.Descriptor.Resources.Restore(pool);
                    actor.Descriptor.Resources.Restore(grit);
                    if (chemist && FullAttackArm(actor) != null) FullAttackArm(actor).IsOn = false;
                    if (next != null) next.IsOn = false;
                    PaperMode(actor, true);
                    if (actor.Body.SecondaryHand.MaybeItem != null) actor.Body.SecondaryHand.RemoveItem(false);
                    actor.Body.PrimaryHand.RemoveItem(false);
                    var main = new ItemEntityWeapon(Firearm("Pistol"));
                    var off = new ItemEntityWeapon(Firearm("Pistol"));
                    actor.Body.PrimaryHand.InsertItem(main);
                    actor.Body.SecondaryHand.InsertItem(off);
                    // Refresh removes the fact on unequip. Each equipment set
                    // needs its own selector, obtained after both insertions.
                    var selector = SelectionToggle(actor);
                    row["hasSelector"] = selector != null;
                    if (selector == null)
                    {
                        Expect(false, key + " missing dual selector after equipping");
                        continue;
                    }
                    SetState(main, EmptyNormal());
                    SetState(off, EmptyNormal());
                    stock.Exactly(0, 0, 5);
                    bool openOff = reverse && empty;
                    if (spent)
                    {
                        selector.IsOn = openOff;
                        next.IsOn = true;
                        row["priorLoad"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                        next.IsOn = false;
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor, target, openOff ? off : main, 0)); }
                        finally { CancelNatural(); }
                    }
                    string setup = inactive ? (mode == "dry" ? "EO" : "WO") :
                        mode == "grit" ? "EE" : mode == "regain" ? "OE" : ordinary ? "OO" :
                        mode == "ordinary" ? "OP" : empty ? "EP" : "PP";
                    if (reverse) setup = new string(setup.Reverse().ToArray());
                    row["setup"] = setup;
                    for (int i = 0; i < 2; i++)
                    {
                        var item = i == 0 ? main : off;
                        if (setup[i] == 'W') SetState(item, WreckedEmpty());
                        if (setup[i] == 'P' || setup[i] == 'O')
                        {
                            selector.IsOn = i == 1;
                            if (next != null) next.IsOn = setup[i] == 'P';
                            row["load" + i] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                            if (next != null) next.IsOn = false;
                        }
                    }
                    selector.IsOn = false;
                    AutoUseReload(actor);
                    if (mode == "spentEnhanced") FullAttackArm(actor).IsOn = true;
                    else if (next != null) next.IsOn = empty;
                    int spare = empty || mode == "wrecked" ? 1 : mode == "grit" || mode == "regain" ? 2 : 0;
                    stock.Exactly(0, 0, spare);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                    if (mode == "grit" || mode == "regain")
                    {
                        actor.Descriptor.Resources.Spend(grit, Grit(actor));
                        row["zeroCursor"] = Cursor17(row, "zeroCursor");
                        row["zeroGrit"] = Grit(actor);
                        row["zeroFree"] = Free17(actor, off);
                        if (mode == "grit")
                        {
                            object[] args = { actor, null };
                            row["factoryZero"] = (bool)Product(DualType17).GetMethods(Any)
                                .Single(m => m.Name == "MayConstructAttack" && m.GetParameters().Length == 2).Invoke(null, args);
                            Expect(!(bool)row["factoryZero"], key + " impossible factory");
                            actor.Descriptor.Resources.Restore(grit, 1);
                        }
                        Expect((int)row["zeroGrit"] == 0 && !(bool)row["zeroFree"] &&
                            ((string)row["zeroCursor"] ?? "").StartsWith(mode == "grit" ? "×0 " : "1 shot "),
                            key + " cannot promise future recovery");
                    }
                    row["primary"] = ItemProof(main);
                    row["secondary"] = ItemProof(off);
                    row["class"] = ClassGrant17(actor);
                    row["grit"] = Grit(actor);
                    row["handling"] = Holster17(actor, off) && Holster17(actor, main);
                    row["auto"] = actor.AutoUseAbility != null &&
                        ReferenceEquals(actor.AutoUseAbility.Blueprint, ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                    row["paper"] = (bool)Member(actor.Descriptor.ActivatableAbilities.RawFacts.First(a =>
                        a.Blueprint == (Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)
                            Member(ProductStatic(Bootstrap, "PaperCartridgeMode"), "Ability")), "IsOn");
                    row["freeMain"] = Free17(actor, main);
                    row["freeOff"] = Free17(actor, off);
                    row["light"] = off.Blueprint.IsLight;
                    row["allowance"] = chemist && UsedAllowance(actor);
                    row["uses"] = chemist ? Uses(actor) : 0;
                    row["stock"] = stock.Counts();
                    row["cursor"] = Cursor17(row, "cursor");
                    var before = Order17(actor);
                    row["beforeOrder"] = before;
                    foreach (var step in before)
                        step["base"] = Base17(actor, target, (string)step["hand"] == "primary" ? main : off, (int)step["penalty"]);
                    bool occupied = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, main) &&
                        ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, off);
                    bool Matches(JToken p, char c) => (int)p["loadedRounds"] == (c == 'P' || c == 'O' ? 1 : 0) &&
                        (string)p["layerStatus"] == (c == 'P' ? "Present" : "Absent") &&
                        (string)p["condition"] == (c == 'W' ? "Wrecked" : "Normal");
                    bool ready = occupied && (bool)row["class"] && (bool)row["paper"] && (bool)row["auto"] &&
                        ((int)row["grit"] > 0) == (mode != "regain") && (bool)row["handling"] == (mode != "regain") &&
                        (!empty || ((bool)row[openOff ? "freeOff" : "freeMain"] &&
                            (mode == "spentEnhanced" ? FullAttackArm(actor).IsOn : next.IsOn))) &&
                        (bool)row["allowance"] == spent && Matches(row["primary"], setup[0]) &&
                        Matches(row["secondary"], setup[1]) && before.Count >= 3 &&
                        (string)before[0]["hand"] == "primary" && (string)before[1]["hand"] == "secondary" &&
                        (string)before[2]["hand"] == "primary";
                    Expect(ready, key + " prerequisites");
                    if (!ready) continue;
                    if (mode == "autoPaid" && !reverse)
                    {
                        actor.Descriptor.Resources.Spend(pool, Math.Max(0, Uses(actor) - 1));
                        row["uses"] = Uses(actor);
                    }
                    int start = observer.Shots.Count;
                    long withheld = Counter(DualType17, "PenaltiesWithheld");
                    QueueNatural(19);
                    UnitAttack order;
                    if (single)
                    {
                        order = new UnitAttack(target) { IsSingleAttack = true };
                        actor.Commands.Run(order);
                    }
                    else
                    {
                        row["handled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                        order = actor.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => !c.IsFinished);
                    }
                    row["commandId"] = order == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(order);
                    Game.Instance.IsPaused = false;
                    double began = Now();
                    int seen = start;
                    yield return Until(key, () =>
                    {
                        if (order == null) order = actor.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => !c.IsFinished);
                        if (observer.Shots.Count > seen) { seen = observer.Shots.Count; QueueNatural(19); }
                        return order != null && order.IsFinished || Now() - began > 12;
                    }, 90);
                    CancelNatural();
                    Game.Instance.IsPaused = true;
                    row["commandId"] = order == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(order);
                    Plan17(order, row);
                    Rolls17(actor, order, main, off, start, row);
                    row["result"] = order?.Result.ToString();
                    row["full"] = order?.IsFullAttack;
                    row["withheldPenalties"] = Counter(DualType17, "PenaltiesWithheld") - withheld;
                    row["usesAfter"] = chemist ? Uses(actor) : 0;
                    row["stockAfter"] = stock.Counts();
                    row["mainAfter"] = ItemProof(main);
                    row["offAfter"] = ItemProof(off);
                    row["gritAfter"] = Grit(actor);
                    int expected = spent || mode == "twoPaid" || mode == "autoPaid" && !reverse ||
                        mode == "dry" || single || mode == "regain" ? 1 : 2;
                    bool claim = !single && (inactive ? !reverse : spent ? reverse :
                        mode == "regain" || expected == 2);
                    if (single)
                    {
                        var roll = row["rolls"].First;
                        Expect((bool?)row["full"] == false && (int)row["allRolls"] == 1 &&
                            (bool?)roll?["bound"] == true && (int?)roll["twf"] == 0 &&
                            (int?)roll["bonus"] == (int)before[0]["base"] && (string)roll["targetId"] == target.UniqueId,
                            key + " true single");
                    }
                    else
                    {
                        row["numerical"] = ValidHand17(row, expected, claim);
                        Expect((bool?)row["handled"] == true && (string)row["result"] == "Success" &&
                            (bool)row["numerical"], key + " order, numerical bonus or count");
                        Expect(((string)row["cursor"] ?? "").StartsWith(expected == 2 ? "×2 " : "1 shot ", StringComparison.Ordinal),
                            key + " cursor");
                    }
                    if (mode == "autoPaid" && reverse)
                        Expect(row["retained"] is JArray && row["retained"].Values<int>().SequenceEqual(new[] { 0, 1, 2 }) &&
                            row["contingent"].Values<int>().SequenceEqual(new[] { 2 }) &&
                            row["skipped"].Values<int>().SequenceEqual(new[] { 2 }), key + " missing scarce-stock step");
                    int buys = mode == "autoPaid" && !reverse ? 1 : 0;
                    if (buys == 1) Expect(!next.IsOn && (int)row["usesAfter"] == 0, key + " exhausted preference");
                    Expect((int)row["uses"] - (int)row["usesAfter"] == buys &&
                        (int)row["stockAfter"]["paperCartridges"] == (mode == "regain" ? spare : 0),
                        key + " supply or ordnance debit");
                    if (spent)
                    {
                        // Explicit future preparation remains legal with today's
                        // allowance spent. Interrupt the first cast before commit.
                        stock.Exactly(0, 0, 1);
                        selector.IsOn = openOff;
                        actor.AutoUseAbility = null;
                        var ability = (Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)
                            ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                        var emptyItem = openOff ? off : main;
                        int balance = Uses(actor);
                        foreach (bool cancelled in new[] { true, false })
                        {
                            var prep = new JObject { ["allowance"] = UsedAllowance(actor), ["uses"] = Uses(actor) };
                            row[cancelled ? "cancel" : "manual"] = prep;
                            prep["basicArmed"] = next.IsOn;
                            prep["fullArmed"] = FullAttackArm(actor)?.IsOn;
                            foreach (var w in ReloadByCommand(actor, ability, prep, cancelled)) yield return w;
                            prep["item"] = ItemProof(emptyItem);
                            prep["usesAfter"] = Uses(actor);
                            prep["stock"] = stock.Counts();
                            Expect((bool)prep["allowance"] && (bool?)prep["acted"] == !cancelled &&
                                (int)prep["usesAfter"] == balance - (cancelled ? 0 : 1) &&
                                (int)prep["stock"]["paperCartridges"] == (cancelled ? 1 : 0) &&
                                (string)prep["item"]["layerStatus"] == (cancelled ? "Absent" : "Present"),
                                key + " explicit preparation " + cancelled);
                        }
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        string slot = i == 0 ? "primary" : "secondary";
                        var prior = row[slot];
                        var after = row[i == 0 ? "mainAfter" : "offAfter"];
                        bool kept = setup[i] == 'P' && (spent || expected == 1 && i == 1);
                        var receipts = row["rolls"].Where(r => (string)r["hand"] == slot).OrderBy(r => (int)r["ordinal"]).ToArray();
                        int count = single || mode == "regain" ? (i == 0 ? 1 : 0) : inactive ?
                            (setup[i] == 'O' ? expected : 0) : kept ? 0 : 1;
                        Expect((int)prior["instanceHash"] == (int)after["instanceHash"] && receipts.Length == count &&
                            (int)after["loadedRounds"] == (kept || single && i == 1 ? 1 : 0) &&
                            (!kept || (string)prior["record"] == (string)after["record"] &&
                                (long)prior["deadlineTicks"] == (long)after["deadlineTicks"]) &&
                            receipts.Select((r, j) => (string)r["receipt"] ==
                                (j == 0 && (setup[i] == 'P' || buys == 1 && i == 0) ? "live/1/0" : "ordinary/1/0")).All(x => x),
                            key + " exact slot " + slot);
                    }
                }
            }
        }
    }
}
