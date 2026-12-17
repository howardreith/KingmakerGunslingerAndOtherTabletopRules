using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Unsaved combat fixtures only. Neutral prologue guests are outside PartyCharacters and
        // were striking the one-hit witness before the observed command in 053904Z.
        private static JArray IsolateAttackWitnesses(params UnitEntityData[] keep)
        {
            var isolated = new JArray();
            foreach (var unit in Game.Instance.State.Units.Where(u => u != null && u.IsInGame &&
                u.Descriptor != null && !keep.Contains(u) &&
                (u.Position - keep[0].Position).sqrMagnitude < 45f * 45f).ToArray())
            {
                unit.IsBrainActive = false;
                unit.Commands.InterruptAll(true);
                unit.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.CantAct);
                isolated.Add(new JObject { ["unit"] = unit.Blueprint.name, ["id"] = unit.UniqueId });
            }
            return isolated;
        }

        private IEnumerator<object> GunChemistCombinedAttacks()
        {
            Game.Instance.IsPaused = true;
            var chemist = BoundaryChemist(out var primary, out var resource, out var next, true);
            var target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            var rows = new JObject();
            Record["combined"] = rows;
            rows["otherBrainsDisabled"] = IsolateAttackWitnesses(chemist, target);
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(30, 30, 30);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                PrepareLoad(chemist, primary, resource, next, false);
                foreach (object wait in FireHeld(chemist, target, rows, "warmup")) yield return wait;
                foreach (string mode in new[] { "spentOrdinary", "freeOrdinary", "freeLive", "spentPaid" })
                {
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    Game.Instance.IsPaused = true;
                    // Both preferences persist across orders. Set the preload
                    // policy before touching the item, independently of attack intent.
                    FullAttackArm(chemist).IsOn = false;
                    next.IsOn = false;
                    bool spent = mode.StartsWith("spent");
                    // The protected round must predate the separate allowance shot.
                    var row = new JObject();
                    rows[mode] = row;
                    bool paid = mode == "freeLive" || mode == "spentPaid";
                    if (mode=="spentPaid")
                    {
                        var donor=new ItemEntityWeapon(Firearm("Pistol"));
                        PrepareLoad(chemist,primary,resource,next,true);
                        row["protected"]=ItemProof(primary);
                        int prior=Uses(chemist);
                        foreach(var w in EligiblePreparation(chemist,row,"donorWindow"))yield return w;
                        var slot=chemist.Body.PrimaryHand;
                        slot.RemoveItem(false);
                        slot.InsertItem(donor);
                        SetState(donor,EmptyNormal());
                        next.IsOn=true;
                        row["donor"]=ProductReload(chemist,Ammo("BlackPowder"),Ammo("LeadBall"));
                        next.IsOn=false;
                        row["donorPaid"]=ItemProof(donor);
                        Expect(LivePreparation(row["protected"]) && LivePreparation(row["donorPaid"]) &&
                            Uses(chemist)==prior-1 && ReferenceEquals(slot.MaybeWeapon,donor),"independent paid donor");
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(chemist,target,donor,0)); }
                        finally { CancelNatural(); }
                        slot.RemoveItem(false);
                        slot.InsertItem(primary);
                        Expect(SamePaid22(row["protected"],ItemProof(primary)), "donor changed the protected round");
                    }
                    else
                    {
                        if(spent)
                        {
                            PrepareLoad(chemist, primary, resource, next, true);
                            QueueNatural(19);
                            try { Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(chemist,target,primary,0)); }
                            finally { CancelNatural(); }
                        }
                        SetState(primary, EmptyNormal());
                        next.IsOn=paid;
                        row["reload"]=ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    }
                    row["spentAtStart"]=UsedAllowance(chemist);
                    row["prepared"]=ItemProof(primary);
                    if ((string)row["prepared"]["layerStatus"] != (paid ? "Present" : "Absent") ||
                        (int)row["prepared"]["loadedRounds"] != 1)
                    {
                        Expect(false, mode + " wrong preload");
                        continue;
                    }
                    next.IsOn = false;
                    FullAttackArm(chemist).IsOn = true;
                    Game.Instance.IsPaused = false;
                    foreach (object wait in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true },
                        row, ammo, new[] { primary })) yield return wait;
                    row["markerAfter"] = UsedAllowance(chemist);
                    Expect((bool)row["spentAtStart"] == spent && (bool)row["armAfter"], mode + ": spent marker or arm");
                    if (mode == "spentPaid")
                    {
                        row["liveBefore"] = row["itemsBefore"][0];
                        row["liveAfter"] = row["itemsAfter"][0];
                        Expect(Kept(row, "live") && (long)row["liveDischarges"] == 0 && (int)row["usesSpent"] == 0,
                            "explicit paid preload lost after unrelated use");
                        continue;
                    }
                    int cost = spent ? 0 : 1;
                    Expect((int)row["attackRolls"] == 2 && (long)row["fullAttackInfusions"] == cost &&
                        (long)row["liveDischarges"] == (mode == "freeLive" ? 2 : cost) &&
                        (int)row["usesSpent"] == cost && (long)row["chainsOpened"] == cost &&
                        (long)row["withheld"] == 0 && (int)row["itemsAfter"][0]["loadedRounds"] == 0 &&
                        (bool)row["markerAfter"], mode + ": incorrect repeat, reload, marker or debit");
                }

                // Require actual Quick Draw and Gun Twirling on the actor, then use the reload service
                // with both exact items still held. No stowing, free hand or Lightning injection.
                var choices = new JObject();
                LevelWith(chemist, Blueprint<BlueprintCharacterClass>("class"), 1, new Pick[0], choices, true);
                HandlingFeats(chemist);
                AddFeat(chemist, TwoWeaponFightingFeat);
                AddFeat(chemist, ImprovedTwoWeaponFightingFeat);
                chemist.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"));
                var quick = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ??
                    ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
                rows["quickDraw"] = chemist.Descriptor.HasFact(quick);
                rows["quickDrawId"] = quick.AssetGuid;
                rows["gunTwirling"] = chemist.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(GunTwirlingFeat));
                rows["grit"] = Grit(chemist);
                Expect((bool)rows["quickDraw"] && (bool)rows["gunTwirling"] && Grit(chemist) > 0, "two-hand feat path absent");
                var secondary = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.SecondaryHand.InsertItem(secondary);
                var selector = SelectionToggle(chemist);
                var at = target.Position;
                foreach (string mode in new[] { "consciousOff", "consciousOn", "lossOff", "lossOn", "replacement", "ordinaryReplacement" })
                {
                    bool ordinary = mode == "ordinaryReplacement";
                    bool falls = mode.StartsWith("loss") || mode == "replacement" || ordinary;
                    bool armed = mode.EndsWith("On") || mode == "replacement";
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    target.Position = mode.StartsWith("loss") ? chemist.Position - chemist.OrientationDirection * 40f : at;
                    var victim = falls ? Killable(chemist, at + chemist.OrientationDirection * -0.7f) : target;
                    yield return GameSeconds(0.5);
                    Game.Instance.IsPaused = true;
                    var row = new JObject();
                    rows[mode] = row;
                    if (falls)
                    {
                        if (!ordinary) victim.Descriptor.Stats.Constitution.BaseValue = 100;
                        row["victim"] = ArmKillable(victim);
                    }
                    observer.Units.Add(victim);
                    int firstPacket = observer.Damage.Count;
                    row["unconsciousAtStart"] = victim.Descriptor.State.IsUnconscious;
                    row["target"] = victim.UniqueId;
                    chemist.Descriptor.Resources.Restore(resource);
                    FullAttackArm(chemist).IsOn = false;
                    next.IsOn = false;
                    ammo.Exactly(4, 4, 4);
                    int preparationBalance=Uses(chemist);
                    row["preparationBalance"]=preparationBalance;
                    foreach (bool off in new[] { false, true })
                    {
                        if(!ordinary)foreach(var w in EligiblePreparation(chemist,row,off?"offWindow":"mainWindow"))yield return w;
                        SetState(off ? secondary : primary, EmptyNormal());
                        selector.IsOn = off;
                        next.IsOn = !ordinary;
                        row[off ? "off" : "main"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    }
                    selector.IsOn = false;
                    next.IsOn = false;
                    var prepared = new JArray(ItemProof(primary), ItemProof(secondary));
                    row["prepared"] = prepared;
                    row["afterPreparation"]=Uses(chemist);
                    row["preparationStock"]=ammo.Counts();
                    Expect(Hands22(chemist,primary,secondary) && Uses(chemist)==preparationBalance-(ordinary?0:2) &&
                        (int)row["preparationStock"]["paperCartridges"]==2 && (ordinary || prepared.All(LivePreparation)),
                        mode+" exact preload identity, cost and lifetime");
                    if (prepared.Any(p => (string)p["layerStatus"] != (ordinary ? "Absent" : "Present") ||
                        (int)p["loadedRounds"] != 1))
                    {
                        Expect(false, mode + " wrong dual preloads");
                        if (falls) victim.Position = chemist.Position - chemist.OrientationDirection * 50f;
                        continue;
                    }
                    ammo.Exactly(0, 0, 0);
                    FullAttackArm(chemist).IsOn = armed;
                    Game.Instance.IsPaused = false;
                    int shotStart=observer.Shots.Count;
                    var command = new UnitAttack(victim) { ForceFullAttack = true };
                    foreach (object wait in BoundaryAttack(chemist, command,
                        row, ammo, new[] { primary, secondary })) yield return wait;
                    Plan17(command, row);
                    row["paidSequence"]=new JArray(new[]{primary,secondary}.SelectMany(item=>
                        DischargesSince(shotStart,chemist,item,command,true)).OrderBy(x=>(int)x["ordinal"]));
                    row["replacement"] = target.UniqueId;
                    row["targetDamage"] = new JArray(observer.Damage.Skip(firstPacket)
                        .Where(x => (string)x["targetId"] == victim.UniqueId));
                    row["unconsciousAfter"] = victim.Descriptor.State.IsUnconscious;
                    row["deadAfter"] = victim.Descriptor.State.IsDead;
                    if (ordinary)
                    {
                        Expect(ValidReplacement19(row) && (bool?)row["leftOriginal"] == true && (int)row["attackRolls"] == 2 &&
                            RollTarget(row, 0) == victim.UniqueId && RollTarget(row, 1) == target.UniqueId &&
                            (long)row["sequenceBoundaries"] == 1 && (long)row["liveDischarges"] == 0 &&
                            (int)row["usesSpent"] == 0 && row["itemsAfter"].All(i => (int)i["loadedRounds"] == 0),
                            "ordinary replacement lost a legal native attack");
                        victim.Position = chemist.Position - chemist.OrientationDirection * 50f;
                        continue;
                    }
                    Expect(!(bool)row["unconsciousAtStart"] && (long)row["chainsOpened"] == 1 &&
                        (long)row["fullAttackArms"] == (armed ? 1 : 0) && (int)row["usesSpent"] == 0 && (bool)row["armAfter"] == armed &&
                        row["itemsBefore"].All(item => (string)item["layerStatus"] == "Present"), mode + ": two paid preloads or command missing");
                    if (falls)
                    {
                        row["liveBefore"] = row["itemsBefore"][1];
                        row["liveAfter"] = row["itemsAfter"][1];
                        bool replace=mode=="replacement";
                        Expect(PaidHandBoundary293(row,replace),mode+" bound delivery or offhand preservation");
                        victim.Position = chemist.Position - chemist.OrientationDirection * 50f;
                        if(mode=="lossOn")
                        {
                            yield return GameSeconds(6.5);
                            target.Position=at;
                            var fresh = new JObject();
                            row["freshOrder"] = fresh;
                            foreach (object w in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true },
                                fresh, ammo, new[] { primary, secondary })) yield return w;
                            Expect((int)fresh["attackRolls"]==1 && RollTarget(fresh,0)==target.UniqueId &&
                                (long)fresh["liveDischarges"]==1 && (int)fresh["usesSpent"]==0 &&
                                (int)fresh["itemsAfter"][1]["loadedRounds"]==0 &&
                                SamePaid22(row["liveAfter"],fresh["itemsBefore"][1]),
                                "fresh order did not consume the preserved load");
                        }
                    }
                    else Expect((long)row["liveDischarges"] == 2 && (long)row["chainShots"] == 1 &&
                        row["itemsAfter"].All(item => (int)item["loadedRounds"] == 0), mode + ": valid repeat lost");
                }
                foreach (var wait in PendingBoundary19(chemist, primary, secondary, target, ammo, rows)) yield return wait;
            }
        }

        // SequenceBoundaries counts actual retargets. A falling unconscious can
        // leave the native command pointing at A, with no legal replacement.
        private static bool PaidHandBoundary293(JObject row,bool replace)
        {
            int n=replace?2:1;
            var a=(string)row["target"]; var b=(string)row["replacement"];
            var actor=(string)row["actorId"]; var command=(int?)row["commandHash"];
            var shots=row["commits"] as JArray;
            var effects=row["paidSequence"] as JArray;
            var before=row["itemsBefore"] as JArray;
            var after=row["itemsAfter"] as JArray;
            var damage=row["targetDamage"] as JArray;
            if(string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a==b || string.IsNullOrEmpty(actor) ||
                command==null || (string)row["originalTarget"]!=a || (bool?)row["unconsciousAtStart"]!=false ||
                (bool?)row["unconsciousAfter"]!=true || (bool?)row["deadAfter"]!=false ||
                (bool?)row["leftOriginal"]!=true || (int?)row["boundaryIndex"]!=1 ||
                (int?)row["sequenceBoundaries"]!=n-1 || (int?)row["usesSpent"]!=0 ||
                (int?)row["attackRolls"]!=n || (int?)row["liveDischarges"]!=n ||
                (int?)row["deliveries"]!=n || (int?)row["chainShots"]!=n-1 ||
                (bool?)row["finishedInTime"]!=true || shots?.Count!=n || effects?.Count!=n ||
                before?.Count!=2 || after?.Count!=2 || (row["prepared"] as JArray)?.Count!=2 ||
                (int?)before[0]["instanceHash"]==(int?)before[1]["instanceHash"] ||
                (int?)row["preparationBalance"]-(int?)row["afterPreparation"]!=2 ||
                damage==null || !damage.Any(x=>(int?)x["amount"]>0) ||
                damage.Any(x=>(string)x["sourceId"]!=actor || (string)x["targetId"]!=a))return false;
            for(int i=0;i<2;i++)
            {
                if(!SamePaid22(row["prepared"][i],before[i]) ||
                    (int?)after[i]["instanceHash"]!=(int?)before[i]["instanceHash"])return false;
                if(i>=n)break;
                var c=shots[i];var e=effects[i];string target=i==0?a:b;
                if((bool?)c["bound"]!=true || (bool?)e["bound"]!=true ||
                    (int?)c["command"]!=command || (int?)e["commandId"]!=command ||
                    (string)c["actor"]!=actor || (string)e["actorId"]!=actor ||
                    (int?)c["ordinal"]!=i || (int?)e["ordinal"]!=i ||
                    (int?)c["item"]!=(int?)before[i]["instanceHash"] || (int?)e["itemId"]!=(int?)c["item"] ||
                    (string)c["slot"]!=(i==0?"main":"off") || (string)e["hand"]!=(i==0?"primary":"secondary") ||
                    (string)c["target"]!=target || (string)e["targetId"]!=target ||
                    (string)c["result"]!="live/1/0" || (string)e["receipt"]!="live/1/0" ||
                    (int?)after[i]["loadedRounds"]!=0 || (long?)e["receiptId"]==null ||
                    (long?)e["receiptId"]!=(long?)c["receipt"] || (int?)e["rollId"]==null ||
                    (int?)e["rollId"]!=(int?)c["roll"] || (bool?)e["observed"]?["hit"]!=true ||
                    (bool?)e["delivered"]!=true || ((int?)e["applied"]??0)<=0 ||
                    (string)e["contact"]!="Fire/"+target+"/"+actor+"/0")return false;
            }
            string decision=(string)row["boundaryDecision"], selected=(string)row["boundaryTarget"];
            if(replace)return decision=="resolved" && selected==b && (string)row["targetAfter"]==b &&
                (long?)shots[0]["receipt"]<(long?)shots[1]["receipt"] && (int?)shots[0]["roll"]!=(int?)shots[1]["roll"];
            return SamePaid22(before[1],after[1]) && (selected==null || selected==a) &&
                (decision=="no-target" || (decision=="paid-repeat-denied" && selected==a && (string)row["targetAfter"]==a));
        }

        // Change only this disposable original target once the real handling reservation exists.
        // Neither the reaction, the replacement selector nor the command result is supplied here.
        private static UnitAttack pendingOrder19;
        private static JObject pendingRow19;
        private static object reservation19;
        // Frame polling alone could miss a commit and a discharge on the settlement tick.
        private static void ActionTime19(string kind, UnitEntityData actor)
        {
            if (pendingRow19 == null || pendingOrder19 == null || !ReferenceEquals(pendingOrder19.Executor, actor)) return;
            bool settled = reservation19 != null && (bool)Member(reservation19, "Resolved");
            if (settled && pendingRow19["settledFrame"] == null)
                pendingRow19["settledFrame"] = UnityEngine.Time.frameCount;
            ((JArray)pendingRow19["actions"]).Add(new JObject { ["kind"] = kind,
                ["frame"] = UnityEngine.Time.frameCount, ["afterSettlement"] = settled });
            if (!settled) pendingRow19["early"] = true;
        }
        private static void CommitTime19(UnitDescriptor __0) => ActionTime19("commit", __0.Unit);
        private sealed class ActorTime19 : Kingmaker.PubSubSystem.IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon>
        {
            public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon evt) => ActionTime19("attack", evt.Initiator);
            public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon evt) { }
        }

        private static void LoseTarget19(UnitAttack __0)
        {
            if (!ReferenceEquals(__0, pendingOrder19) || reservation19 != null || pendingRow19 == null) return;
            var state = Product(DualType17).GetMethod("PlanFor", Any).Invoke(null, new object[] { __0 });
            var pending = state == null ? null : Member(state, "Pending");
            if (pending == null) return;
            var ticket = Member(pending, "Ticket");
            if ((bool)Member(ticket, "Resolved") || (int)Member(ticket, "Reserved") != 1) return;
            reservation19 = ticket;
            pendingRow19["ticket"] = Id19(ticket);
            pendingRow19["reserved"] = (int)Member(ticket, "Reserved");
            var original = __0.Target;
            pendingRow19["outstandingAtLoss"] = true;
            pendingRow19["targetAtLoss"] = original.UniqueId;
            pendingRow19["lossFrame"] = UnityEngine.Time.frameCount;
            pendingRow19["itemAtLoss"] = ItemProof((ItemEntityWeapon)Member(pending, "Weapon"));
            original.Descriptor.Damage = original.Descriptor.Stats.HitPoints.ModifiedValue + 200;
            original.Position = __0.Executor.Position - __0.Executor.OrientationDirection * 60f;
        }

        private static bool ValidPaidReactionStart21(JObject start)
        {
            var main = start["main"];
            var off = start["off"];
            return (bool?)start["spent"] == true && (bool?)start["engaged"] == true &&
                (bool?)start["ready"] == true && (bool?)start["free"] == true &&
                (int?)start["paper"] == 1 && (int?)main?["loadedRounds"] == 0 &&
                (string)main?["layerStatus"] == "Absent" && (int?)off?["loadedRounds"] == 1 &&
                (string)off?["layerStatus"] == "Present" && (int?)main?["instanceHash"] != null &&
                (int?)off?["instanceHash"] != null && (int?)main["instanceHash"] != (int?)off["instanceHash"] &&
                (long?)off["deadlineTicks"] > (long?)off["observedTicks"];
        }

        private static bool Hands22(UnitEntityData actor, ItemEntityWeapon main, ItemEntityWeapon off) =>
            ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, main) &&
            ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, off);

        private static bool SamePaid22(JToken original, JToken item)
        {
            return original != null && item != null && (int?)original["instanceHash"] != null &&
                (int?)item["instanceHash"] == (int?)original["instanceHash"] &&
                (int?)item["loadedRounds"] == 1 && (string)item["loadedAmmunition"] == "kmg.ammunition.paper-cartridge" &&
                (string)item["layerStatus"] == "Present" && !string.IsNullOrWhiteSpace((string)item["record"]) &&
                (string)item["record"] == (string)original["record"] &&
                (long?)item["deadlineTicks"] == (long?)original["deadlineTicks"] &&
                (long?)item["deadlineTicks"] > (long?)item["observedTicks"];
        }

        private static bool ReadyPaid22(JObject row)
        {
            var start = row["paidStart"] as JObject;
            var pair = row["beforeSpend"] as JArray;
            return start != null && pair != null && pair.Count == 2 && ValidPaidReactionStart21(start) &&
                (bool?)row["heldBeforeSpend"] == true && (bool?)start["held"] == true &&
                (bool?)start["engagedByFoe"] == true && (bool?)start["threatens"] == true &&
                (int?)start["budget"] == 1 && (bool?)start["canAct"] == true &&
                (string)start["foe"] != null && (string)start["foe"] == (string)row["foe"] &&
                (string)row["allowanceTarget"] != null && (string)row["allowanceTarget"] != (string)row["foe"] &&
                (string)row["allowanceTarget"] != (string)row["victimId"] &&
                (int?)pair[0]["instanceHash"] == (int?)start["main"]["instanceHash"] &&
                SamePaid22(pair[1], pair[1]) && SamePaid22(pair[1], start["off"]);
        }

        private static bool ValidPaidReaction22(JObject row)
        {
            if (!ReadyPaid22(row) || !(row["itemsBefore"] is JArray) || row["itemsBefore"].Count() != 2 ||
                !(row["itemsAfter"] is JArray) || row["itemsAfter"].Count() != 2 ||
                (bool?)row["heldAtIssue"] != true || (bool?)row["heldAtEnd"] != true ||
                (bool?)row["spent"] != true || (bool?)row["finishedInTime"] != true ||
                (bool?)row["isFullAttack"] != true || (int?)row["usesSpent"] != 0 ||
                (long?)row["liveDischarges"] != 0 || (int?)row["reactionRolls"] != 1 ||
                (bool?)row["pendingCancelled"] != true || (bool?)row["settled"] != true ||
                (bool?)row["outstandingAtLoss"] != true || (bool?)row["early"] != false ||
                (int?)row["ticket"] == null || (int?)row["ticket"] == 0 || (int?)row["reserved"] != 1 ||
                (int?)row["lossFrame"] == null || (int?)row["settledFrame"] == null ||
                (int?)row["lossFrame"] >= (int?)row["settledFrame"] ||
                (string)row["originalTarget"] == null || (string)row["targetAtLoss"] != (string)row["originalTarget"] ||
                (string)row["originalTarget"] != (string)row["victimId"] ||
                (string)row["originalTarget"] == (string)row["foe"] ||
                (int?)row["ammunitionBefore"]?["paperCartridges"] != 1 ||
                (int?)row["ammunitionAfter"]?["paperCartridges"] != 0 ||
                (int?)row["attackRolls"] != 1 || !(row["commits"] is JArray) || row["commits"].Count() != 1 ||
                !(row["actions"] is JArray) || row["actions"].Count() != 2 ||
                (string)row["actions"][0]["kind"] != "commit" || (string)row["actions"][1]["kind"] != "attack" ||
                row["actions"].Any(x => (bool?)x["afterSettlement"] != true ||
                    !((int?)x["frame"] >= (int?)row["settledFrame"])) ||
                !(row["reactions"] is JArray) || row["reactions"].Count() != 1 ||
                (string)row["reactions"][0]["outcome"] != "Taken" ||
                (string)row["reactions"][0]["foe"] != (string)row["foe"] ||
                (string)row["reactions"][0]["target"] != (string)row["actorId"]) return false;
            var original = row["beforeSpend"][1];
            var main = row["itemsBefore"][0];
            var hit = row["commits"][0];
            return SamePaid22(original, row["itemsBefore"][1]) && SamePaid22(original, row["itemsAfter"][1]) &&
                (int?)main["instanceHash"] == (int?)row["paidStart"]["main"]["instanceHash"] &&
                (int?)main["instanceHash"] == (int?)row["itemAtLoss"]?["instanceHash"] &&
                (int?)main["instanceHash"] == (int?)row["itemsAfter"][0]["instanceHash"] &&
                (int?)main["loadedRounds"] == 0 && (int?)row["itemsAfter"][0]["loadedRounds"] == 0 &&
                (bool?)hit["bound"] == true && (long?)hit["receipt"] > 0 && (int?)hit["ordinal"] == 0 &&
                (long?)hit["receipt"] == (long?)row["mainReceipt"] &&
                (int?)hit["roll"] != null && (int?)hit["roll"] != 0 &&
                (string)hit["slot"] == "main" && (int?)hit["item"] == (int?)main["instanceHash"] &&
                (string)hit["result"] == "ordinary/1/0" && (string)hit["target"] == (string)row["foe"] &&
                (string)row["actorId"] != null && (string)hit["actor"] == (string)row["actorId"] &&
                (int?)row["commandHash"] != null && (int?)hit["command"] == (int?)row["commandHash"];
        }

        private IEnumerable<object> PendingBoundary19(UnitEntityData chemist, ItemEntityWeapon first, ItemEntityWeapon second,
            UnitEntityData distant, AmmunitionScope ammo, JObject rows)
        {
            distant.Position = chemist.Position - chemist.OrientationDirection * 70f;
            var probe = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.Reservation19");
            var postpone = Product(DualType17).GetMethod("Postpone", Any);
            var commit = Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime").GetMethods(Any)
                .Single(m => m.Name == "Commit" && m.GetParameters().Length == 7);
            try
            {
                probe.Patch(postpone, null, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("LoseTarget19", Any)));
                probe.Patch(commit, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("CommitTime19", Any)));
                foreach (string mode in new[] { "survive", "paid", "disable" })
                {
                    bool disable = mode == "disable", paid = mode == "paid";
                    Game.Instance.IsPaused = true;
                    var row = new JObject();
                    rows["reaction-" + mode] = row;
                    var actor = disable ? Gunslinger("ReactionWitness19", Near(4f, -4f), 7, 20) : chemist;
                    var main = first;
                    var off = second;
                    if (disable)
                    {
                        actor.IsBrainActive = false;
                        actor.Stats.AdditionalAttackBonus.BaseValue = 100;
                        observer.Shooters.Add(actor);
                        main = Equip(actor, Firearm("Pistol"));
                        off = new ItemEntityWeapon(Firearm("Pistol"));
                        actor.Body.SecondaryHand.InsertItem(off);
                        HandlingFeats(actor);
                        AddFeat(actor, RapidReloadPistolChoice);
                        AddFeat(actor, TwoWeaponFightingFeat);
                    }
                    else
                    {
                        FullAttackArm(actor).IsOn = false;
                        Toggle(actor).IsOn = false;
                    }
                    var victim = Killable(actor, actor.Position + actor.OrientationDirection * 5f);
                    var foe = paid ? null : ThreateningFoe(actor, actor.Position + UnityEngine.Vector3.right * 1.25f, false);
                    actor.Commands.InterruptAll(true);
                    actor.AutoUseAbility = null;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    if (!paid)
                        foreach (var wait in Engage(actor, foe)) yield return wait;
                    Game.Instance.IsPaused = true;
                    Fight(actor, victim);
                    ArmKillable(victim);
                    SetState(main, EmptyNormal());
                    SetState(off, EmptyNormal());
                    PaperMode(actor, true);
                    if (paid)
                    {
                        // Preload before the reacting foe exists. Establish its engagement
                        // before starting the allowance clock, and never attack that foe in setup.
                        ammo.Exactly(0, 0, 2);
                        var select = SelectionToggle(actor);
                        var pool = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
                        actor.Descriptor.Resources.Restore(pool);
                        Toggle(actor).IsOn = true;
                        select.IsOn = true;
                        int initial=Uses(actor);
                        row["paidLoad"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                        row["offFirst"]=ItemProof(off);
                        foreach(var w in EligiblePreparation(actor,row,"mainWindow"))yield return w;
                        select.IsOn = false;
                        row["firstLoad"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                        Expect(Uses(actor)==initial-2 && SamePaid22(row["offFirst"],ItemProof(off)) &&
                            LivePreparation(ItemProof(main)), "two paid reaction preparations");
                        Toggle(actor).IsOn = false;
                        foe = ThreateningFoe(actor, actor.Position + UnityEngine.Vector3.right * 1.25f, false);
                        distant.Position = actor.Position - actor.OrientationDirection * 5f;
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(0.5);
                        foreach (var wait in Engage(actor, foe)) yield return wait;
                        Game.Instance.IsPaused = true;
                        row["allowanceTarget"] = distant.UniqueId;
                        row["beforeSpend"] = new JArray(ItemProof(main), ItemProof(off));
                        row["heldBeforeSpend"] = Hands22(actor, main, off);
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(actor, distant, main, 0)); }
                        finally
                        {
                            CancelNatural();
                            distant.Position = actor.Position - actor.OrientationDirection * 70f;
                        }
                        row["spent"] = UsedAllowance(actor);
                    }
                    else SetRounds(off, true);
                    if (disable)
                    {
                        actor.Descriptor.State.Immortality.Release();
                        actor.Descriptor.Damage = Math.Max(0, actor.Descriptor.Stats.HitPoints.ModifiedValue - 1);
                    }
                    else actor.Descriptor.Stats.HitPoints.AddModifier(500, (Kingmaker.Blueprints.GameLogicComponent)null,
                        Kingmaker.Enums.ModifierDescriptor.None);
                    AutoUseReload(actor);
                    ammo.Exactly(0,0,1);
                    foe.CombatState.AttackOfOpportunityCount = 1;
                    row["foe"] = foe.UniqueId;
                    row["victimId"] = victim.UniqueId;
                    row["free"] = Free17(actor, main);
                    if (paid)
                    {
                        var start = new JObject
                        {
                            ["spent"] = UsedAllowance(actor), ["engaged"] = actor.CombatState.IsEngaged,
                            ["held"] = Hands22(actor, main, off), ["foe"] = foe.UniqueId,
                            ["engagedByFoe"] = actor.CombatState.EngagedBy.Contains(foe),
                            ["threatens"] = Kingmaker.Controllers.Combat.UnitEngagementExtension.IsEngage(foe, actor),
                            ["budget"] = foe.CombatState.AttackOfOpportunityCount,
                            ["canAct"] = foe.Descriptor.State.CanAct,
                            ["ready"] = foe.CombatState.CanActInCombat, ["free"] = (bool)row["free"],
                            ["paper"] = (int)ammo.Counts()["paperCartridges"],
                            ["main"] = ItemProof(main), ["off"] = ItemProof(off)
                        };
                        row["paidStart"] = start;
                        if (!ReadyPaid22(row))
                        {
                            Expect(false, "paid pending reaction prerequisites missing");
                            actor.AutoUseAbility = null;
                            foreach (var unit in new[] { foe, victim })
                            {
                                RemoveWitness(unit);
                                observer.Units.Remove(unit);
                                spawned.Remove(unit);
                            }
                            continue;
                        }
                    }
                    var counter = new RollCounter { Attacker = foe, Target = actor };
                    var command = new UnitAttack(victim) { ForceFullAttack = true };
                    row["heldAtIssue"] = Hands22(actor, main, off);
                    pendingOrder19 = command;
                    pendingRow19 = row;
                    reservation19 = null;
                    int observed = observer.Shots.Count;
                    row["early"] = false;
                    row["actions"] = new JArray();
                    using (Kingmaker.PubSubSystem.EventBus.Subscribe(new ActorTime19()))
                    using (Kingmaker.PubSubSystem.EventBus.Subscribe(counter))
                    {
                        Game.Instance.IsPaused = false;
                        foreach (object w in BoundaryAttack(actor, command, row, ammo, new[] { main, off }, (cmd, sample) =>
                        {
                            if (reservation19 == null) return;
                            if ((bool)Member(reservation19, "Resolved"))
                            {
                                if (sample["settledFrame"] == null) sample["settledFrame"] = UnityEngine.Time.frameCount;
                                return;
                            }
                            sample["waiting"] = (int?)sample["waiting"] + 1 ?? 1;
                            if ((int)ammo.Counts()["paperCartridges"] != 1 || (int)ItemProof(main)["loadedRounds"] != 0 ||
                                observer.Shots.Skip(observed).Any(x => ReferenceEquals(x.Key.Initiator, actor))) sample["early"] = true;
                        })) yield return w;
                    }
                    pendingOrder19 = null;
                    pendingRow19 = null;
                    Game.Instance.IsPaused = true;
                    Plan17(command, row);
                    if (reservation19 != null)
                    {
                        var entries = ((System.Collections.IEnumerable)Member(reservation19, "Entries")).Cast<object>();
                        row["reactions"] = new JArray(entries.Select(entry => new JObject
                        {
                            ["foe"] = UnitName((UnitEntityData)Member(entry, "Foe")),
                            ["target"] = UnitName((UnitEntityData)Member(entry, "Target")),
                            ["outcome"] = Member(entry, "Outcome").ToString()
                        }));
                    }
                    row["reactionRolls"] = counter.Count;
                    row["settled"] = reservation19 != null && (bool)Member(reservation19, "Resolved");
                    row["canAct"] = actor.Descriptor.State.CanAct;
                    Expect((bool?)row["outstandingAtLoss"] == true && (bool)row["settled"] && !(bool)row["early"] &&
                        (bool)row["free"] && (disable ? !row["actions"].Any() :
                            row["actions"].Any(a => (string)a["kind"] == "commit") &&
                            row["actions"].Any(a => (string)a["kind"] == "attack")) &&
                        counter.Count == 1 && (string)row["targetAtLoss"] == victim.UniqueId &&
                        (string)row["reactions"][0]["outcome"] == "Taken" &&
                        (string)row["reactions"][0]["foe"] == foe.UniqueId &&
                        (string)row["reactions"][0]["target"] == actor.UniqueId &&
                        (bool?)row["finishedInTime"] == true && (int)row["usesSpent"] == 0 &&
                        (disable ? !(bool)row["canAct"] && (int)row["attackRolls"] == 0 &&
                            (int)row["ammunitionAfter"]["paperCartridges"] == 1 :
                            (bool?)row["pendingCancelled"] == true && (int)row["attackRolls"] >= 1 &&
                            row["commits"].All(x => (bool?)x["bound"] == true && (string)x["target"] == foe.UniqueId &&
                                (string)x["result"] == "ordinary/1/0") && (int)row["ammunitionAfter"]["paperCartridges"] == 0),
                        "pending target loss " + mode);
                    if (paid)
                    {
                        row["heldAtEnd"] = Hands22(actor, main, off);
                        var mainRolls = DischargesSince(observed, actor, main, command);
                        row["mainReceipt"] = mainRolls.Count == 1 ? mainRolls[0]["receiptId"] : null;
                        Expect(ValidPaidReaction22(row), "paid reaction timing, commitment or retained round");
                    }
                    else if (!disable)
                    {
                        Expect((int)row["attackRolls"] == 2 && row["commits"].Count() == 2 &&
                            (string)row["commits"][0]["slot"] == "main" && (string)row["commits"][1]["slot"] == "off" &&
                            (long)row["commits"][0]["receipt"] < (long)row["commits"][1]["receipt"] &&
                            (int)row["commits"][0]["item"] == Id19(main) && (int)row["commits"][1]["item"] == Id19(off),
                            "surviving actor must make two distinct ordinary rolls");
                    }
                    actor.Commands.InterruptAll(true);
                    actor.AutoUseAbility = null;
                    if (disable)
                    {
                        actor.Descriptor.Damage = 0;
                        actor.Descriptor.State.Immortality.Retain();
                        observer.Shooters.Remove(actor);
                        RemoveWitness(actor);
                        observer.Units.Remove(actor);
                        spawned.Remove(actor);
                    }
                    RemoveWitness(foe);
                    observer.Units.Remove(foe);
                    spawned.Remove(foe);
                    RemoveWitness(victim);
                    observer.Units.Remove(victim);
                    spawned.Remove(victim);
                }
            }
            finally
            {
                pendingOrder19 = null;
                pendingRow19 = null;
                reservation19 = null;
                probe.Unpatch(commit, Harmony12.HarmonyPatchType.Prefix, probe.Id);
                probe.Unpatch(postpone, Harmony12.HarmonyPatchType.Postfix, probe.Id);
                CancelNatural();
            }
        }

        // At level eight a third attack needs Haste. A high-level control earns it from BAB alone.
        private static UnitAttack trackedFull;
        private static JArray inlineSteps;

        // Record the native action result and any later interruption separately.
        // A complete set of receipts is not evidence of a successful terminal result.
        private static JArray fullLifecycle;
        private static void FullActionResult(UnitAttack __instance, Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType __result)
        {
            if (trackedFull == null || !ReferenceEquals(__instance,trackedFull)) return;
            fullLifecycle.Add(new JObject { ["event"]="action", ["frame"]=UnityEngine.Time.frameCount,
                ["command"]=Id19(__instance), ["result"]=__result.ToString(), ["reloads"]=inlineSteps.Count });
        }

        private static void FullAdvance(UnitAttack __instance, bool __result)
        {
            if (trackedFull == null || !ReferenceEquals(__instance,trackedFull)) return;
            fullLifecycle.Add(new JObject { ["event"]="advance", ["frame"]=UnityEngine.Time.frameCount,
                ["command"]=Id19(__instance), ["priorResult"]=__instance.Result.ToString(),
                ["planRemaining"]=__instance.PlannedAttack != null, ["started"]=__result });
        }

        private static void FullInterrupt(Kingmaker.UnitLogic.Commands.Base.UnitCommand __instance)
        {
            if (trackedFull == null || !ReferenceEquals(__instance,trackedFull)) return;
            var stack = new System.Diagnostics.StackTrace(false).GetFrames();
            var callers = (stack ?? Array.Empty<System.Diagnostics.StackFrame>()).Select(f=>f.GetMethod())
                .Where(m=>m != null && m.DeclaringType != null && m.DeclaringType.Namespace?.StartsWith("Kingmaker.") == true)
                .Take(5).Select(m=>m.DeclaringType.Name+"."+m.Name);
            fullLifecycle.Add(new JObject { ["event"]="interrupt", ["frame"]=UnityEngine.Time.frameCount,
                ["command"]=Id19(__instance), ["priorResult"]=__instance.Result.ToString(),
                ["finished"]=__instance.IsFinished, ["reloads"]=inlineSteps.Count, ["callers"]=new JArray(callers) });
        }

        private static void ObserveFullPayment(object __0, object __1)
        {
            if (trackedFull == null || __0 == null || !ReferenceEquals(Member(__0,"FullAttack"),trackedFull)) return;
            var item = trackedFull.Executor.Body.PrimaryHand.MaybeWeapon;
            inlineSteps.Add(new JObject { ["item"] = ItemProof(item), ["costCommitted"] = __1 != null && (bool)Member(__1,"AttachmentCommitted"),
                ["succeeded"] = __1 != null && (bool)Member(__1,"Succeeded"),
                ["uses"] = Uses(trackedFull.Executor), ["target"] = UnitName(trackedFull.Target), ["targetId"] = trackedFull.Target?.UniqueId,
                ["frame"] = UnityEngine.Time.frameCount });
        }

        // Keep the original hasted case strict. The separate pure-class controls
        // use the same receipt checks but must earn every attack without Haste.
        private static bool CompleteLiveSequence(JObject row, string name)
        {
            return (string)row["commandResult"] == "Success" && LiveSequenceReceipts(row,name);
        }

        // Keep this independent of the terminal command check. A native action can
        // resolve successfully, then be interrupted while its animation is ending.
        private static bool FullActionResults(JObject row)
        {
            var events = row["lifecycle"] as JArray;
            int planned = (int?)row["plannedAttacks"] ?? 0;
            int count = 0, frame = -1;
            if (events == null || planned < 2 || ((int?)row["commandId"] ?? 0) == 0) return false;
            foreach (var e in events)
            {
                if ((int?)e["command"] != (int?)row["commandId"] || !((int?)e["frame"] >= frame)) return false;
                frame = (int)e["frame"];
                if ((string)e["event"] == "interrupt" && count != planned) return false;
                if ((string)e["event"] != "action") continue;
                if ((int?)e["reloads"] != count || ++count > planned ||
                    (string)e["result"] != (count == planned ? "Success" : "None")) return false;
            }
            return count == planned;
        }

        private static bool LiveSequenceReceipts(JObject row, string name)
        {
            return (bool?)row["haste"] == true && CheckSequenceReceipts(row,name,1);
        }

        private static bool NaturalIteratives(JObject row,string name)
        {
            int level = (int?)row["alchemistLevel"] ?? 0;
            return (level == 8 || level == 15) && (int?)row["bab"] == level*3/4 &&
                (bool?)row["haste"] == false && CheckSequenceReceipts(row,name,0);
        }

        private static bool CheckSequenceReceipts(JObject row,string name,int bonus)
        {
            int bab = (int?)row["bab"] ?? 0;
            int earned = 1 + (bab-1)/5 + bonus;
            bool full = name == "full" || name == "offDuring";
            bool repeats = name == "full" || name == "armDuring";
            int paid = repeats ? earned-1 : 0;
            var steps = row["reloads"] as JArray;
            var rolls = row["boundRolls"] as JArray;
            var order = row["earnedOrder"] as JArray;
            if (bab < 6 || (bool?)row["onePistol"] != true ||
                order == null || order.Count != earned || order.Any(o=>(string)o["hand"]!="primary") ||
                (bool?)row["finishedInTime"] != true || (bool?)row["isFullAttack"] != true ||
                (int?)row["plannedAttacks"] != earned ||
                (int?)row["attackRolls"] != earned || (int?)row["reloadsAtChange"] != 0 ||
                (bool?)row["fullBefore"] != full || (bool?)row["nextBefore"] != !full ||
                (bool?)row["fullChanged"] != repeats || (bool?)row["nextChanged"] != !repeats ||
                (bool?)row["acidChanged"] != true || (bool?)row["explodeChanged"] != false ||
                (int?)row["changed"] == null || ((int?)row["usesBefore"] ?? -1) < paid ||
                (int?)row["usesSpent"] != paid || (long?)row["fullAttackInfusions"] != paid ||
                (long?)row["liveDischarges"] != paid+1 || !((int?)row["ammunitionBefore"]?["paperCartridges"] -
                    (int?)row["ammunitionAfter"]?["paperCartridges"] == earned-1) ||
                !(((string)row["itemBefore"]?["record"] ?? "").Contains(";modifier=1;")) ||
                (int?)row["itemBefore"]?["loadedRounds"] != 1 ||
                (int?)row["commandHash"] != (int?)row["commandId"] || ((int?)row["commandId"] ?? 0) == 0 ||
                rolls == null || rolls.Count != earned || steps == null || steps.Count != earned-1) return false;
            long last = 0;
            var seen = new HashSet<int>();
            for (int i=0; i<earned; i++)
            {
                var roll = rolls[i];
                if (!BoundRoll(row,roll,i,i<=paid?"live":"ordinary") ||
                    (long)roll["receiptId"] <= last || !seen.Add((int)roll["rollId"])) return false;
                last = (long)roll["receiptId"];
                if (i==0) continue;
                var t = steps[i-1];
                if ((bool?)t["succeeded"] != true || (bool?)t["costCommitted"] != repeats ||
                    !((int?)t["frame"] >= (int?)row["changed"]) ||
                    (int?)t["uses"] != (int?)row["usesBefore"]-Math.Min(i,paid) ||
                    (string)t["targetId"] != (string)row["targetId"] ||
                    (int?)t["item"]?["instanceHash"] != (int?)row["itemBefore"]["instanceHash"] ||
                    (int?)t["item"]?["loadedRounds"] != 1 ||
                    (string)t["item"]?["loadedAmmunition"] != "kmg.ammunition.paper-cartridge" ||
                    (string)t["item"]?["layerStatus"] != (repeats?"Present":"Absent") ||
                    repeats && (!((string)t["item"]["record"]??"").Contains(";modifier=2;") ||
                        !((long?)t["item"]["deadlineTicks"] > (long?)t["item"]["observedTicks"]))) return false;
            }
            return true;
        }

        private IEnumerable<object> LiveFullChoices(UnitEntityData actor, UnitEntityData target, ItemEntityWeapon gun,
            BlueprintAbilityResource pool, AmmunitionScope ammo, JObject rows, bool natural = false)
        {
            var set = ProductStatic(GunChemistRuntimeType,"Blueprints");
            var mode = FullAttackArm(actor);
            var next = Toggle(actor);
            actor.Descriptor.AddFact((BlueprintFeature)Member(set,"ExplodingBullet"));
            var explode = Owned(actor,(Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)Member(set,"ExplodingBulletToggle"));
            var features = (System.Collections.IDictionary)Member(set,"ConversionFeatures");
            var toggles = (System.Collections.IDictionary)Member(set,"ConversionToggles");
            actor.Descriptor.AddFact((BlueprintFeature)features["acid-bomb"]);
            foreach (var w in Frames(8)) yield return w;
            var acid = Owned(actor,(Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)toggles[2]);
            var observerPatch = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.FullChoices");
            var settlement = Product(GunChemistRuntimeType).GetMethod("AfterReload",Any);
            var action = typeof(UnitAttack).GetMethod("OnAction",Any);
            var advance = typeof(UnitAttack).GetMethod("TryStartNextAttack",Any);
            var interrupt = typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand).GetMethod("Interrupt",Any);
            observerPatch.Patch(settlement,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("ObserveFullPayment",Any)));
            try
            {
                observerPatch.Patch(action,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("FullActionResult",Any)));
                observerPatch.Patch(advance,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("FullAdvance",Any)));
                observerPatch.Patch(interrupt,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("FullInterrupt",Any)));
                foreach (var name in new[] {"normal", "full", "armDuring", "offDuring"})
                {
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                    explode.IsOn = true;
                    PrepareLoad(actor,gun,pool,next,true);
                    bool full = name == "full" || name == "offDuring";
                    if (full) mode.IsOn = true; else next.IsOn = true;
                    var row = new JObject {
                        ["alchemistLevel"] = actor.Descriptor.Progression.GetClassLevel(
                            ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid)),
                        ["bab"] = actor.Descriptor.Stats.BaseAttackBonus.ModifiedValue,
                        ["haste"] = actor.Descriptor.Buffs.RawFacts.Any(b=>b.Blueprint.AssetGuid==NativeHasteBuff),
                        ["onePistol"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon,gun) &&
                            actor.Body.SecondaryHand.MaybeItem == null,
                        ["earnedOrder"] = Order17(actor), ["usesBefore"] = Uses(actor),
                        ["fullBefore"] = mode.IsOn, ["nextBefore"] = next.IsOn,
                        ["itemBefore"] = ItemProof(gun), ["targetId"] = target.UniqueId };
                    rows[name] = row;
                    int start = observer.Shots.Count;
                    inlineSteps = new JArray();
                    fullLifecycle = new JArray();
                    trackedFull = new UnitAttack(target) { ForceFullAttack = true };
                    row["commandId"] = Id19(trackedFull);
                    foreach(var wait in BoundaryAttack(actor,trackedFull,row,ammo,new[] {gun}, (cmd, result) =>
                    {
                        if (result["changed"] != null || !observer.Shots.Skip(start).Any(p=>p.Key.Initiator==actor)) return;
                        result["changed"] = UnityEngine.Time.frameCount;
                        result["reloadsAtChange"] = inlineSteps.Count;
                        acid.IsOn = true;
                        if (name=="armDuring") mode.IsOn = true;
                        if (name=="offDuring") next.IsOn = true;
                        result["nextChanged"] = next.IsOn;
                        result["fullChanged"] = mode.IsOn;
                        result["acidChanged"] = acid.IsOn;
                        result["explodeChanged"] = explode.IsOn;
                    })) yield return wait;
                    row["reloads"] = inlineSteps;
                    var actual = DischargesSince(start,actor,gun,trackedFull);
                    row["boundRolls"] = actual;
                    row["lifecycle"] = fullLifecycle;
                    row["receiptChecks"] = natural ? NaturalIteratives(row,name) : LiveSequenceReceipts(row,name);
                    row["actionChecks"] = FullActionResults(row);
                    Expect((bool)row["actionChecks"], "native action results "+name);
                    row["valid"] = natural
                        ? (bool)row["receiptChecks"] && (bool)row["actionChecks"] && (string)row["commandResult"] == "Success"
                        : CompleteLiveSequence(row,name);
                    Expect((bool)row["valid"], "inline live choice "+name);
                    trackedFull = null;
                }
            }
            finally
            {
                trackedFull = null;
                inlineSteps = null;
                fullLifecycle = null;
                observerPatch.Unpatch(action,Harmony12.HarmonyPatchType.Postfix,observerPatch.Id);
                observerPatch.Unpatch(advance,Harmony12.HarmonyPatchType.Postfix,observerPatch.Id);
                observerPatch.Unpatch(interrupt,Harmony12.HarmonyPatchType.Prefix,observerPatch.Id);
                mode.IsOn = next.IsOn = explode.IsOn = acid.IsOn = false;
                observerPatch.Unpatch(settlement,Harmony12.HarmonyPatchType.Postfix,observerPatch.Id);
            }
        }

        // An alternative timing witness for the hasted command's post-success interrupt.
        // Same selection, payment and original-target assertions, no animation changes.
        private IEnumerator<object> GunChemistIteratives()
        {
            var pairs = new JObject();
            Record["iteratives"] = pairs;
            foreach (int level in new[] { 15,8 })
            {
                Game.Instance.IsPaused = true;
                var actor = BoundaryChemist(out var primary,out var resource,out var next,true,level);
                var target = Dummy(actor,actor.Position + actor.OrientationDirection*5f);
                var rows = new JObject { ["isolated"]=IsolateAttackWitnesses(actor,target) };
                pairs["level"+level] = rows;
                using (var ammo = new AmmunitionScope())
                {
                    ammo.Exactly(20,20,24);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    PrepareLoad(actor,primary,resource,next,false);
                    foreach (var w in FireHeld(actor,target,rows,"startCombat")) yield return w;
                    foreach (var w in LiveFullChoices(actor,target,primary,resource,ammo,rows,true)) yield return w;
                }
            }
        }

        private IEnumerator<object> GunChemistSequenceReloads()
        {
            Game.Instance.IsPaused = true;
            var chemist = BoundaryChemist(out var primary, out var resource, out var next, true);
            var slinger = Blueprint<BlueprintCharacterClass>("class");
            var choices = new JObject();
            LevelWith(chemist, slinger, 1, new Pick[0], choices, true);
            HandlingFeats(chemist);
            AddFeat(chemist, TwoWeaponFightingFeat);
            AddFeat(chemist, ImprovedTwoWeaponFightingFeat);
            chemist.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"));
            var target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
            var rows = new JObject { ["multiclass"] = choices, ["grit"] = Grit(chemist) };
            Record["sequenceReloads"] = rows;
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(20, 20, 24);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                PrepareLoad(chemist, primary, resource, next, false);
                foreach (object step in FireHeld(chemist, target, rows, "startCombat")) yield return step;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
                var haste = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff);
                var buff = chemist.Descriptor.AddBuff(haste, chemist, TimeSpan.FromMinutes(3));
                foreach (var w in LiveFullChoices(chemist,target,primary,resource,ammo,rows)) yield return w;
                Game.Instance.IsPaused=false;
                yield return GameSeconds(6.5);
                ammo.Exactly(20,20,24);
                PrepareLoad(chemist, primary, resource, next, false);
                chemist.Descriptor.Resources.Spend(resource, Uses(chemist) - 1);
                FullAttackArm(chemist).IsOn = true;
                var last = new JObject { ["usesBefore"] = Uses(chemist) };
                rows["lastUse"] = last;
                foreach (object step in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true }, last, ammo, new[] { primary }))
                    yield return step;
                last["usesAfter"] = Uses(chemist);
                Expect((int)last["usesBefore"] == 1 && (int)last["usesAfter"] == 0 && (long)last["exhaustions"] == 1 &&
                    (int)last["attackRolls"] >= 3 && (long)last["fullAttackInfusions"] == 1 && (long)last["liveDischarges"] == 1 &&
                    (int)last["usesSpent"] == 1 && !(bool)last["armAfter"], "last use: the later ordinary attack or paid infusion was missing");
                if (buff != null) buff.Remove();
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                var secondary = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.SecondaryHand.InsertItem(secondary);
                var row = new JObject { ["activeSet"] = chemist.Body.CurrentHandEquipmentSetIndex,
                    ["main"] = ItemProof(primary), ["off"] = ItemProof(secondary), ["grit"] = Grit(chemist) };
                rows["twoHands"] = row;
                if (!ReferenceEquals(chemist.Body.PrimaryHand.MaybeWeapon, primary) ||
                    !ReferenceEquals(chemist.Body.SecondaryHand.MaybeWeapon, secondary) || Grit(chemist) < 1)
                { findings.Add("two hands: fixture could not equip or handle both exact pistols"); yield break; }
                chemist.Descriptor.Resources.Restore(resource);
                var selector = SelectionToggle(chemist);
                foreach (bool offHand in new[] { false, true })
                {
                    SetState(offHand ? secondary : primary, EmptyNormal());
                    selector.IsOn = offHand;
                    next.IsOn = false;
                    row[offHand ? "loadOff" : "loadMain"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                }
                selector.IsOn = false;
                FullAttackArm(chemist).IsOn = true;
                foreach (object step in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true }, row, ammo, new[] { primary, secondary }))
                    yield return step;
                int[] fired = ((JArray)row["rollItems"]).Values<int>().ToArray();
                int mainId = (int)row["main"]["instanceHash"], offId = (int)row["off"]["instanceHash"];
                Expect((int)row["itemsBefore"][0]["loadedRounds"] == 1 && (int)row["itemsBefore"][1]["loadedRounds"] == 1 &&
                    fired.Count(id => id == mainId) >= 2 && fired.Count(id => id == offId) >= 2 &&
                    (long)row["fullAttackInfusions"] == fired.Length - 2 && (long)row["liveDischarges"] == fired.Length - 2 &&
                    (int)row["usesSpent"] == fired.Length - 2 && (bool)row["armAfter"],
                    "two hands: each exact pistol must discharge its preload, then a separately paid infused reload");
            }
        }
    }
}
