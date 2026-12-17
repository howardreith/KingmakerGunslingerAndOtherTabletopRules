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
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class DeedLifecycleProbe
    {
        // Synthetic feats on disposable witnesses only. Use the native order factory,
        // actual brain and recorded item transitions, never inject a planned attack.
        private IEnumerator<object> GunChemistOrderControls(bool mixed, bool selectedOnly = false, bool choicesOnly = false)
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["orderControls"] = rows;
            rows["inputRoute"] = mixed ? "normal" : "handler only";
            using (var stock = new AmmunitionScope())
            foreach (bool chemist in selectedOnly ? new[] { true } : new[] { true, false })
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
                        // Keep the observed brain and its opponent. A party archer killed the
                        // intended independent-click victim in M26 before the resumed roll.
                        // Exclude bystanders before any AI order enters this disposable scene.
                        rows[chemist ? "chemist-isolated" : "gunslinger-isolated"] = IsolateAttackWitnesses(actor, target);
                        var trace = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.Opening17");
                        var signal = Product("KingmakerGunslinger.Firing.EmptyFirearmAttackCommandPatch").GetMethod("Signal", Any);
                        var delivery = Product("KingmakerGunslinger.Reloading.ReloadTestMusketAbilityLogic").GetMethod("Deliver", Any);
                        var method = Product(GunChemistRuntimeType).GetMethod("Occasion", Any);
                        try
                        {
                            trace.Patch(method, null, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("ObserveOccasion17", Any)));
                            trace.Patch(signal, null, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Signal19", Any)));
                            trace.Patch(delivery, null, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Delay19", Any)));
                            if (!selectedOnly && !choicesOnly) foreach (object wait in Recover17(actor, target, stock, rows, chemist)) yield return wait;
                            actor.Body.PrimaryHand.InsertItem(item);
                            foreach (object wait in MixedBrainOrders(actor, target, item, stock, rows,
                                chemist ? "chemist" : "gunslinger", selectedOnly)) yield return wait;
                            if (chemist && !selectedOnly)
                            {
                                // The focused route skipped Recover17, which normally grants the
                                // matching feat for the Free Paper control. Leave the AI pairs alone.
                                if (choicesOnly && !actor.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolChoice)))
                                    AddFeat(actor,RapidReloadPistolChoice);
                                foreach (var w in DelayedOwnership22(actor, stock, rows, false, choicesOnly)) yield return w;
                            }
                        }
                        finally
                        {
                            foreach (var entry in new[] { method, signal, delivery })
                                trace.Unpatch(entry, Harmony12.HarmonyPatchType.Postfix, trace.Id);
                            reloadWatch17 = null;
                            armed22 = null;
                            watchedActor17 = null;
                            watchedReload17 = null;
                        }
                        if (!selectedOnly && !choicesOnly) foreach (var wait in Warnings19(actor, target, item, stock, chemist, rows)) yield return wait;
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
            if (mixed && !selectedOnly && !choicesOnly)
            {
                FindProjectileLane(out var start22, out var end22);
                foreach (bool lightning in new[]{false,true})
                    foreach (var w in Quote22(start22,lightning,rows)) yield return w;
                Expect(QuotePair24(rows),"completed ordinary and Lightning quote controls");
                foreach (string mode in new[]{"changed-before-holster","changed-during-holster","control"})
                    foreach (var w in LightningHolsterPriceCase(start22,rows,mode)) yield return w;
            }
            if (mixed && !selectedOnly)
                foreach (var wait in StandaloneWithdrawal(rows)) yield return wait;
            if (mixed && !choicesOnly)
            {
                using (var supply = new AmmunitionScope())
                    foreach (bool armed in new[] {false, true})
                        foreach (var w in EncounterOrders(supply,rows,armed)) yield return w;
            }
            if (!mixed)
            {
                FindProjectileLane(out var from, out var to);
                var silenced = SilenceOthers();
                try
                {
                    foreach (var step in LightningRegainedCase(from, to, rows)) yield return step;
                    foreach (var step in SingleRecovery19(from, to, rows)) yield return step;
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

        private IEnumerator<object> QuietLimit()
        {
            Game.Instance.IsPaused=true;
            var actor=BoundaryChemist(out var item,out var pool,out var next,true);
            var target=Dummy(actor,actor.Position+actor.OrientationDirection*5f);
            var row=new JObject();
            Record["quiet"]=row;
            row["isolation"]=IsolateAttackWitnesses(actor,target);
            using(var stock=new AmmunitionScope())
            {
                actor.AutoUseAbility=null;
                stock.Exactly(10,10,0);
                PaperMode(actor,false);
                Fight(actor,target);
                SelectAsPlayer(actor);
                Game.Instance.IsPaused=false;
                yield return GameSeconds(6.5);
                Game.Instance.IsPaused=true;
                PrepareLoad(actor,item,pool,next,true);
                var before=ItemProof(item);
                row["before"]=before;
                int uses=Uses(actor);
                row["usesBefore"]=uses;
                var method=Product("KingmakerGunslinger.Firing.AutomaticAttackAvailability").GetMethod("Unavailable",Any);
                Product(GunChemistRuntimeType).GetMethod("UseAllowance",Any).Invoke(null,new object[]{actor});
                long banners=Counter(Eligibility17,"BannerCount");
                long logs=Counter(Eligibility17,"LoggedRefusals");
                var bag=stock.Counts();
                bool blocked=true;
                for(int i=0;i<3;i++)
                {
                    blocked &= (bool)method.Invoke(null,new object[]{actor});
                    blocked &= UnitAttack.CreateAttackCommand(actor,target)==null;
                }
                var after=ItemProof(item);
                row["held"]=after;
                row["refused"]=blocked;
                row["warnings"]=Counter(Eligibility17,"BannerCount")-banners;
                row["diagnostics"]=Counter(Eligibility17,"LoggedRefusals")-logs;
                Expect(blocked && (long)row["warnings"]==0 && (long)row["diagnostics"]>0 &&
                    (string)before["layerStatus"]=="Present" && (string)after["record"]==(string)before["record"] &&
                    (long?)before["deadlineTicks"]==(long?)after["deadlineTicks"] && (int?)after["loadedRounds"]==1 &&
                    stock.Counts()["leadBalls"].Value<int>()==(int)bag["leadBalls"] && Uses(actor)==uses,
                    "blocked load, debit, diagnostics or banner");
                var photos=new JArray();
                row["photos"]=photos;
                foreach(var w in CaptureGc(photos,"held-quiet")) yield return w;
                Game.Instance.IsPaused=false;
                yield return GameSeconds(6.5);
                Game.Instance.IsPaused=true;
                int start=observer.Shots.Count;
                QueueNatural(19);
                row["eligible"]=!UsedAllowance(actor);
                var attack=UnitAttack.CreateAttackCommand(actor,target) as UnitAttack;
                if(attack!=null)
                {
                    actor.Commands.Run(attack);
                    Game.Instance.IsPaused=false;
                    yield return Until("held shot eligible",()=>attack.IsFinished,35);
                    Game.Instance.IsPaused=true;
                }
                CancelNatural();
                var receipts=DischargesSince(start,actor,item,attack);
                row["released"]=receipts;
                row["usesAfter"]=Uses(actor);
                Expect((bool)row["eligible"] && receipts.Count==1 && (bool?)receipts[0]["bound"]==true &&
                    (string)receipts[0]["receipt"]=="live/1/0" && (bool?)receipts[0]["delivered"]==true &&
                    Uses(actor)==uses,"later paid shot");
                foreach(var w in Warnings19(actor,target,item,stock,false,row)) yield return w;
                foreach(var w in CaptureGc(photos,"unrelated-banner")) yield return w;
            }
        }

        private IEnumerable<object> Warnings19(UnitEntityData actor, UnitEntityData target,
            ItemEntityWeapon item, AmmunitionScope stock, bool chemist, JObject rows)
        {
            var type = Product("KingmakerGunslinger.Firing.AutomaticAttackAvailability");
            var method = type.GetMethod("Unavailable", Any);
            bool Blocked(UnitEntityData who) => (bool)method.Invoke(null, new object[] { who });
            foreach (var mode in chemist ? new[] { "spent" } : new[] { "cone", "restricted" })
            {
                var unit = mode == "restricted" ? SpawnFriendly("ClassRefusal19", Near(3f, 3f)) : actor;
                unit.IsBrainActive = false;
                unit.AutoUseAbility = null;
                unit.Commands.InterruptAll(true);
                var weapon = unit == actor ? item : Equip(unit, Firearm("Pistol"));
                var row = new JObject { ["actor"] = unit.UniqueId, ["mode"] = mode };
                rows["warning-" + mode] = row;
                Game.Instance.IsPaused = true;
                if (unit == actor)
                {
                    actor.Body.PrimaryHand.InsertItem(item);
                    SetRounds(item, true);
                    Blocked(unit);
                }
                if (mode == "cone")
                {
                    var t = Product("KingmakerGunslinger.Firearms.FirearmState");
                    var profile = ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", "DragonsBreathCartridge");
                    SetState(item, t.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new object[] {
                        t.GetField("CurrentSchemaVersion", Any).GetValue(null), 1, Member(profile, "LoadedAmmunition"),
                        Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal") }));
                }
                else if (chemist)
                {
                    stock.Exactly(2, 2, 0);
                    PaperMode(actor, false);
                    var ability = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType, "Blueprints"), "Resource");
                    actor.Descriptor.Resources.Restore(ability);
                    SetState(item, EmptyNormal());
                    Toggle(actor).IsOn = true;
                    ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                    // A held paid item can be unavailable after firing another.
                    // Place the existing discharge marker only after the real purchase.
                    Product(GunChemistRuntimeType).GetMethod("UseAllowance", Any).Invoke(null, new object[] { actor });
                    row["used"] = UsedAllowance(actor);
                }
                else SetRounds(weapon, true);
                row["item"] = ItemProof(weapon);
                float start = UnityEngine.Time.realtimeSinceStartup;
                yield return Until("separate warning interval", () => UnityEngine.Time.realtimeSinceStartup > start + 3.2f, 15);
                long count = Counter(Eligibility17, "BannerCount");
                Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, false, false);
                Hover19(target, row, "hover");
                row["preview"] = Counter(Eligibility17, "BannerCount") - count;
                row["blocked"] = Blocked(unit) && Blocked(unit);
                row["count"] = Counter(Eligibility17, "BannerCount") - count;
                row["text"] = (string)ProductStatic(Eligibility17, "LastBanner");
                row["recipient"] = (string)ProductStatic(Eligibility17, "LastBannerActor");
                row["sender"] = (string)ProductStatic(Eligibility17, "LastBannerRoute");
                string expected = mode == "cone" ? "Use the Dragon’s Breath action to fire this cartridge." :
                    chemist ? "One infused shot per round." : "This character cannot fire this weapon right now.";
                if (chemist)
                {
                    Expect((long)row["preview"]==0 && (bool)row["blocked"] && (long)row["count"]==0 &&
                        UsedAllowance(actor) && (string)row["item"]["layerStatus"]=="Present","spent refusal must stay silent");
                }
                else Expect((long)row["preview"] == 0 && (bool)row["blocked"] && (long)row["count"] == 1 &&
                    (string)row["text"] == expected && (string)row["sender"] == "automatic-attack" &&
                    (string)row["recipient"] == unit.UniqueId && (!chemist || UsedAllowance(actor)), mode + " warning attribution");
                if (unit != actor) RemoveWitness(unit);
                else SetState(item, EmptyNormal());
            }
        }

        private IEnumerable<object> SingleRecovery19(UnityEngine.Vector3 from, UnityEngine.Vector3 to, JObject rows)
        {
            foreach (bool critical in new[] { false, true })
            {
                Game.Instance.IsPaused = true;
                var row = new JObject();
                rows[critical ? "singleRegain" : "singleDry"] = row;
                var actor = DualWitness("SingleRecovery19", from, to, out var target, out var main, out var off, 7);
                actor.Body.SecondaryHand.RemoveItem(false);
                Level(target, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass), null, 6);
                LightningOnly(actor);
                var pool = Blueprint<BlueprintAbilityResource>("grit");
                var marker = (Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff)Member(
                    Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload"), "UsedMarker");
                using (var stock = new AmmunitionScope())
                {
                    Fight(actor, target);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(1);
                    Game.Instance.IsPaused = true;
                    stock.Exactly(0, 0, 1);
                    SetState(main, PaperLoaded());
                    actor.Descriptor.Resources.Spend(pool, Grit(actor));
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                    row["actorId"] = actor.UniqueId;
                    row["targetId"] = target.UniqueId;
                    row["itemBefore"] = ItemProof(main);
                    row["grit"] = Grit(actor);
                    row["maximum"] = pool.GetMaxAmount(actor.Descriptor);
                    row["rapid"] = actor.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolChoice));
                    int start = observer.Shots.Count;
                    Decision24(actor,main,null,stock,row,"cursor");
                    const string exact="1 shot · Loaded · Paper · Ordinary\nNext reload · Paper · Move\nReloading takes a move action.";
                    Expect(DecisionText24(row,"cursor")==exact,"single zero-grit label");
                    row["promised"] = UnitAttack.EstimateFullAttacks(actor);
                    row["earned"] = Order17(actor);
                    row["baseAction"] = Member(Product(PreviewType).GetMethod("Describe", Any).Invoke(null,
                        new object[] { actor, main }), "Action").ToString();
                    row["stock"] = stock.Counts();
                    QueueNatural(critical ? 20 : 14);
                    row["handled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                    var attack = actor.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(x => !x.IsFinished);
                    row["commandId"] = Id19(attack);
                    bool seen = false;
                    Game.Instance.IsPaused = false;
                    double began = Now();
                    yield return Until("unforced single-item recovery", () =>
                    {
                        if (!seen && observer.Shots.Skip(start).Any(x => x.Key.Initiator == actor))
                        {
                            seen = true;
                            row["gritOnFirst"] = Grit(actor);
                            row["standard"] = actor.CombatState.Cooldown.StandardAction;
                            row["move"] = actor.CombatState.Cooldown.MoveAction;
                            QueueNatural(14);
                        }
                        return attack != null && attack.IsFinished || Now() > began + 12;
                    }, 70);
                    CancelNatural();
                    Game.Instance.IsPaused = true;
                    var shots = observer.Shots.Skip(start).Where(x => x.Key.Initiator == actor).ToArray();
                    row["rolls"] = DischargesSince(start, actor, main, attack);
                    row["critical"] = shots.Length > 0 && shots[0].Key.IsCriticalConfirmed;
                    row["full"] = attack?.IsFullAttack;
                    row["forced"] = attack?.ForceFullAttack;
                    row["native"] = attack?.AllAttacks?.Count;
                    row["gritAfter"] = Grit(actor);
                    row["stockAfter"] = stock.Counts();
                    row["lightning"] = OnUnit(actor, marker) != null;
                    int count = critical ? 2 : 1;
                    Expect((int)row["grit"] == 0 && (int)row["maximum"] > 0 && !(bool)row["rapid"] &&
                        (string)row["baseAction"] == "Move" && (int)row["promised"] == 1 && row["earned"].Count() == 2 &&
                        (bool)row["handled"] && (bool?)row["forced"] == false && (bool?)row["full"] == true &&
                        (int?)row["native"] == 2 && (bool)row["critical"] == critical && shots.Length == count &&
                        (bool)row["lightning"] == critical && ((int?)row["gritOnFirst"] > 0) == critical &&
                        (int)row["stock"]["paperCartridges"] == 1 && (int)row["stockAfter"]["paperCartridges"] == 2 - count &&
                        row["rolls"].Count() == count && row["rolls"].Select((r,i) => BoundRoll(row,r,i,"ordinary")).All(v => v),
                        "unforced single-item Lightning " + critical);
                }
                ReleaseWitness(actor, target);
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
            Expect(ValidReplacement19(row) && (bool?)row["leftOriginal"] == true && (int)row["attackRolls"] == 2 &&
                RollTarget(row, 0) == first.UniqueId && RollTarget(row, 1) == replacement.UniqueId &&
                row["itemsAfter"].All(i => (int)i["loadedRounds"] == 0),
                "ordinary Gunslinger lost a legal replacement attack");
        }

        // Two encounters with one desktop slot command. Only the game brain creates reloads here.
        private static JObject autoStep;
        private static UnitEntityData automaticActor;

        private static ActivatableAbility switchAfter;
        private static void AtAutoBegin(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext __0)
        {
            if (autoStep == null || __0?.Caster != automaticActor) return;
            var cast = Product(Factory19).GetMethod("Cast", Any).Invoke(null, new object[] { __0.Ability });
            if (autoStep["begin"] == null && cast != null)
                autoStep["begin"] = new JObject { ["cast"] = Id19(cast), ["context"] = Id19(__0),
                    ["command"] = Id19(Member(cast,"Command")), ["actor"] = automaticActor.UniqueId,
                    ["quotedItem"] = Id19(Member(cast,"Item")), ["frame"] = UnityEngine.Time.frameCount };
            if ((bool?)autoStep["pendingOff"] != true) return;
            autoStep["onBeforeDelivery"] = Toggle(automaticActor).IsOn;
            Toggle(automaticActor).IsOn = false;
            autoStep["armed"] = Toggle(automaticActor).IsOn;
        }

        private static void ObserveAutomatic(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext __0,
            object __1, bool __2)
        {
            if (autoStep == null || __0?.Caster != automaticActor) return;
            var weapon = __1 as ItemEntityWeapon;
            var cast = Product(Factory19).GetMethod("Cast", Any).Invoke(null, new object[] { __0.Ability });
            var cmd = cast == null ? null : Member(cast, "Command") as UnitUseAbility;
            var binding = cmd == null ? null : Binding22(cmd);
            ((JArray)autoStep["transactions"]).Add(new JObject {
                ["frame"] = UnityEngine.Time.frameCount, ["committed"] = __2,
                ["origin"] = cast == null ? null : Member(cast,"Classification").ToString(),
                ["command"] = Id19(cmd), ["cast"] = Id19(cast), ["context"] = Id19(__0),
                ["actor"] = __0.Caster.UniqueId, ["callbackItem"] = Id19(__1),
                ["item"] = weapon == null ? null : ItemProof(weapon), ["uses"] = Uses(automaticActor),
                ["owned"] = cmd != null && ReferenceEquals(cmd.Executor,automaticActor) &&
                    ReferenceEquals(Member(cast,"Context"),__0) && ReferenceEquals(cmd.Spell,__0.Ability),
                ["castCommitted"] = cast != null && (bool)Member(cast,"Committed"),
                ["same"] = cmd != null && ReferenceEquals(cmd.Spell, __0.Ability) &&
                    ReferenceEquals(cmd.Executor, automaticActor) &&
                    ReferenceEquals(weapon, automaticActor.Body.PrimaryHand.MaybeWeapon),
                ["ai"] = cmd != null && !cmd.CreatedByPlayer,
                ["order"] = binding == null ? 0 : Id19(Member(binding,"Order"))
            });
            if (__2 && (bool?)autoStep["switchAfter"] == true && autoStep["afterChange"] == null)
            {
                switchAfter.IsOn = true;
                autoStep["afterChange"] = ItemProof(weapon);
                autoStep["switched"] = switchAfter.IsOn;
            }
        }

        private IEnumerable<object> EncounterOrders(AmmunitionScope stock, JObject rows, bool armFirst)
        {
            var actor = StarterCompanion(Near(2f, armFirst ? 3f : -3f));
            actor.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(actor, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid), 5);
            actor.IsBrainActive = false;
            actor.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(actor);
            observer.Units.Add(actor);
            var gun = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(gun);
            SwitchSet(actor, 0);
            SetState(gun, EmptyNormal());
            var set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            actor.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            var features = (System.Collections.IDictionary)Member(set, "ConversionFeatures");
            var toggles = (System.Collections.IDictionary)Member(set, "ConversionToggles");
            actor.Descriptor.AddFact((BlueprintFeature)features["acid-bomb"]);
            foreach (var w in Frames(8)) yield return w;
            var explode = Owned(actor, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            var acid = Owned(actor, (BlueprintActivatableAbility)toggles[2]);
            var mode = Toggle(actor);
            mode.IsOn = armFirst;
            var steps = new JArray();
            var record = new JObject { ["actor"] = actor.UniqueId, ["armedAtSelection"] = mode.IsOn,
                ["isolated"] = IsolateAttackWitnesses(actor), ["steps"] = steps };
            rows[armFirst ? "selectedArmed" : "selectedOff"] = record;
            stock.Exactly(0,0,0);
            SelectAsPlayer(actor);
            foreach (var w in Frames(32)) yield return w;
            var group = ActionBarManager.Instance.Group.GroupElements.First(v => v.SlotType == ActionBarSlotType.ActivatableAbility);
            if (!group.ToggleState) group.OnClick();
            foreach (var w in Frames(24)) yield return w;
            var reload = ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            var slot = group.GetComponentsInChildren<ActionBarGroupSlot>(false)
                .SingleOrDefault(s => ReferenceEquals(SlotFact(s), reload));
            try
            {
                record["foundReload"] = slot != null;
                if (slot == null || actor.AutoUseAbility != null || mode.IsOn != armFirst)
                {
                    Expect(false, "initial automatic reload slot or mode unavailable");
                    yield break;
                }
                RevealIconRow(slot.transform);
                // Invoke the native right-click handler, without OS input or assigning AutoUseAbility.
                typeof(ActionBarSlot).GetMethod("OnRightClick",Any).Invoke(slot,null);
                record["selection"] = "ActionBarSlot.OnRightClick once";
                record["screenshots"] = new JArray();
                foreach (var w in Frames(10)) yield return w;
                foreach (var w in CaptureGc((JArray)record["screenshots"], armFirst ? "selected-armed" : "selected-off"))
                    yield return w;
            }
            finally { if (group.ToggleState) group.OnClick(); }
            var selected = actor.AutoUseAbility;
            if (selected == null || !ReferenceEquals(selected.Blueprint,reload))
            {
                Expect(false, "right-click handler did not select Reload Firearm");
                yield break;
            }
            automaticActor = actor;
            var trace = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.EncounterOrders");
            var end = Product(Factory19).GetMethod("DeliveryEnded", Any);
            trace.Patch(end, null, new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("ObserveAutomatic", Any)));
            var begin = Product("KingmakerGunslinger.Reloading.ReloadTestMusketAbilityLogic").GetMethod("Begin",Any);
            trace.Patch(begin,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("AtAutoBegin",Any)));
            switchAfter = explode;
            UnitEntityData victim = null;
            try
            {
                for(int fight=1;fight<=2;fight++)
                {
                    victim = Dummy(actor, actor.Position + actor.OrientationDirection * 5f);
                    Fight(actor,victim);
                    foreach (int code in fight == 1 ? new[] { armFirst ? 0 : -1, 1, 2 } : new[] { 2, -1 })
                    {
                        if (fight == 1 && code == 1) { if(!mode.IsOn) mode.IsOn = true; explode.IsOn = true; }
                        if (fight == 1 && code == 2) acid.IsOn = true;
                        if (!armFirst && fight == 2 && code == -1) mode.IsOn = false;
                        stock.Exactly(1,1,0);
                        int before = Uses(actor), start = observer.Shots.Count;
                        var row = new JObject { ["encounter"] = fight, ["target"] = victim.UniqueId,
                            ["code"] = code, ["armed"] = mode.IsOn, ["pendingOff"] = armFirst && fight == 2 && code == -1,
                            ["switchAfter"] = fight == 2 && code == 2, ["explode"] = explode.IsOn, ["acid"] = acid.IsOn,
                            ["before"] = ItemProof(gun), ["uses"] = before, ["stock"] = stock.Counts(),
                            ["transactions"] = new JArray(), ["inCombat"] = actor.IsInCombat };
                        steps.Add(row);
                        autoStep = row;
                        double began = Now();
                        using (var window = new BrainWindow(actor))
                        {
                            try
                            {
                                QueueNatural(19);
                                actor.IsBrainActive = true;
                                Game.Instance.IsPaused = false;
                                yield return Until("single selection recovery", () => observer.Shots.Skip(start)
                                    .Any(p => p.Key.Initiator == actor) || Now() > began + 14, 55);
                            }
                            finally
                            {
                                CancelNatural();
                                actor.IsBrainActive = false;
                                Game.Instance.IsPaused = true;
                            }
                            row["brain"] = window.Counts();
                        }
                        // Keep tracing through command retirement, including late cleanup.
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                        Game.Instance.IsPaused = true;
                        actor.Commands.InterruptAll(true);
                        autoStep = null;
                        var rolls = observer.Shots.Skip(start).Where(p => p.Key.Initiator == actor).ToArray();
                        row["rolls"] = rolls.Length;
                        row["natural"] = rolls.Length == 1 ? (int)rolls[0].Key.Roll : -1;
                        row["receipt"] = rolls.Length == 1 ? (string)Product(PreviewType).GetMethod("Committed", Any)
                            .Invoke(null,new object[]{rolls[0].Key}) : null;
                        row["exactRoll"] = rolls.Length == 1 && rolls[0].Key.Target == victim && rolls[0].Key.Weapon == gun;
                        row["after"] = ItemProof(gun);
                        row["usesAfter"] = Uses(actor);
                        row["stockAfter"] = stock.Counts();
                        row["selected"] = ReferenceEquals(actor.AutoUseAbility,selected);
                        if (fight == 2 && code == 2)
                            foreach (var w in CaptureGc((JArray)record["screenshots"], armFirst ? "second-armed" : "second-off"))
                                yield return w;
                        row["valid"] = AutomaticRound(row);
                        Expect((bool)row["valid"], "live auto-use " + armFirst + "/" + fight + "/" + code);
                    }
                    victim.CombatState.LeaveCombat();
                    RemoveWitness(victim);
                    victim = null;
                    actor.CombatState.LeaveCombat();
                    foreach(var w in Frames(5)) yield return w;
                    if (fight == 1)
                    {
                        record["leftCombat"] = !actor.IsInCombat;
                        record["keptSelection"] = ReferenceEquals(actor.AutoUseAbility,selected);
                        record["keptMode"] = mode.IsOn && acid.IsOn;
                        Expect(!actor.IsInCombat && (bool)record["keptSelection"] && (bool)record["keptMode"],
                            "cross-encounter selection and modifier");
                    }
                }
            }
            finally
            {
                autoStep = null;
                automaticActor = null;
                actor.IsBrainActive = false;
                Game.Instance.IsPaused = true;
                actor.Commands.InterruptAll(true);
                if (victim != null) RemoveWitness(victim);
                switchAfter = null;
                trace.Unpatch(begin,Harmony12.HarmonyPatchType.Prefix,trace.Id);
                trace.Unpatch(end,Harmony12.HarmonyPatchType.Postfix,trace.Id);
            }
        }

        private static bool AutomaticRound(JObject row)
        {
            int code = (int)row["code"], price = code < 0 ? 0 : 1;
            var tx = row["transactions"] as JArray;
            var begin = row["begin"];
            if (begin == null || tx == null || tx.Count == 0 || (int?)row["rolls"] != 1 ||
                (int?)row["natural"] != 19 || (string)row["after"]?["condition"] != "Normal" ||
                string.IsNullOrEmpty((string)begin["actor"]) ||
                (int?)begin["quotedItem"] != (int?)row["before"]?["instanceHash"]) return false;
            var data = tx[0];
            // Only the first notification can be a commitment. An ignored Cleanup for
            // this exact committed cast has neither an item nor a success flag.
            int frame = (int?)begin["frame"] ?? -1;
            if (frame < 0) return false;
            for (int i = 0; i < tx.Count; i++)
            {
                var e = tx[i];
                if (!(e is JObject) || (int?)e["frame"] == null || (int)e["frame"] < frame ||
                    (bool?)e["owned"] != true || (bool?)e["castCommitted"] != true ||
                    (string)e["actor"] != (string)begin["actor"] || (bool?)e["committed"] != (i == 0) ||
                    (int?)e["callbackItem"] != (i == 0 ? (int?)begin["quotedItem"] : 0) ||
                    (i > 0 && e["item"]?.Type != JTokenType.Null)) return false;
                foreach (string key in new[] { "cast", "command", "context" })
                    if (((int?)e[key] ?? 0) == 0 || (int?)e[key] != (int?)begin[key]) return false;
                frame = (int)e["frame"];
            }
            var load = data["item"];
            if (!(load is JObject) || (int?)row["stock"]?["leadBalls"] != 1 || (int?)row["stock"]?["blackPowder"] != 1 ||
                (int?)row["stock"]?["paperCartridges"] != 0 ||
                (int?)row["stockAfter"]?["leadBalls"] != 0 || (int?)row["stockAfter"]?["blackPowder"] != 0 ||
                (int?)row["stockAfter"]?["paperCartridges"] != 0 ||
                load?["instanceHash"] == null || (int?)load["instanceHash"] != (int?)row["before"]?["instanceHash"] ||
                (int?)load["instanceHash"] != (int?)row["after"]?["instanceHash"]) return false;
            if ((bool)row["pendingOff"] && (bool?)row["onBeforeDelivery"] != true) return false;
            if ((bool)row["switchAfter"] && ((bool?)row["switched"] != true ||
                !SamePreviewItem((JObject)load,(JObject)row["afterChange"]))) return false;
            return (bool)row["inCombat"] && (bool)row["selected"] && (bool)row["armed"] == (code >= 0) &&
                (code != 1 || (bool)row["explode"]) && (code != 2 || (bool)row["acid"] && !(bool)row["explode"]) &&
                (int)row["before"]["loadedRounds"] == 0 && (int)row["after"]["loadedRounds"] == 0 &&
                (int)row["uses"] - price == (int)data["uses"] && (int)data["uses"] == (int)row["usesAfter"] &&
                (bool)data["committed"] && (bool)data["same"] && (bool)data["ai"] &&
                (int)data["command"] != 0 && (int)data["order"] == 0 && (string)data["origin"] == "AutoUse" &&
                (int)load["loadedRounds"] == 1 && (string)load["loadedAmmunition"] == "kmg.debug.lead-ball" &&
                (code < 0 ? (string)load["layerStatus"] == "Absent" : (string)load["layerStatus"] == "Present" &&
                    (long)load["deadlineTicks"] > (long)load["observedTicks"] &&
                    ((string)load["record"] ?? "").Contains(";modifier=" + code + ";riders=")) &&
                (bool)row["exactRoll"] && (string)row["receipt"] == (code < 0 ? "ordinary/1/0" : "live/1/0") &&
                ((JObject)row["stockAfter"]).Properties().All(p => (int)p.Value == 0);
        }

        private IEnumerable<object> MixedBrainOrders(UnitEntityData actor, UnitEntityData target,
            ItemEntityWeapon item, AmmunitionScope stock, JObject rows, string prefix, bool selectedOnly)
        {
            var sword = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem));
            foreach (string mode in selectedOnly ? new[] { "armed" } : prefix == "chemist" ? new[] { "off", "depleted", "wrecked", "armed" } : new[] { "off", "depleted", "wrecked" })
            {
                actor.Commands.InterruptAll(true);
                actor.Body.PrimaryHand.InsertItem(sword);
                actor.Body.SecondaryHand.InsertItem(item);
                SetState(item, mode == "wrecked" ? WreckedEmpty() : EmptyNormal());
                stock.Exactly(mode == "depleted" || mode == "armed" ? 0 : 1, mode == "depleted" || mode == "armed" ? 0 : 1, 0);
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
                // Query the AI decision without issuing an order or showing a banner.
                var decision=new object[]{actor,new List<ItemEntityWeapon>{item},null,false};
                row["previewCount"]=(int)Product(PreviewType).GetMethod("Count",Any).Invoke(null,decision);
                row["previewLabel"]=(string)decision[2];
                Expect((int)row["previewCount"]==0 && !string.IsNullOrEmpty((string)decision[2]),
                    "absent blocked preview for "+mode);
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
                    if (mode == "armed")
                    {
                        actor.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType,"Blueprints"),"Resource"));
                        Toggle(actor).IsOn = true;
                        row["armedUses"] = Uses(actor);
                        row["armedStock"] = stock.Counts();
                        row["fresh"] = !UsedAllowance(actor) && Toggle(actor).IsOn;
                        armed22 = row;
                        watchedActor17 = actor;
                    }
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
                    if (mode == "armed")
                    {
                        armed22 = null;
                        row["receipt"] = actual.Length == 1 ? (string)Product(PreviewType).GetMethod("Committed", Any)
                            .Invoke(null, new object[] { actual[0].Key }) : null;
                        row["afterUses"] = Uses(actor);
                        row["stillArmed"] = Toggle(actor).IsOn;
                        row["used"] = UsedAllowance(actor);
                        Expect((bool)row["fresh"] && (bool?)row["automatic"] == true && (bool?)row["noOrder"] == true &&
                            (int)row["armedUses"] > 1 && (int)row["afterUses"] == (int)row["armedUses"] - 1 &&
                            (bool)row["stillArmed"] && (bool)row["used"] && (string)row["receipt"] == "live/1/0" &&
                            (string)row["classification"] == "AutoUse", "selected automatic reload after arming");
                        Toggle(actor).IsOn = false;
                    }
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

        // Paired native hover notifications. Do not prime an estimate or set cursor text.
        private static string Hover19(UnitEntityData target, JObject row, string key)
        {
            target.View.HandleHoverChange(true);
            try
            {
                var text = (UnityEngine.Component)Member(Kingmaker.UI.AbilityTarget.PCCursor.Instance, "Text");
                var selected = Game.Instance.UI.SelectionManagerPC.SelectedUnits;
                row[key + "Readback"] = new JObject
                {
                    ["selected"] = new JArray(selected.Select(unit => unit.UniqueId)),
                    ["target"] = target.UniqueId, ["route"] = "HandleHoverChange",
                    ["gamepad"] = Game.Instance.IsControllerGamepad,
                    ["activeSelf"] = text.gameObject.activeSelf,
                    ["activeInHierarchy"] = text.gameObject.activeInHierarchy,
                    ["rawText"] = (string)Member(text, "text")
                };
                return text.gameObject.activeInHierarchy ? (string)Member(text, "text") : null;
            }
            finally { target.View.HandleHoverChange(false); }
        }

        private static bool ValidLast19(JObject row)
        {
            var ui = row["cursorReadback"];
            const string expected = "1 shot · Main hand · Empty\nNext reload · Paper · Free\n" +
                "Off hand · Loaded · Paper · Infused\nNext reload · Paper · Free\nOne infused shot per round.";
            return ui != null && (string)ui["route"] == "HandleHoverChange" && (bool?)ui["gamepad"] == false &&
                (bool?)ui["activeInHierarchy"] == true && (string)ui["rawText"] == expected &&
                (string)row["cursor"] == expected && (string)row["actor"] != null &&
                ui["selected"] is JArray && ui["selected"].Count() == 1 &&
                (string)ui["selected"][0] == (string)row["actor"] && (string)row["target"] != null &&
                (string)ui["target"] == (string)row["target"] && (bool?)row["handled"] == true &&
                (int?)row["uses"] == 1 && (int?)row["clickUses"] == 1 && (bool?)row["clickStable"] == true &&
                (int?)row["stock"]?["paperCartridges"] == 1 && JToken.DeepEquals(row["stock"], row["clickStock"]) &&
                (string)row["setup"] == "EP" && (bool?)row["freeMain"] == true && (bool?)row["paper"] == true;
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

        // Rendered captures predate e65221bd9, when every hand label priced the nominal
        // reload. Keep judging them as captured; current decisions use CurrentPaidLabel24.
        internal static bool PaidLabel24(JObject row,string mode,int count)
        {
            return MatchPaidLabel24(row,mode,count,false);
        }

        internal static bool CurrentPaidLabel24(JObject row,string mode,int count)
        {
            return MatchPaidLabel24(row,mode,count,true);
        }

        // The next-reload cost a hand label shows now, from the facts at the estimate:
        // a Wrecked gun, no stock of the selected supply or no way to free a hand
        // leaves no reload to price. Otherwise the fixture's reload costs `cost`.
        internal static string ReloadCost24(char gun,int stock,bool handling,string cost="Free")
        {
            return gun=='W' || stock<=0 || !handling ? "Unavailable" : cost;
        }

        internal static string ExpectedRefusal24(string test)
        {
            // Every refusal fixture: Wrecked pistols, or no stock of the selected supply.
            // The class case is not in paper mode and has no loose powder or balls.
            bool wrecked=test!="class" && test!="empty";
            int stock=test=="empty" || test=="class" ? 0 : 2;
            string cost=ReloadCost24(wrecked?'W':'E',stock,true,test=="class"?"Standard":"Free");
            string reason=test=="class"?"This character cannot fire this weapon right now.":
                test=="empty"?"No paper cartridges.":test=="limb"?"Only non-firearm attacks are available.":"Both pistols are Wrecked.";
            string load=test=="class"?"Loaded · Paper · Ordinary":"Empty";
            string supply=test=="class"?"Basic":"Paper";
            string state=load+"\nNext reload · "+supply+" · "+cost;
            return (test=="limb"?"1 attack":"×0")+" · Main hand · "+state+"\nOff hand · "+state+"\n"+reason;
        }

        internal static bool Refusal24(JObject row,string test)
        {
            return (string)row["cursorDecision"]?["label"]==ExpectedRefusal24(test) &&
                (bool?)row["cursorDecision"]?["stable"]==true;
        }

        private static bool MatchPaidLabel24(JObject row,string mode,int count,bool decision)
        {
            string setup=(string)row["setup"];
            if (setup==null || setup.Length!=2 || setup.Any(c=>"EOWP".IndexOf(c)<0)) return false;
            string Load(char code) => code=='P'?"Loaded · Paper · Infused":code=='O'?"Loaded · Paper · Ordinary":"Empty";
            string why=mode=="wrecked"?"This firearm is Wrecked.":
                mode=="twoPaid"?"One infused shot per round.":
                mode.StartsWith("spent",StringComparison.Ordinal)?(string)row["actorName"]+" already fired an infused shot this round.":
                mode=="grit"?"No ammunition left.":mode=="regain"?
                "Free a hand to reload.":"No paper cartridges.";
            int stock=(int?)row["stock"]?["paperCartridges"] ?? 0;
            bool handling=(bool?)row["handling"]==true;
            string Cost(char gun) => decision ? ReloadCost24(gun,stock,handling) : "Free";
            string expected=(count==1?"1 shot":"×"+count)+" · Main hand · "+Load(setup[0])+
                "\nNext reload · Paper · "+Cost(setup[0])+"\nOff hand · "+Load(setup[1])+"\nNext reload · Paper · "+
                Cost(setup[1])+"\n"+why;
            row["expectedLabel"]=expected;
            if (decision && row["cursorDecision"]!=null)
                return (string)row["cursorDecision"]["label"]==expected && (bool?)row["cursorDecision"]["stable"]==true &&
                    (int?)row["cursorDecision"]["count"]==count;
            return (string)row["cursor"]==expected && Visible22((JObject)row["cursorReadback"],
                (string)row["actor"],(string)row["target"],expected);
        }

        private IEnumerable<object> Refusals24(UnitEntityData actor,UnitEntityData victim,BlueprintAbilityResource grit,
            AmmunitionScope stock,JObject rows)
        {
            var other=StarterCompanion(Near(-3f,-2f));
            other.IsBrainActive=false;
            foreach(string test in new[]{"both-off","both-on","class","empty","limb"})
            {
                var who=test=="class"?other:actor;
                Game.Instance.IsPaused=true;
                who.Commands.InterruptAll(true);
                who.AutoUseAbility=null;
                if (who.Body.SecondaryHand.MaybeItem!=null) who.Body.SecondaryHand.RemoveItem(false);
                if (who.Body.PrimaryHand.MaybeItem!=null) who.Body.PrimaryHand.RemoveItem(false);
                var main=new ItemEntityWeapon(Firearm("Pistol"));
                var off=new ItemEntityWeapon(Firearm("Pistol"));
                who.Body.PrimaryHand.InsertItem(main);
                who.Body.SecondaryHand.InsertItem(off);
                foreach(var item in new[]{main,off})
                    SetState(item,test=="class"?PaperLoaded():test=="empty"?EmptyNormal():WreckedEmpty());
                if (who==actor)
                {
                    actor.Descriptor.Resources.Restore(grit);
                    PaperMode(who,true);
                    if (Toggle(who)!=null) Toggle(who).IsOn=false;
                    if (FullAttackArm(who)!=null) FullAttackArm(who).IsOn=false;
                    if (test=="empty" || test=="both-on") AutoUseReload(who);
                }
                stock.Exactly(0,0,test=="empty"?0:2);
                int limb=test=="limb"?who.Body.AddAdditionalLimb(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLargeBite)):-1;
                var row=new JObject {["actor"]=who.UniqueId,["target"]=victim.UniqueId,["mayFire"]=MayFire(who),
                    ["main"]=ItemProof(main),["off"]=ItemProof(off),["auto"]=who.AutoUseAbility!=null};
                rows["dual-"+test]=row;
                try
                {
                    Game.Instance.UI.SelectionManager.SelectUnit(who.View,true,false,false);
                    foreach(var w in Frames(5)) yield return w;
                    Decision24(who,main,off,stock,row,"cursor");
                    row["stock"]=stock.Counts();
                    row["expected"]=ExpectedRefusal24(test);
                    row["labelMatches"]=Refusal24(row,test);
                    row["visible"]=false;
                    row["inputReady"]=Game.Instance.UI.SelectionManagerPC.SelectedUnits.Count()==1 &&
                        ReferenceEquals(Game.Instance.UI.SelectionManagerPC.SelectedUnits.First(),who);
                    row["handled"]=(bool)row["inputReady"] &&
                        new ClickUnitHandler().OnClick(victim.View.gameObject,victim.Position,0);
                    var commands=who.Commands.Raw.Concat(who.Commands.Queue).Where(c=>c!=null && !c.IsFinished).ToArray();
                    row["commands"]=new JArray(commands.Select(c=>c.GetType().Name));
                    row["allowed"]=commands.OfType<UnitAttack>().Any(c=>ReferenceEquals(c.Target,victim));
                    Expect((bool)row["inputReady"] && (bool)row["labelMatches"] && MayFire(who)==(test!="class") &&
                        (test=="limb" ? (bool)row["allowed"] && (bool)row["handled"] : commands.Length==0),
                        "dual refusal "+test);
                }
                finally
                {
                    who.Commands.InterruptAll(true);
                    if(limb>=0) who.Body.RemoveAdditionalLimb(limb);
                }
            }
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

        private IEnumerator<object> GunChemistQuote23()
        {
            Game.Instance.IsPaused=true;
            var rows=new JObject();
            Record["orderControls"]=rows;
            FindProjectileLane(out var from,out var to);
            var silenced=SilenceOthers();
            try
            {
                foreach(bool lightning in new[]{false,true})
                    foreach(var w in Quote22(from,lightning,rows)) yield return w;
                Expect(QuotePair24(rows),"completed ordinary and Lightning quote controls");
            }
            finally { Restore(silenced); }
        }

        private IEnumerator<object> GunChemistDelivery23()
        {
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["orderControls"] = rows;
            FindProjectileLane(out var at,out var destination);
            var quiet=SilenceOthers();
            try
            {
                foreach(bool lightning in new[]{false,true})
                    foreach(var w in Quote22(at,lightning,rows)) yield return w;
                Expect(QuotePair24(rows),"completed ordinary and Lightning quote controls");
            }
            finally { Restore(quiet); }
            var actor = StarterCompanion(Near(2f,3f));
            actor.Descriptor.Stats.Intelligence.BaseValue=18;
            actor.Descriptor.Stats.Dexterity.BaseValue=18;
            Level(actor,ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid),5);
            actor.IsBrainActive=false;
            actor.Stats.AdditionalAttackBonus.BaseValue=100;
            observer.Shooters.Add(actor);
            observer.Units.Add(actor);
            SwitchSet(actor,0);
            // Match Recover17's Paper action economics before constructing either owner.
            var rapid = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolChoice);
            if (!actor.Descriptor.HasFact(rapid)) AddFeat(actor,RapidReloadPistolChoice);
            rows["rapidPistol"]=actor.Descriptor.HasFact(rapid);
            rows["isolated"]=IsolateAttackWitnesses(actor);
            var signal=Product(Factory19).GetMethod("Signal",Any);
            var deliver=Product("KingmakerGunslinger.Reloading.ReloadTestMusketAbilityLogic").GetMethod("Deliver",Any);
            var trace=Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.Observed23");
            try
            {
                trace.Patch(signal,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Signal19",Any)));
                trace.Patch(deliver,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Delay19",Any)));
                using (var stock=new AmmunitionScope())
                {
                    foreach(var w in MovePrice24(actor,stock,rows)) yield return w;
                    foreach (var w in DelayedOwnership22(actor,stock,rows,true)) yield return w;
                }
            }
            finally
            {
                trace.Unpatch(signal,Harmony12.HarmonyPatchType.Postfix,trace.Id);
                trace.Unpatch(deliver,Harmony12.HarmonyPatchType.Postfix,trace.Id);
                actor.Commands.InterruptAll(true);
                actor.AutoUseAbility=null;
                watchedActor17=null;
            }
            FindProjectileLane(out var start,out var end);
            foreach(string mode in new[]{"changed-during-holster","control"})
                foreach(var w in LightningHolsterPriceCase(start,rows,mode)) yield return w;
            var stale=rows["lightningHolsterPrice-changed-during-holster"];
            var paid=rows["lightningHolsterPrice-control"];
            Expect((int?)stale["pendingReservationsWhenChanged"]>0 && (int?)stale["reactionsWhenChanged"]==0 &&
                (int?)stale["reactionsOnActor"]==1 && (bool?)stale["usedMarkerOn"]==false &&
                JToken.DeepEquals(stale["ammunitionBefore"],stale["ammunitionAfter"]) &&
                (int?)paid["reactionsOnActor"]==1 && (bool?)paid["usedMarkerOn"]==true &&
                (int?)paid["ammunitionAfter"]?["paperCartridges"]==3,"Lightning reserved holster pair");
        }

        private IEnumerable<object> MovePrice24(UnitEntityData actor,AmmunitionScope stock,JObject rows)
        {
            var item=Equip(actor,Firearm("Pistol"));
            foreach (string mode in new[] {"disabledMove","manualMove","deadMove","liveMove"})
            {
                bool manual=mode=="manualMove", dead=mode=="deadMove", live=mode=="liveMove";
                var target=Killable(actor,actor.Position+actor.OrientationDirection*5f);
                try
                {
                    var row=new JObject();
                    rows[mode]=row;
                    Game.Instance.IsPaused=true;
                    actor.Commands.InterruptAll(true);
                    SetState(item,EmptyNormal());
                    Toggle(actor).IsOn=false;
                    PaperMode(actor,false);
                    stock.Exactly(1,1,0);
                    actor.CombatState.Cooldown.StandardAction=actor.CombatState.Cooldown.MoveAction=
                        actor.CombatState.Cooldown.SwiftAction=0;
                    AutoUseReload(actor);
                    Game.Instance.UI.SelectionManager.SelectUnit(actor.View,true,false,false);
                    UnitUseAbility cmd;
                    if (manual)
                    {
                        var data=actor.AutoUseAbility;
                        actor.AutoUseAbility=null;
                        cmd=new UnitUseAbility(data,new Kingmaker.Utility.TargetWrapper(actor)){CreatedByPlayer=true};
                        actor.Commands.Run(cmd);
                    }
                    else
                    {
                        row["handled"]=new ClickUnitHandler().OnClick(target.View.gameObject,target.Position,0);
                        cmd=actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>().FirstOrDefault(c=>!c.IsFinished);
                        if (mode=="disabledMove") actor.AutoUseAbility=null;
                    }
                    row["binding"]=Ownership22(cmd);
                    row["price"]=cmd?.Type.ToString();
                    row["initiallyActed"]=cmd?.IsActed;
                    row["before"]=stock.Counts();
                    if (cmd==null) { Expect(false,"missing Move command"); continue; }
                    var cast=Product(Factory19).GetMethod("Cast",Any).Invoke(null,new object[]{cmd.Spell});
                    row["quoted"]=cast!=null && ReferenceEquals(Member(cast,"Item"),item);
                    row["commandTarget"]=UnitName(cmd.TargetUnit);
                    row["actor"]=actor.UniqueId;
                    row["enemy"]=target.UniqueId;
                    row["issueFrame"]=UnityEngine.Time.frameCount;
                    row["aliveAtIssue"]=!target.Descriptor.State.IsDead && target.IsInGame;
                    row["uses"]=Uses(actor);
                    int shots=observer.Shots.Count;
                    long resumed=Counter(Factory19,"AutoReloadResumedAttacks");
                    if (dead)
                    {
                        // Run the native life controller on this disposable witness while
                        // commands are paused. Do not set the life-state field by hand.
                        target.Descriptor.State.Immortality.Release();
                        target.Descriptor.Damage=target.Descriptor.Stats.HitPoints.ModifiedValue+200;
                        var life=typeof(Kingmaker.Controllers.Units.UnitLifeController);
                        life.GetMethod("TickOnUnit",Any).Invoke(Activator.CreateInstance(life,true),new object[]{target});
                    }
                    row["lifeFrame"]=UnityEngine.Time.frameCount;
                    row["life"]=target.Descriptor.State.LifeState.ToString();
                    yield return null;
                    row["releaseFrame"]=UnityEngine.Time.frameCount;
                    row["deadAtRelease"]=target.Descriptor.State.IsDead;
                    row["finishedBeforeRelease"]=cmd.IsFinished;
                    row["actedBeforeRelease"]=cmd.IsActed;
                    row["autoAtRelease"]=actor.AutoUseAbility!=null;
                    row["sameQuote"]=ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon,item) &&
                        cmd.Type.ToString()=="Move" && JToken.DeepEquals(row["before"],stock.Counts());
                    row["ownerAtRelease"]=Ownership22(cmd);
                    if(live) QueueNatural(19);
                    Game.Instance.IsPaused=false;
                    double start=Now();
                    yield return Until("Move order",()=>cmd.IsFinished || Now()>start+8,25);
                    row["endFrame"]=UnityEngine.Time.frameCount;
                    row["move"]=actor.CombatState.Cooldown.MoveAction;
                    row["standard"]=actor.CombatState.Cooldown.StandardAction;
                    row["swift"]=actor.CombatState.Cooldown.SwiftAction;
                    row["terminal"]=cmd.Result.ToString();
                    row["acted"]=cmd.IsActed;
                    if(live) yield return Until("live Move continuation",()=>observer.Shots.Skip(shots).Any(p=>p.Key.Initiator==actor)||Now()>start+8,25);
                    yield return GameSeconds(.6);
                    Game.Instance.IsPaused=true;
                    row["after"]=stock.Counts();
                    row["item"]=ItemProof(item);
                    row["usesAfter"]=Uses(actor);
                    row["resumes"]=Counter(Factory19,"AutoReloadResumedAttacks")-resumed;
                    var rolls=observer.Shots.Skip(shots).Where(p=>p.Key.Initiator==actor).ToArray();
                    row["incoming"]=observer.Shots.Skip(shots).Count(p=>p.Key.Target==actor);
                    row["rolls"]=new JArray(rolls.Select(p=>new JObject {["target"]=UnitName(p.Key.Target),
                        ["item"]=Id19(p.Key.Weapon),["receipt"]=(string)Product(PreviewType).GetMethod("Committed",Any).Invoke(null,new object[]{p.Key})}));
                    bool valid=(bool)row["quoted"] && (string)row["price"]=="Move" &&
                        (bool?)row["initiallyActed"]==false && !(bool)row["actedBeforeRelease"] &&
                        (bool)row["aliveAtIssue"] && (bool)row["deadAtRelease"]==dead && (bool)row["sameQuote"] &&
                        (bool)row["autoAtRelease"]==(dead||live) && (int)row["incoming"]==0 && Uses(actor)==(int)row["uses"] &&
                        (manual || (bool?)row["handled"]==true && (bool?)row["binding"]["exact"]==true &&
                         (bool?)row["binding"]["accepted"]==true && (string)row["binding"]["target"]==target.UniqueId &&
                         (int)row["binding"]["item"]==Id19(item)) && (long)row["resumes"]==(live?1:0) &&
                        rolls.Length==(live?1:0) && (int)row["item"]["loadedRounds"]==(manual?1:0);
                    bool paid=manual||live;
                    Expect(valid && cmd.IsFinished && cmd.IsActed==paid &&
                        (paid ? (float)row["move"]>0 && (int)row["after"]["blackPowder"]==0 &&
                            (int)row["after"]["leadBalls"]==0 && (!live || rolls[0].Key.Target==target &&
                            rolls[0].Key.Weapon==item && (string)row["rolls"][0]["receipt"]=="ordinary/1/0") :
                            (float)row["move"]==0 && (float)row["standard"]==0 && (float)row["swift"]==0 &&
                            JToken.DeepEquals(row["before"],row["after"])),mode+" price and continuation");
                }
                finally
                {
                    CancelNatural();
                    actor.Commands.InterruptAll(true);
                    actor.AutoUseAbility=null;
                    RemoveWitness(target);
                    observer.Units.Remove(target);
                    spawned.Remove(target);
                }
            }
        }

        private IEnumerable<object> Quote22(UnityEngine.Vector3 from, bool lightning, JObject rows)
        {
            Game.Instance.IsPaused = true;
            var actor = Gunslinger("QuoteWitness", from, 1, 20);
            actor.IsBrainActive = false;
            var item = Equip(actor,Firearm("Pistol"));
            var foe = ThreateningFoe(actor,from + UnityEngine.Vector3.forward*1.3f,true);
            actor.Descriptor.Stats.HitPoints.AddModifier(500,(GameLogicComponent)null,Kingmaker.Enums.ModifierDescriptor.None);
            var deed = Member(ProductStatic(Bootstrap,"GunslingerClass"),"LightningReload");
            if (lightning) actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(deed,"Feature"));
            var ability = (Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)(lightning ?
                Member(deed,"Ability") : ProductStatic(Bootstrap,"ReloadTestMusketAbility"));
            var counter = new RollCounter { Attacker=foe, Target=actor };
            var row = new JObject();
            rows[lightning?"quote-Lightning":"quote-ordinary"] = row;
            try
            {
                using (var stock = new AmmunitionScope())
                using (Kingmaker.PubSubSystem.EventBus.Subscribe(counter))
                {
                    actor.AutoUseAbility = null;
                    PaperMode(actor,false);
                    SetRounds(item,false);
                    stock.Exactly(0,0,0);
                    Game.Instance.IsPaused=false;
                    foreach (var w in Engage(actor,foe)) yield return w;
                    yield return GameSeconds(0.3);
                    Game.Instance.IsPaused=true;
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction =
                        actor.CombatState.Cooldown.SwiftAction = 0;
                    var fact = actor.Descriptor.Abilities.GetAbility(ability);
                    if (fact == null) { row["missingAbility"]=true; Expect(false,"missing quote ability"); yield break; }
                    var data = new Kingmaker.UnitLogic.Abilities.AbilityData(fact);
                    row["initiallyLegal"]=data.IsAvailable;
                    var cmd = new UnitUseAbility(data,new Kingmaker.Utility.TargetWrapper(actor)){CreatedByPlayer=true};
                    var cast = Product(Factory19).GetMethod("Cast", Any).Invoke(null,new object[]{cmd.Spell});
                    row["registered"]=cast!=null;
                    row["quote"]=cast!=null && Member(cast,"Item")!=null;
                    row["price"]=cmd.Type.ToString();
                    row["foe"]=FoeBudget(foe);
                    stock.Exactly(1,1,0);
                    row["legal"]=cmd.Spell.IsAvailable;
                    row["repriced"]=(bool)Product(lightning?"KingmakerGunslinger.Deeds.LightningReloadPresentation":
                        "KingmakerGunslinger.Reloading.ReloadAbilityPresentation").GetMethod("OrderRepriced",Any)
                        .Invoke(null,new object[]{cmd.Spell});
                    row["before"]=stock.Counts();
                    actor.Commands.Run(cmd);
                    Game.Instance.IsPaused=false;
                    double start=Now();
                    yield return Until("missing quote",()=>cmd.IsFinished || Now()>9+start,25);
                    row["standard"]=actor.CombatState.Cooldown.StandardAction;
                    row["move"]=actor.CombatState.Cooldown.MoveAction;
                    row["swift"]=actor.CombatState.Cooldown.SwiftAction;
                    yield return GameSeconds(0.6);
                    Game.Instance.IsPaused=true;
                    row["after"]=stock.Counts();
                    row["acted"]=cmd.IsActed;
                    row["terminal"]=cmd.Result.ToString();
                    row["reactions"]=counter.Count;
                    row["committed"]=cast!=null && (bool)Member(cast,"Committed");
                    row["item"]=ItemProof(item);
                    row["spentWithoutQuote"]=!(bool)row["quote"] && (cmd.IsActed ||
                        (float)row["standard"]>0 || (float)row["move"]>0 || (float)row["swift"]>0);
                    Expect(!(bool)row["initiallyLegal"] && (bool)row["registered"] && !(bool)row["quote"] &&
                        (bool)row["legal"] && (bool)row["repriced"] && (string)row["terminal"]=="Interrupt" &&
                        counter.Count==0 && !(bool)row["committed"] && JToken.DeepEquals(row["before"],row["after"]) &&
                        !(bool)row["spentWithoutQuote"],"unquoted "+(lightning?"Lightning":"ordinary")+" action");
                    row["completed"]=true;
                }
            }
            finally { ReleaseWitness(actor,foe); }
        }

        internal static bool QuotePair24(JObject rows)
        {
            foreach (string key in new[]{"quote-ordinary","quote-Lightning"})
            {
                var x=rows[key];
                if ((bool?)x?["completed"]!=true || x["missingAbility"]!=null ||
                    (bool?)x["initiallyLegal"]!=false || (bool?)x["legal"]!=true ||
                    (bool?)x["quote"]!=false || (bool?)x["registered"]!=true || (bool?)x["repriced"]!=true ||
                    (string)x["terminal"]!="Interrupt" || (bool?)x["acted"]!=false || (bool?)x["committed"]!=false ||
                    (int?)x["reactions"]!=0 || (double?)x["standard"]!=0 || (double?)x["move"]!=0 ||
                    (double?)x["swift"]!=0 || x["before"]==null || !JToken.DeepEquals(x["before"],x["after"])) return false;
            }
            return true;
        }

        private const string OrderType22 = "KingmakerGunslinger.Firing.NativeFirearmAttackOrder";
        private static object Binding22(object command) => command == null ? null :
            Product(OrderType22).GetMethod("Get", Any).Invoke(null, new object[] { command });
        private static JObject delayed22, armed22;
        private static UnitEntityData victim22;
        private static UnitUseAbility successor22;
        private static UnitUseAbility active22;
        private static readonly List<object> tickets22 = new List<object>();

        private static JObject Ownership22(UnitUseAbility command)
        {
            var binding = Binding22(command);
            var order = binding == null ? null : Member(binding, "Order");
            if (order == null) return new JObject { ["accepted"] = false };
            return new JObject
            {
                ["command"] = Id19(command), ["order"] = Id19(order),
                ["target"]=UnitName((UnitEntityData)Member(order,"Target")),
                ["price"]=command.Type.ToString(),["binding"]=Id19(binding),
                ["exact"]=ReferenceEquals(Member(binding,"Actor"),Member(order,"Actor")) &&
                    ReferenceEquals(Member(binding,"Weapon"),Member(order,"Weapon")) &&
                    ReferenceEquals(Member(binding,"Target"),Member(order,"Target")) &&
                    ReferenceEquals(Member(order,"Owner"),command) &&
                    ReferenceEquals(Member(order,"CommandContainer"),command.Executor.Commands),
                ["mergedInto"]=Id19(Member(binding,"MergedInto")),
                ["actor"] = Id19(Member(order,"Actor")), ["item"] = Id19(Member(order,"Weapon")),
                ["container"] = Id19(Member(order,"CommandContainer")), ["owner"] = Id19(Member(order,"Owner")),
                ["submission"] = (long)Member(binding,"Submission"), ["frame"] = UnityEngine.Time.frameCount,
                ["cancelled"] = (bool)Member(order,"Cancelled"), ["accepted"] = (bool)Member(order,"Accepted")
            };
        }

        private static void Mark22(string kind, UnitUseAbility cmd, bool allowed)
        {
            if (delayed22 == null) return;
            ((JArray)delayed22["trace"]).Add(new JObject
            {
                ["command"] = Id19(cmd), ["frame"] = UnityEngine.Time.frameCount,
                ["kind"] = kind, ["approved"] = allowed, ["uses"] = Uses(watchedActor17),
                ["stock"] = new AmmunitionScope().Counts(), ["ownership"] = Ownership22(cmd),
                ["resumed"] = Counter(Factory19,"AutoReloadResumedAttacks")
            });
        }

        private static void Authority22(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext __0, bool __result)
        {
            if (delayed22 == null || !ReferenceEquals(__0.Caster,watchedActor17)) return;
            active22 = ReferenceEquals(__0.Ability, watchedReload17?.Spell) ? watchedReload17 :
                ReferenceEquals(__0.Ability, successor22?.Spell) ? successor22 : null;
            Mark22("authority", active22, __result);
        }
        private static void Reservation22(UnitEntityData __0, object __result)
        {
            if (delayed22 == null || !ReferenceEquals(__0, watchedActor17) || __result == null) return;
            var count = (int)Member(__result,"Reserved");
            Mark22("reservation", active22, count > 0);
            foreach (var e in ((System.Collections.IEnumerable)Member(__result,"Entries")).Cast<object>())
            {
                if (tickets22.Contains(e)) continue;
                tickets22.Add(e);
                ((JArray)delayed22["reservations"]).Add(new JObject
                {
                    ["command"] = Id19(active22), ["foe"] = UnitName((UnitEntityData)Member(e,"Foe")),
                    ["action"] = Member(e,"Action").ToString(), ["frame"] = (int)Member(e,"CreatedFrame")
                });
            }
        }

        private static UnitAttack resumed24;
        private static void Resume24(object __0, Kingmaker.UnitLogic.Commands.Base.UnitCommand __result)
        {
            if(delayed22==null || __result==null || !ReferenceEquals(Member(__0,"Executor"),watchedActor17)) return;
            var reload=(UnitUseAbility)Member(__0,"Reload");
            var binding=Member(__0,"Binding");
            var order=Member(binding,"Order");
            resumed24=__result as UnitAttack;
            ((JArray)delayed22["continuations"]).Add(new JObject {
                ["frame"]=UnityEngine.Time.frameCount, ["command"]=Id19(__result), ["reload"]=Id19(reload),
                ["order"]=Id19(order),["binding"]=Id19(binding),["submission"]=(long)Member(binding,"Submission"),
                ["exact"]=resumed24!=null && ReferenceEquals(Member(order,"Owner"),__result) &&
                    ReferenceEquals(Member(order,"Weapon"),watchedActor17.Body.PrimaryHand.MaybeWeapon) &&
                    ReferenceEquals(Member(order,"Target"),victim22) && ReferenceEquals(Member(order,"Actor"),watchedActor17) &&
                    ReferenceEquals(Member(order,"CommandContainer"),watchedActor17.Commands) &&
                    ReferenceEquals(resumed24.Target,victim22)
            });
        }

        private static void Merge24(UnitUseAbility __0, Kingmaker.UnitLogic.Commands.Base.UnitCommand __1,bool __2)
        {
            if(delayed22==null || !ReferenceEquals(__0?.Executor,watchedActor17)) return;
            ((JArray)delayed22["merges"]).Add(new JObject {
                ["proposed"]=Id19(__0),["previous"]=Id19(__1),["merged"]=__2,["frame"]=UnityEngine.Time.frameCount
            });
        }

        internal static bool Continuation24(JObject row)
        {
            string mode=(string)row["mode"];
            bool successor=mode=="transfer" || mode=="newOrder" || mode=="cancelB";
            bool active=mode=="valid" || mode=="transfer" || mode=="newOrder";
            var a=row["issue"];
            var owner=successor ? row["transfer"] : a;
            if ((bool?)row["freeAtIssue"]!=true || (string)row["priceAtTick"]!="Free" ||
                (bool?)a?["exact"]!=true || (string)a["price"]!="Free" || (bool?)a["accepted"]!=true ||
                (bool?)owner?["exact"]!=true || (bool?)owner["accepted"]!=true || (bool?)owner["cancelled"]!=false ||
                (string)owner["price"]!="Free" || (string)owner["target"]!=(string)row["target"] ||
                (string)a["target"]!=(string)row["target"] || (int?)owner["actor"]!=(int?)row["actorHash"] ||
                (int?)owner["item"]!=(int?)row["itemHash"] || (int?)owner["command"]!=(int?)owner["owner"] ||
                (int?)a["actor"]!=(int?)owner["actor"] || (int?)a["item"]!=(int?)owner["item"]) return false;
            if (successor && ((bool?)row["retained"]!=true || (int?)owner["command"]==(int?)a["command"] ||
                (int?)owner["container"]!=(int?)a["container"] || (long?)owner["submission"]<=(long?)a["submission"] ||
                ((int?)owner["order"]==(int?)a["order"])!=(mode!="newOrder") ||
                (mode=="newOrder" && (bool?)row["secondClick"]!=true))) return false;
            var rolls=row["rolls"] as JArray;
            var resumes=row["continuations"] as JArray;
            int n=active?1:0;
            if (rolls==null || resumes==null || resumes.Count!=n || rolls.Count!=n || (int?)row["actorRolls"]!=n) return false;
            if (!active) return true;
            var r=rolls[0];
            var c=resumes[0];
            return (bool?)c["exact"]==true && (int?)c["order"]==(int?)owner["order"] &&
                (int?)c["reload"]==(int?)owner["command"] && (long?)c["submission"]==(long?)owner["submission"] &&
                (int?)c["binding"]==(int?)owner["binding"] && (int?)c["command"]!=0 && (bool?)r["bound"]==true &&
                (int?)r["commandId"]==(int?)c["command"] && (string)r["actorId"]==(string)row["actor"] &&
                (string)r["targetId"]==(string)row["target"] && (int?)r["itemId"]==(int?)row["itemHash"] &&
                (string)r["hand"]=="primary" && (long?)r["receiptId"]>0 && (string)r["receipt"]=="live/1/0";
        }

        private static JObject Container25(UnitEntityData actor)
        {
            JObject DescribeCommand(Kingmaker.UnitLogic.Commands.Base.UnitCommand command)
            {
                if(command==null) return null;
                return new JObject { ["id"]=Id19(command),["class"]=command.GetType().Name,
                    ["target"]=UnitName((command as UnitAttack)?.Target),["finished"]=command.IsFinished,
                    ["acted"]=command.IsActed };
            }
            return new JObject { ["container"]=Id19(actor.Commands),
                ["previous"]=DescribeCommand(actor.Commands.PreviousCommand),
                ["active"]=new JArray(actor.Commands.Raw.Where(c=>c!=null).Select(c=>DescribeCommand(c))),
                ["queue"]=new JArray(actor.Commands.Queue.Where(c=>c!=null).Select(c=>DescribeCommand(c))) };
        }

        private static void Change22(JObject row)
        {
            var actor = watchedActor17;
            var cmd = watchedReload17;
            var spell = cmd.Spell;
            string mode = (string)row["mode"];
            row["priceAtTick"]=cmd.Type.ToString();
            row["retirementContainer"]=Container25(actor);
            row["moveAtTick"]=actor.CombatState.Cooldown.MoveAction;
            row["standardAtTick"]=actor.CombatState.Cooldown.StandardAction;
            row["autoAvailableAtTick"]=actor.GetAvailableAutoUseAbility()!=null;
            row["activeAtTick"]=new JArray(actor.Commands.Raw.Where(c=>c!=null && !c.IsFinished).Select(c=>Id19(c)));
            row["queueAtTick"]=new JArray(actor.Commands.Queue.Select(c=>Id19(c)));
            row["atTick"] = Ownership22(cmd);
            row["endedAtTick"] = cmd.IsFinished && cmd.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success;
            row["tickItem"] = ItemProof(actor.Body.PrimaryHand.MaybeWeapon);
            if (mode == "lost")
            {
                victim22.Descriptor.State.Immortality.Release();
                victim22.Descriptor.Damage = victim22.Descriptor.Stats.HitPoints.ModifiedValue + 200;
            }
            if (mode == "off") actor.AutoUseAbility = null;
            if (mode == "transfer" || mode == "cancelB" || mode == "newOrder")
            {
                if (mode == "newOrder")
                {
                    row["secondClick"] = new ClickUnitHandler().OnClick(victim22.View.gameObject, victim22.Position, 0);
                }
                else
                {
                    var proposed=UnitAttack.CreateAttackCommand(actor,victim22) as UnitUseAbility;
                    row["proposed"]=Id19(proposed);
                    if (proposed!=null) actor.Commands.Run(proposed);
                }
                var retained=actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>()
                    .Where(c=>!c.IsFinished && c!=cmd).Distinct().ToArray();
                row["retainedBindings"]=new JArray(retained.Select(Ownership22));
                var matches=retained.Where(c=>{
                    var binding=Binding22(c);
                    var order=binding==null ? null : Member(binding,"Order");
                    return order!=null && (bool)Member(order,"Accepted") && !(bool)Member(order,"Cancelled") &&
                        ReferenceEquals(Member(order,"Owner"),c) && ReferenceEquals(Member(binding,"Actor"),actor) &&
                        ReferenceEquals(Member(binding,"Weapon"),actor.Body.PrimaryHand.MaybeWeapon) &&
                        ReferenceEquals(Member(binding,"Target"),victim22) && ReferenceEquals(Member(order,"CommandContainer"),actor.Commands) &&
                        (long)Member(binding,"Submission")>(long)row["issue"]["submission"];
                }).ToArray();
                successor22=matches.Length==1 ? matches[0] : null;
                row["retained"]=successor22!=null;
                row["candidatePresent"]=successor22!=null;
                row["activeAfterSubmission"]=new JArray(actor.Commands.Raw.Where(c=>c!=null && !c.IsFinished).Select(c=>Id19(c)));
                row["queueAfterSubmission"]=new JArray(actor.Commands.Queue.Select(c=>Id19(c)));
                row["transfer"] = Ownership22(successor22);
                row["replacementContainer"]=Container25(actor);
                if (successor22 != null)
                {
                    row["mergeOld"] = (bool)Product(OrderType22).GetMethod("MayMergeReload", Any)
                        .Invoke(null, new object[]{cmd,successor22});
                    row["mergeNew"] = (bool)Product(OrderType22).GetMethod("MayMergeReload", Any)
                        .Invoke(null, new object[]{successor22,cmd});
                }
                row["ownerAfterTransfer"] = Ownership22(cmd);
            }
            row["repriced"] = (bool)Product("KingmakerGunslinger.Reloading.ReloadAbilityPresentation")
                .GetMethod("OrderRepriced", Any).Invoke(null,new object[]{spell});
            Mark22("change",cmd,true);
        }

        private static void AfterDelayed22(JObject row)
        {
            var cast = Product(Factory19).GetMethod("Cast", Any).Invoke(null,new object[]{watchedReload17.Spell});
            row["committedA"] = (bool)Member(cast,"Committed");
            row["terminalA"] = (bool)Member(cast,"Terminal");
            row["successorAfterA"] = Ownership22(successor22);
            row["afterA"] = ItemProof(watchedActor17.Body.PrimaryHand.MaybeWeapon);
            row["commitFrame"] = UnityEngine.Time.frameCount;
            row["ticketSettled"] = reactionTicket != null && (bool)Member(reactionTicket,"Resolved") &&
                (bool)Member(reactionTicket,"Authorizes");
            row["usesAfterA"] = Uses(watchedActor17);
            row["stockAfterA"] = new AmmunitionScope().Counts();
            Mark22("afterA",watchedReload17, (bool)row["committedA"]);
            if ((string)row["mode"] == "cancelB" && successor22 != null)
            {
                successor22.Interrupt();
                row["cancelledB"] = Ownership22(successor22);
            }
        }

        private static UnitEntityData withdrawing;
        private static UnitUseAbility withdrawnCommand;
        private static JObject withdrawal;

        private static JObject WithdrawalState(UnitEntityData actor)
        {
            var spare = actor.Body.SecondaryHand.MaybeItem as ItemEntityWeapon;
            var cd = actor.CombatState.Cooldown;
            return new JObject { ["uses"] = Uses(actor), ["standard"] = cd.StandardAction, ["move"] = cd.MoveAction,
                ["swift"] = cd.SwiftAction, ["opportunity"] = cd.AttackOfOpportunity, ["initiative"] = cd.Initiative,
                ["inventory"] = new AmmunitionScope().Counts(),
                ["spare"] = Id19(spare), ["spareRounds"] = spare == null ? 0 : (int)ItemProof(spare)["loadedRounds"],
                ["resumed"] = Counter(Factory19,"AutoReloadResumedAttacks"),
                ["rounds"] = ItemProof(actor.Body.PrimaryHand.MaybeWeapon)["loadedRounds"] };
        }

        // Observe a real brain submission. Withdraw the slot before the product's
        // normal Tick guard runs, never simulating Tick or interrupting the command.
        private static void WithdrawBeforeTick(Kingmaker.UnitLogic.Commands.Base.UnitCommand __instance)
        {
            if (withdrawing == null || withdrawnCommand != null || __instance.Executor != withdrawing ||
                !(__instance is UnitUseAbility cmd) || cmd.CreatedByPlayer ||
                !ReferenceEquals(cmd.Spell.Blueprint,ProductStatic(Bootstrap,"ReloadTestMusketAbility"))) return;
            var cast = Product(Factory19).GetMethod("Cast",Any).Invoke(null,new object[]{cmd.Spell});
            var binding = Binding22(cmd);
            var actor = withdrawing;
            withdrawnCommand = cmd;
            withdrawal["frame"] = UnityEngine.Time.frameCount;
            withdrawal["command"] = Id19(cmd);
            withdrawal["cast"] = Id19(cast);
            withdrawal["price"] = cmd.Type.ToString();
            withdrawal["bound"] = binding != null;
            withdrawal["noOrder"] = (binding == null || Member(binding,"Order") == null) &&
                Product(Factory19).GetMethod("PrecedesAttack",Any).Invoke(null,
                    new object[]{cmd,actor,actor.Body.PrimaryHand.MaybeWeapon}) == null;
            withdrawal["gun"] = Id19(actor.Body.PrimaryHand.MaybeWeapon);
            withdrawal["off"] = Id19(actor.Body.SecondaryHand.MaybeItem);
            withdrawal["quoted"] = cast != null && ReferenceEquals(Member(cast,"Command"),cmd) &&
                ReferenceEquals(Member(cast,"Item"),actor.Body.PrimaryHand.MaybeWeapon);
            withdrawal["brain"] = cast != null && (binding != null || (bool)Member(cast,"Automatic") || cmd.AiAction != null);
            withdrawal["present"] = actor.Commands.Raw.Contains(cmd) || actor.Commands.Queue.Contains(cmd);
            withdrawal["selected"] = actor.AutoUseAbility?.Blueprint == cmd.Spell.Blueprint;
            withdrawal["initiallyActed"] = cmd.IsActed;
            withdrawal["before"] = WithdrawalState(actor);
            actor.AutoUseAbility = null;
        }

        private static bool ValidWithdrawal(JObject row, bool dual)
        {
            var before = row["before"];
            return (bool?)row["selected"] == true && (bool?)row["initiallyActed"] == false &&
                (bool?)row["bound"] == !dual && (bool?)row["noOrder"] == true &&
                ((int?)row["off"] != 0) == dual && (int?)row["off"] != null &&
                ((int?)row["gun"] ?? 0) != 0 && (int?)row["gun"] == (int?)row["manualItem"]?["instanceHash"] &&
                (bool?)row["quoted"] == true && (bool?)row["brain"] == true && (bool?)row["present"] == true &&
                (bool?)row["acted"] == false && (bool?)row["finished"] == true && (bool?)row["withdrawn"] == true &&
                (string)row["terminal"] == "Interrupt" && (int?)row["rolls"] == 0 &&
                (int?)before?["spare"] == (int?)row["off"] && (int?)before?["spareRounds"] == (dual?1:0) &&
                (int?)before?["rounds"] == 0 && (int?)before["uses"] > 0 &&
                (int?)before["inventory"]?["leadBalls"] == 1 && (int?)before["inventory"]?["blackPowder"] == 1 &&
                before["move"] != null && before["standard"] != null && before["swift"] != null && before["resumed"] != null &&
                JToken.DeepEquals(before,row["after"]) && (bool?)row["sameSlot"] == true &&
                (string)row["manualResult"] == "Success" && (bool?)row["manualActed"] == true &&
                (string)row["manualPurpose"] == "Manual" && (int?)row["manualUses"] == (int?)before["uses"]-1 &&
                (int?)row["manualItem"]?["loadedRounds"] == 1 && (string)row["manualItem"]["layerStatus"] == "Present" &&
                (int?)row["manualStock"]?["leadBalls"] == 0 && (int?)row["manualStock"]?["blackPowder"] == 0;
        }

        private IEnumerable<object> StandaloneWithdrawal(JObject rows)
        {
            var tick = typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand).GetMethod("Tick",Any);
            var watch = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.WithdrawBeforeTick");
            watch.Patch(tick,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("WithdrawBeforeTick",Any))
                { prioritiy = Harmony12.Priority.First });
            try
            {
                using (var stock = new AmmunitionScope())
                foreach (bool dual in new[] { false,true })
                {
                    var actor = StarterCompanion(Near(-2f,dual?3f:-3f));
                    actor.Descriptor.Stats.Intelligence.BaseValue = 18;
                    Level(actor,ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                        ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid),5);
                    actor.IsBrainActive = false;
                    observer.Shooters.Add(actor);
                    observer.Units.Add(actor);
                    var gun = new ItemEntityWeapon(Firearm("Pistol"));
                    actor.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(gun);
                    SwitchSet(actor,0);
                    SetState(gun,EmptyNormal());
                    if (dual)
                    {
                        LevelWith(actor, Blueprint<BlueprintCharacterClass>("class"),1,new Pick[0],new JObject(),true);
                        HandlingFeats(actor);
                        actor.Descriptor.Resources.Restore(Blueprint<BlueprintAbilityResource>("grit"));
                        var off = new ItemEntityWeapon(Firearm("Pistol"));
                        actor.Body.SecondaryHand.InsertItem(off);
                        // Both empty with only Basic stock is refused by MayConstructAttack
                        // before the brain can offer an action. Give it a legal alternative
                        // and keep the preferred primary empty for the standalone auto cast.
                        SetState(off,PaperLoaded());
                        SelectionToggle(actor).IsOn = false;
                    }
                    var foe = Dummy(actor, actor.Position+actor.OrientationDirection*5f);
                    var row = new JObject { ["dual"] = dual, ["isolated"] = IsolateAttackWitnesses(actor,foe) };
                    rows[dual ? "withdrawDual" : "withdrawSingle"] = row;
                    try
                    {
                        Fight(actor,foe);
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(6.5);
                        Game.Instance.IsPaused = true;
                        stock.Exactly(1,1,0);
                        PaperMode(actor,false);
                        Toggle(actor).IsOn = true;
                        AutoUseReload(actor);
                        var data = actor.AutoUseAbility;
                        int start = observer.Shots.Count;
                        withdrawing = actor;
                        row["availableAtIssue"] = data != null && ReferenceEquals(actor.GetAvailableAutoUseAbility(),data);
                        row["initialState"] = WithdrawalState(actor);
                        row["initialGrit"] = Grit(actor);
                        withdrawal = row;
                        double began = Now();
                        using (var window = new BrainWindow(actor))
                        {
                            actor.IsBrainActive = true;
                            Game.Instance.IsPaused = false;
                            yield return Until("standalone withdrawal",()=>withdrawnCommand!=null || Now()>began+9,35);
                            Game.Instance.IsPaused = true;
                            actor.IsBrainActive = false;
                            row["brainWindow"] = window.Counts();
                        }
                        var cmd = withdrawnCommand;
                        if (cmd == null) { Expect(false,"missing standalone auto command "+dual); continue; }
                        row["after"] = WithdrawalState(actor);
                        row["terminal"] = cmd.Result.ToString();
                        row["acted"] = cmd.IsActed;
                        row["finished"] = cmd.IsFinished;
                        row["withdrawn"] = actor.AutoUseAbility == null;
                        row["rolls"] = observer.Shots.Skip(start).Count(s=>s.Key.Initiator==actor);
                        if (!cmd.IsFinished || cmd.IsActed) { Expect(false,"withdrawal failed "+dual); continue; }
                        var manual = new UnitUseAbility(data,new Kingmaker.Utility.TargetWrapper(actor)){CreatedByPlayer=true};
                        row["sameSlot"] = data != null && data.Blueprint == cmd.Spell.Blueprint &&
                            manual.Spell.Blueprint == data.Blueprint && actor.AutoUseAbility == null;
                        actor.Commands.Run(manual);
                        Game.Instance.IsPaused = false;
                        began = Now();
                        yield return Until("manual same slot",()=>manual.IsFinished || Now()>began+9,35);
                        yield return GameSeconds(.6);
                        Game.Instance.IsPaused = true;
                        var manualCast = Product(Factory19).GetMethod("Cast",Any).Invoke(null,new object[]{manual.Spell});
                        row["manualPurpose"] = manualCast==null?null:Member(manualCast,"Classification").ToString();
                        row["manualResult"] = manual.Result.ToString();
                        row["manualActed"] = manual.IsActed;
                        row["manualItem"] = ItemProof(gun);
                        row["manualStock"] = stock.Counts();
                        row["manualUses"] = Uses(actor);
                        row["valid"] = ValidWithdrawal(row,dual);
                        Expect((bool)row["valid"],"uncharged withdrawal and manual action "+dual);
                    }
                    finally
                    {
                        withdrawing = null;
                        withdrawal = null;
                        withdrawnCommand = null;
                        Game.Instance.IsPaused = true;
                        actor.IsBrainActive = false;
                        actor.Commands.InterruptAll(true);
                        actor.AutoUseAbility = null;
                        RemoveWitness(foe);
                    }
                }
            }
            finally { watch.Unpatch(tick,Harmony12.HarmonyPatchType.Prefix,watch.Id); }
        }

        private static ActivatableAbility reactionChoice;
        private static object reactionTicket;

        // This runs after Begin and the recheck, with an outstanding native loading ticket.
        private static void SwitchWhileReserved(UnitDescriptor __0, object __1, object __result)
        {
            if (reactionChoice == null || delayed22 == null || __0.Unit != watchedActor17 ||
                active22 != watchedReload17 || watchedReload17 == null || __result == null ||
                (int)Member(__result,"Reserved") != 1 || (bool)Member(__result,"Resolved")) return;
            var cmd = watchedReload17;
            var plan = Member(__1,"Plan");
            var check = Product("KingmakerGunslinger.Reloading.ReloadQueuedPlanBinding").GetMethod("IsCurrent",Any);
            var sample = new JObject {
                ["frame"] = UnityEngine.Time.frameCount, ["ticket"] = Id19(__result),
                ["command"] = Id19(cmd), ["quoted"] = (bool)check.Invoke(null,new[] {cmd.Spell,plan}),
                ["item"] = Id19(Member(__1,"Weapon")), ["armed"] = Toggle(__0.Unit).IsOn,
                ["before"] = reactionChoice.IsOn, ["uses"] = Uses(__0.Unit),
                ["stock"] = new AmmunitionScope().Counts() };
            reactionTicket = __result;
            reactionChoice.IsOn = true;
            sample["after"] = reactionChoice.IsOn;
            sample["stillReserved"] = !(bool)Member(__result,"Resolved");
            delayed22["duringReaction"] = sample;
        }

        private static bool LiveReactionChoice(JObject row)
        {
            var sample = row["duringReaction"];
            var item = row["afterA"];
            return sample != null && item != null && (bool?)sample["stillReserved"] == true &&
                (bool?)sample["quoted"] == true && (bool?)sample["armed"] == true &&
                (bool?)sample["before"] == false && (bool?)sample["after"] == true &&
                ((int?)sample["ticket"] ?? 0) != 0 && (bool?)row["ticketSettled"] == true &&
                (int?)sample["frame"] < (int?)row["commitFrame"] &&
                (int?)sample["command"] == (int?)row["issue"]?["command"] &&
                (int?)sample["item"] == (int?)item["instanceHash"] &&
                (int?)sample["item"] == (int?)row["itemHash"] &&
                (int?)sample["uses"] == (int?)row["uses"] && (int?)sample["uses"]-(int?)row["usesAfterA"] == 1 &&
                JToken.DeepEquals(sample["stock"],row["stock"]) && (int?)sample["stock"]?["paperCartridges"] == 1 &&
                (int?)row["stockAfterA"]?["paperCartridges"] == 0 &&
                (string)item["loadedAmmunition"] == "kmg.ammunition.paper-cartridge" &&
                (int?)item["loadedRounds"] == 1 && (string)item["layerStatus"] == "Present" &&
                ((string)item["record"]??"").Contains(";modifier=1;");
        }

        private IEnumerable<object> DelayedOwnership22(UnitEntityData actor, AmmunitionScope stock, JObject rows, bool focused=false, bool choicesOnly=false)
        {
            var item = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.PrimaryHand.InsertItem(item);
            actor.Descriptor.Stats.HitPoints.AddModifier(2000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            UnitEntityData foe = null;
            var pool = (BlueprintAbilityResource)Member(ProductStatic(GunChemistRuntimeType,"Blueprints"),"Resource");
            var probe = Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.Authority22");
            var provokeLoad = Product("KingmakerGunslinger.Reloading.ReloadTestMusketRuntime").GetMethod("ProvokeReload",Any);
            var check = Product(Factory19).GetMethod("MayDeliver",Any);
            var resume=Product(Factory19).GetMethod("ResumeAttack",Any);
            var merge=Product(OrderType22).GetMethod("Merged",Any);
            var provoke = Product("KingmakerGunslinger.Reloading.FirearmHandlingProvocation").GetMethods(Any)
                .Single(m => m.Name == "Provoke" && m.GetParameters().Length == 3);
            try
            {
                probe.Patch(provokeLoad,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("SwitchWhileReserved",Any)));
                probe.Patch(resume,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Resume24",Any)));
                probe.Patch(merge,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Merge24",Any)));
                probe.Patch(check,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Authority22",Any)));
                probe.Patch(provoke,null,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("Reservation22",Any)));
                foreach (string mode in choicesOnly ? new[]{"valid"} :
                    new[]{"lost","off","valid","transfer","cancelB","newOrder"})
                {
                    var row = new JObject { ["mode"] = mode, ["events"] = new JArray(), ["reservations"] = new JArray(),
                        ["trace"] = new JArray(), ["delay"] = true, ["actor"] = actor.UniqueId };
                    rows["deferred-" + mode] = row;
                    if (mode=="valid")
                    {
                        var set = ProductStatic(GunChemistRuntimeType, "Blueprints");
                        actor.Descriptor.AddFact((BlueprintFeature)Member(set,"ExplodingBullet"));
                        reactionChoice = Owned(actor,(BlueprintActivatableAbility)Member(set,"ExplodingBulletToggle"));
                        reactionChoice.IsOn = false;
                    }
                    resumed24=null;
                    row["actorHash"]=Id19(actor);
                    row["itemHash"]=Id19(item);
                    row["merges"]=new JArray();
                    row["continuations"]=new JArray();
                    actor.AutoUseAbility = null;
                    actor.Commands.InterruptAll(true);
                    victim22 = Killable(actor,actor.Position + actor.OrientationDirection * 5f);
                    if (foe!=null)
                    {
                        RemoveWitness(foe);
                        observer.Units.Remove(foe);
                        spawned.Remove(foe);
                    }
                    foe=ThreateningFoe(actor,actor.Position + UnityEngine.Vector3.right * 1.25f,false);
                    row["foe"]=foe.UniqueId;
                    foe.Descriptor.Stats.HitPoints.AddModifier(5000,(GameLogicComponent)null,Kingmaker.Enums.ModifierDescriptor.None);
                    actor.Descriptor.Resources.Restore(pool);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(focused && !UsedAllowance(actor) ? 0.6 : 6.5);
                    foreach (var w in Engage(actor,foe)) yield return w;
                    Game.Instance.IsPaused = true;
                    Fight(actor,victim22);
                    victim22.CombatState.AttackOfOpportunityCount = 0;
                    foe.CombatState.AttackOfOpportunityCount = 1;
                    row["engaged"] = actor.CombatState.EngagedBy.Contains(foe) && foe.CombatState.CanActInCombat &&
                        Kingmaker.Controllers.Combat.UnitEngagementExtension.IsEngage(foe,actor);
                    row["budget"] = foe.CombatState.AttackOfOpportunityCount;
                    row["target"] = victim22.UniqueId;
                    SetState(item,EmptyNormal());
                    PaperMode(actor,true);
                    stock.Exactly(0,0,1);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0;
                    AutoUseReload(actor);
                    Toggle(actor).IsOn = true;
                    Game.Instance.UI.SelectionManager.SelectUnit(actor.View,true,false,false);
                    row["uses"] = Uses(actor);
                    row["freeAtIssue"]=Free17(actor,item);
                    Expect((bool)row["freeAtIssue"], "match the free Paper opening control");
                    row["fresh"] = !UsedAllowance(actor) && Toggle(actor).IsOn;
                    row["before"] = ItemProof(item);
                    row["stock"] = stock.Counts();
                    tickets22.Clear();
                    watchedReload17 = successor22 = active22 = null;
                    watchedActor17 = actor;
                    delayed22 = reloadWatch17 = row;
                    long start = Counter(Factory19,"AutoReloadResumedAttacks");
                    row["initialResumed"] = start;
                    int shot = observer.Shots.Count;
                    var counter = new RollCounter { Attacker=foe, Target=actor };
                    using (Kingmaker.PubSubSystem.EventBus.Subscribe(counter))
                    {
                        row["handled"] = new ClickUnitHandler().OnClick(victim22.View.gameObject,victim22.Position,0);
                        var a = watchedReload17 = actor.Commands.Raw.OfType<UnitUseAbility>().FirstOrDefault(c=>!c.IsFinished);
                        row["issue"] = Ownership22(a);
                        QueueNatural(19);
                        Game.Instance.IsPaused = false;
                        double t = Now();
                        bool active = mode == "valid" || mode == "transfer" || mode == "newOrder";
                        yield return Until("deferred " + mode, () => Now() > t + 12 ||
                            row["terminalA"] != null && (!active || observer.Shots.Skip(shot).Any(p=>p.Key.Initiator==actor)),65);
                        yield return GameSeconds(1);
                        CancelNatural();
                        Game.Instance.IsPaused = true;
                        row["usesAfter"] = Uses(actor);
                        row["armedAfter"] = Toggle(actor).IsOn;
                        row["stockAfter"] = stock.Counts();
                        row["resumed"] = Counter(Factory19,"AutoReloadResumedAttacks") - start;
                        row["reactionRolls"] = counter.Count;
                        row["actorRolls"]=observer.Shots.Skip(shot).Count(p=>p.Key.Initiator==actor);
                        row["rolls"]=DischargesSince(shot,actor,item,resumed24);
                        if (!focused)
                        {
                            row["victimHpAfter"] = victim22.HPLeft;
                            row["resumedTargetAfter"] = resumed24?.Target?.UniqueId;
                            row["nonActorHits"] = observer.Shots.Skip(shot).Count(p =>
                                p.Key.Initiator != actor && p.Key.Target == victim22 && p.Key.IsHit);
                            Expect((int)row["nonActorHits"] == 0, "foreign attack against the delayed victim " + mode);
                        }
                        if (mode=="valid")
                        {
                            Expect(LiveReactionChoice(row),"discovery change during outstanding loading reaction");
                            reactionChoice.IsOn = false;
                            reactionChoice = null;
                            reactionTicket = null;
                        }
                        row["continuationValid"]=Continuation24(row);
                        for(int i=0;i<tickets22.Count;i++)
                            row["reservations"][i]["outcome"] = Member(tickets22[i],"Outcome").ToString();
                        var b = row["transfer"];
                        bool transfer = mode=="transfer" || mode=="cancelB";
                        bool bOK = !transfer && mode!="newOrder" || b != null && (bool?)b["accepted"] == true &&
                            (int?)b["command"] == (int?)b["owner"] && (int?)b["command"] != Id19(a) &&
                            (long?)b["submission"] > (long?)row["issue"]["submission"] &&
                            (int?)b["container"] == (int?)row["issue"]["container"] &&
                            ((int?)b["order"] == (int?)row["issue"]["order"]) == transfer &&
                            (bool?)row["successorAfterA"]?["cancelled"] == false &&
                            (mode!="cancelB" || (bool?)row["cancelledB"]?["cancelled"] == true);
                        row["ownershipValid"] = bOK;
                        int expected = active ? 1 : 0;
                        Expect((mode!="lost" || (bool?)row["deadAtRelease"]==true) &&
                            SamePreviewItem((JObject)row["tickItem"],(JObject)row["releaseItem"]) &&
                            JToken.DeepEquals(row["stock"],row["releaseStock"]) &&
                            bOK && (bool)row["handled"] && (bool?)row["endedAtTick"]==true &&
                            (bool?)row["issue"]["accepted"]==true && (bool?)row["heldUntilTick"]==true &&
                            (bool?)row["repriced"]==false && (bool)row["engaged"] && (bool)row["fresh"] &&
                            (int)row["budget"]==1 && (bool?)row["terminalA"]==true &&
                            (bool?)row["committedA"]==(mode=="valid") &&
                            (int?)row["usesAfterA"]==(int)row["uses"]-(mode=="valid"?1:0) &&
                            (int?)row["stockAfterA"]?["paperCartridges"]==(mode=="valid"?0:1) &&
                            row["trace"].Any(x=>(string)x["kind"]=="authority" && (int)x["command"]==Id19(a) &&
                                (bool)x["approved"]==(mode=="valid")) &&
                            (int)row["uses"]-(int)row["usesAfter"]==expected && (bool)row["armedAfter"] &&
                            (int)row["stockAfter"]["paperCartridges"]==1-expected &&
                            (long)row["resumed"]==expected && counter.Count==expected && tickets22.Count==expected &&
                            row["reservations"].All(x=>(string)x["foe"]==foe.UniqueId && (string)x["outcome"]=="Taken" &&
                                (int)x["command"]==Id19(mode=="valid"?a:successor22)) &&
                            (bool)row["continuationValid"],
                            "delayed authority " + mode);
                    }
                    delayed22 = reloadWatch17 = null;
                    Toggle(actor).IsOn = false;
                    actor.Commands.InterruptAll(true);
                    actor.AutoUseAbility = null;
                    RemoveWitness(victim22);
                    observer.Units.Remove(victim22);
                    spawned.Remove(victim22);
                }
            }
            finally
            {
                delayed22 = reloadWatch17 = null;
                watchedReload17 = successor22 = active22 = null;
                victim22 = null;
                tickets22.Clear();
                reactionChoice = null;
                reactionTicket = null;
                probe.Unpatch(provokeLoad,Harmony12.HarmonyPatchType.Postfix,probe.Id);
                probe.Unpatch(check,Harmony12.HarmonyPatchType.Postfix,probe.Id);
                probe.Unpatch(resume,Harmony12.HarmonyPatchType.Postfix,probe.Id);
                probe.Unpatch(merge,Harmony12.HarmonyPatchType.Postfix,probe.Id);
                resumed24=null;
                probe.Unpatch(provoke,Harmony12.HarmonyPatchType.Postfix,probe.Id);
                CancelNatural();
                if (foe != null)
                {
                    RemoveWitness(foe);
                    observer.Units.Remove(foe);
                    spawned.Remove(foe);
                }
                PaperMode(actor,false);
            }
        }

        private static JObject reloadWatch17;
        private static UnitEntityData watchedActor17;
        private static UnitUseAbility watchedReload17;

        private const string Factory19 = "KingmakerGunslinger.Firing.EmptyFirearmAttackCommandPatch";
        private static int Id19(object value) => value == null ? 0 :
            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);

        // Delay only the designated fixture iterator, never replace the delivery or its result.
        private static void Delay19(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext __0,
            ref IEnumerator<Kingmaker.UnitLogic.Abilities.Components.Base.AbilityDeliveryTarget> __result)
        {
            if (reloadWatch17 != null && (bool?)reloadWatch17["delay"] == true && watchedReload17 != null &&
                ReferenceEquals(__0.Ability, watchedReload17.Spell))
                __result = Pause19(__result, reloadWatch17);
        }

        private static IEnumerator<Kingmaker.UnitLogic.Abilities.Components.Base.AbilityDeliveryTarget> Pause19(
            IEnumerator<Kingmaker.UnitLogic.Abilities.Components.Base.AbilityDeliveryTarget> inner, JObject row)
        {
            using (inner)
            {
                for (int f = 0; f < 120 && (bool?)row["tick"] != true; f++) yield return null;
                row["heldUntilTick"] = (bool?)row["tick"] == true;
                if (ReferenceEquals(row, delayed22))
                {
                    Change22(row);
                    if ((string)row["mode"]=="lost")
                    {
                        // Damage alone is not death until the life-state controller runs.
                        for(int f=0;f<120 && !victim22.Descriptor.State.IsDead;f++) yield return null;
                        row["deadAtRelease"]=victim22.Descriptor.State.IsDead;
                    }
                    row["releaseFrame"]=UnityEngine.Time.frameCount;
                    row["releaseItem"]=ItemProof(watchedActor17.Body.PrimaryHand.MaybeWeapon);
                    row["releaseStock"]=new AmmunitionScope().Counts();
                    Mark22("release",watchedReload17,true);
                }
                while (inner.MoveNext())
                {
                    if (ReferenceEquals(row, delayed22) && inner.Current != null && row["terminalA"] == null) AfterDelayed22(row);
                    yield return inner.Current;
                }
                if (ReferenceEquals(row, delayed22) && row["terminalA"] == null) AfterDelayed22(row);
            }
        }

        private static void Signal19(UnitUseAbility __0)
        {
            if (reloadWatch17 == null || !ReferenceEquals(__0, watchedReload17)) return;
            Trace19("signal", __0.ExecutionProcess?.Context, null);
            var row = reloadWatch17;
            if ((bool?)row["delay"] == true && __0.IsFinished && row["scheduled"] == null)
            {
                row["scheduled"] = true;
                Game.Instance.ScheduleAction(() =>
                {
                    if (!ReferenceEquals(row, reloadWatch17)) return;
                    row["tick"] = true;
                    row["tickUses"] = Uses(watchedActor17);
                    row["tickStock"] = new AmmunitionScope().Counts();
                    row["tickResumed"] = Counter(Factory19, "AutoReloadResumedAttacks");
                    row["tickCancelled"] = Counter(Factory19, "AutoReloadCanceledAttacks");
                });
            }
        }

        private static void ObserveOccasion17(UnitDescriptor __0, ItemEntityWeapon __1,
            Kingmaker.UnitLogic.Abilities.AbilityData __2, Kingmaker.UnitLogic.Abilities.AbilityExecutionContext __3)
        {
            if (armed22 != null && __0.Unit == watchedActor17)
            {
                var cast = Product(Factory19).GetMethod("Cast", Any).Invoke(null,new object[]{__2});
                var command = cast == null ? null : (UnitUseAbility)Member(cast, "Command");
                armed22["automatic"] = command != null && !command.CreatedByPlayer;
                armed22["binding"] = Ownership22(command);
                armed22["classification"] = cast == null ? null : Member(cast,"Classification").ToString();
                armed22["noOrder"] = Binding22(command) != null && Member(Binding22(command),"Order") == null;
            }
            if (reloadWatch17 != null && __0.Unit == watchedActor17 && ReferenceEquals(__2, watchedReload17?.Spell))
                Trace19("decision", __3, __1);
        }

        private static void Trace19(string phase, Kingmaker.UnitLogic.Abilities.AbilityExecutionContext context, object item)
        {
            var cmd = watchedReload17;
            var cast = cmd == null ? null : Product(Factory19).GetMethod("Cast", Any).Invoke(null, new object[] { cmd.Spell });
            var events = (JArray)reloadWatch17["events"];
            events.Add(new JObject
            {
                ["phase"] = phase, ["index"] = events.Count, ["frame"] = UnityEngine.Time.frameCount,
                ["command"] = Id19(cmd), ["context"] = Id19(context),
                ["item"] = Id19(item ?? (cast == null ? null : Member(cast, "Item"))),
                ["exact"] = cast != null && context != null && ReferenceEquals(context, cmd.ExecutionProcess?.Context) &&
                    ReferenceEquals(Member(cast, "Command"), cmd) && ReferenceEquals(context.Ability, cmd.Spell) &&
                    ReferenceEquals(context.Caster, watchedActor17),
                ["ended"] = cast != null && (bool)Member(cast, "Ended"),
                ["committed"] = cast != null && (bool)Member(cast, "Committed"),
                ["classification"] = cast == null ? null : Member(cast, "Classification").ToString(),
                ["intent"] = Toggle(watchedActor17)?.IsOn, ["used"] = UsedAllowance(watchedActor17),
                ["uses"] = Uses(watchedActor17)
            });
        }

        private static bool ValidRecovery19(JObject row, bool chemist, bool late)
        {
            var ev = row["events"] as JArray;
            if (ev == null || ev.Count < 3 || (int?)row["command"] == null || (int?)row["command"] == 0 ||
                (int?)row["context"] == null || (int?)row["context"] == 0 || (int?)row["before"]?["instanceHash"] == null ||
                ev.Where((e,i) => (int?)e["index"] != i || (bool?)e["exact"] != true ||
                    (int?)e["command"] != (int?)row["command"] || (int?)e["context"] != (int?)row["context"] ||
                    (int?)e["item"] != (int?)row["before"]["instanceHash"]).Any()) return false;
            var decisions = ev.Where(e => (string)e["phase"] == "decision").ToArray();
            if (decisions.Length != 1 || (string)decisions[0]["classification"] != "Opening" ||
                (bool?)decisions[0]["committed"] != false || (bool?)ev.Last["ended"] != true ||
                (bool?)ev.Last["committed"] != true || (string)ev.Last["phase"] != "signal") return false;
            if (late && ((bool?)decisions[0]["ended"] != true || (bool?)ev[0]["ended"] != true ||
                (bool?)ev[0]["committed"] != false || (string)ev[0]["phase"] != "signal" ||
                (bool?)row["heldUntilTick"] != true || (bool?)row["tick"] != true ||
                (int?)row["tickUses"] != (int?)row["uses"] || !JToken.DeepEquals(row["tickStock"], row["stock"]) ||
                (long?)row["tickResumed"] != (long?)row["initialResumed"] ||
                (long?)row["tickCancelled"] != (long?)row["initialCancelled"])) return false;
            return !chemist || (bool?)row["spentBefore"] == false && (bool?)row["armedBefore"] == true &&
                (bool?)row["armedAfterClick"] == true && (bool?)decisions[0]["intent"] == true &&
                (bool?)decisions[0]["used"] == false && (int?)row["usesAfter"] > 0 &&
                (int?)row["uses"] - (int?)row["usesAfter"] == 1 && (bool?)row["armedAfter"] == true;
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
                    row["events"] = new JArray();
                    row["delay"] = chemist && !limb;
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
                    row["initialResumed"] = resumed;
                    row["initialCancelled"] = cancelled;
                    row["command"] = Id19(reload);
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
                    row["context"] = Id19(reload?.ExecutionProcess?.Context);
                    row["reloadResult"] = reload?.Result.ToString();
                    row["after"] = ItemProof(item);
                    row["rolls"] = DischargesSince(start, actor, item, command);
                    row["stockAfter"] = stock.Counts();
                    row["usesAfter"] = chemist ? Uses(actor) : 0;
                    row["timingAndPreference"] = ValidRecovery19(row, chemist, chemist && !limb);
                    Expect((bool)row["timingAndPreference"] && (int)row["misfire"] == 1 && (string)row["before"]["condition"] == "Broken" &&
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
            if (chemist) foreach(var wait in Refusals24(actor,target,grit,stock,rows)) yield return wait;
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
                    int initial=chemist?Uses(actor):0;
                    string setup = inactive ? (mode == "dry" ? "EO" : "WO") :
                        mode == "grit" ? "EE" : mode == "regain" ? "OE" : ordinary ? "OO" :
                        mode == "ordinary" ? "OP" : empty ? "EP" : "PP";
                    if (reverse) setup = new string(setup.Reverse().ToArray());
                    row["setup"] = setup;
                    row["actorName"]=actor.CharacterName;
                    for (int i = 0; i < 2; i++)
                    {
                        var item = i == 0 ? main : off;
                        if (setup[i] == 'W') SetState(item, WreckedEmpty());
                        if (setup[i] == 'P' || setup[i] == 'O')
                        {
                            selector.IsOn = i == 1;
                            if (next != null) next.IsOn = setup[i] == 'P';
                            if(setup[i]=='P')foreach(var w in EligiblePreparation(actor,row,"window"+i))yield return w;
                            row["load" + i] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                            row["prepared"+i]=ItemProof(item);
                            if (next != null) next.IsOn = false;
                        }
                    }
                    // Prepare the protected hand first. The hand that must be empty
                    // at issue is a separate paid donor in the following window.
                    if(spent)
                    {
                        foreach(var w in EligiblePreparation(actor,row,"donorWindow"))yield return w;
                        selector.IsOn=openOff;
                        next.IsOn=true;
                        row["priorLoad"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                        next.IsOn=false;
                        row["donor"]=ItemProof(openOff?off:main);
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor,target,openOff?off:main,0)); }
                        finally { CancelNatural(); }
                        Expect(LivePreparation(row["donor"]) && UsedAllowance(actor),key+" donor not spent");
                    }
                    // Full would pay to refill an empty pistol now and that
                    // paid round could not fire yet. Forecast it first, then
                    // provide a legitimate ordinary load in the opposite hand.
                    bool enhanced=mode=="spentEnhanced";
                    if(enhanced)
                    {
                        AutoUseReload(actor);
                        FullAttackArm(actor).IsOn=true;
                        Decision24(actor,main,off,stock,row,"heldForecast");
                        Expect((int?)row["heldForecastDecision"]["count"]==0 &&
                            (bool?)row["heldForecastDecision"]["stable"]==true,key+" blocked Full preview");
                        FullAttackArm(actor).IsOn=false;
                        selector.IsOn=openOff;
                        row["ordinaryBefore"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                        setup=setup.Replace('E','O');
                        row["setup"]=setup;
                    }
                    // Forward autoPaid buys at the opening reload, so Basic must be available.
                    // Reversed keeps this round's purchase from the main pistol: the off hand's
                    // reload is then ordinary and the scarce third attack is the limit.
                    if(mode=="autoPaid" && !reverse)foreach(var w in EligiblePreparation(actor,row,"openingWindow"))yield return w;
                    if(mode=="autoPaid" && reverse)
                    {
                        row["reversedPurchaseKept"]=PreparationSpent(actor);
                        row["reversedAllowanceFree"]=!UsedAllowance(actor);
                        Expect(PreparationSpent(actor) && !UsedAllowance(actor),key+" reversed keeps the paid Basic purchase");
                    }
                    row["initialUses"]=initial;
                    row["preparedUses"]=chemist?Uses(actor):0;
                    row["preparedStock"]=stock.Counts();
                    Expect((int)row["preparedUses"]==initial-setup.Count(c=>c=='P')-(spent?1:0) &&
                        (int)row["preparedStock"]["paperCartridges"]==5-setup.Count(c=>c=='P' || c=='O')-(spent?1:0) &&
                        (setup[0]!='P' || SamePaid22(row["prepared0"],ItemProof(main))) &&
                        (setup[1]!='P' || SamePaid22(row["prepared1"],ItemProof(off))),key+" exact paid preloads");
                    selector.IsOn = false;
                    AutoUseReload(actor);
                    if (mode == "spentEnhanced") FullAttackArm(actor).IsOn = true;
                    else if (next != null) next.IsOn = empty;
                    int spare = enhanced ? 0 : empty || mode == "wrecked" ? 1 : mode == "grit" || mode == "regain" ? 2 : 0;
                    stock.Exactly(0, 0, spare);
                    actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = 0f;
                    Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                    if (mode == "grit" || mode == "regain")
                    {
                        actor.Descriptor.Resources.Spend(grit, Grit(actor));
                        Decision24(actor,main,off,stock,row,"zeroCursor");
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
                            MatchCompleteHands22(row,"zeroCursor",mode,true),
                            key + " cannot promise future recovery");
                    }
                    if (mode == "autoPaid")
                        actor.Descriptor.Resources.Spend(pool, Math.Max(0, Uses(actor) - 1));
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
                    {
                        Decision24(actor,main,off,stock,row,"cursor");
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
                            (!empty || ((enhanced || (bool)row[openOff ? "freeOff" : "freeMain"]) &&
                                (mode == "spentEnhanced" ? FullAttackArm(actor).IsOn : next.IsOn))) &&
                            (bool)row["allowance"] == spent && Matches(row["primary"], setup[0]) &&
                            Matches(row["secondary"], setup[1]) && before.Count >= 3 &&
                            (string)before[0]["hand"] == "primary" && (string)before[1]["hand"] == "secondary" &&
                            (string)before[2]["hand"] == "primary";
                        Expect(ready, key + " prerequisites");
                        if (!ready) continue;
                        row["clickUses"] = chemist ? Uses(actor) : 0;
                        row["clickStock"] = stock.Counts();
                        row["clickStable"] = (int)row["uses"] == (int)row["clickUses"] &&
                            Game.Instance.UI.SelectionManagerPC.SelectedUnits.Count() == 1 &&
                            ReferenceEquals(Game.Instance.UI.SelectionManagerPC.SelectedUnits.First(), actor) &&
                            SamePreviewItem((JObject)row["primary"], ItemProof(main)) && SamePreviewItem((JObject)row["secondary"], ItemProof(off)) &&
                            Grit(actor) == (int)row["grit"] && JToken.DeepEquals(row["stock"], row["clickStock"]);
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
                            row["handled"] = (bool)row["clickStable"] && new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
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
                            row["labelMatches"] = mode == "autoPaid" ? MatchCompleteHands22(row,"cursor",mode,true) :
                                MatchPaidLabel24(row,mode,expected,true);
                            row["visible"]=false;
                            Expect((bool)row["labelMatches"], key + " complete label");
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
                            // A held shot and a paid preparation are independent.
                            // Full pays even now, Basic has already paid for the donor.
                            stock.Exactly(0, 0, 1);
                            selector.IsOn = openOff;
                            actor.AutoUseAbility = null;
                            var ability = (Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility)
                                ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                            var emptyItem = openOff ? off : main;
                            int balance = Uses(actor);
                            var slotData = new Kingmaker.UnitLogic.Abilities.AbilityData(actor.Descriptor.Abilities.GetAbility(ability));
                            var copies = new List<UnitUseAbility>();
                            foreach (bool cancelled in new[] { true, false })
                            {
                                var prep = new JObject { ["allowance"] = UsedAllowance(actor), ["uses"] = Uses(actor) };
                                row[cancelled ? "cancel" : "manual"] = prep;
                                prep["basicArmed"] = next.IsOn;
                                prep["fullArmed"] = FullAttackArm(actor)?.IsOn;
                                foreach (var w in ReloadByCommand(actor, ability, prep, cancelled, slotData, copies)) yield return w;
                                prep["privateCopy"] = !ReferenceEquals(slotData, copies.Last().Spell) &&
                                    (cancelled || !ReferenceEquals(copies.First().Spell, copies.Last().Spell));
                                Expect((bool)prep["privateCopy"], key + " shared slot data escaped");
                                prep["item"] = ItemProof(emptyItem);
                                prep["usesAfter"] = Uses(actor);
                                prep["stock"] = stock.Counts();
                                Expect((bool)prep["allowance"] && (bool?)prep["acted"] == !cancelled &&
                                    (int)prep["usesAfter"] == balance-(enhanced && !cancelled ? 1 : 0) &&
                                    (int)prep["stock"]["paperCartridges"] == (cancelled ? 1 : 0) &&
                                    (int?)prep["item"]["loadedRounds"]==(cancelled?0:1) &&
                                    (string)prep["item"]["layerStatus"]==(enhanced && !cancelled?"Present":"Absent"),
                                    key + " explicit preparation " + cancelled);
                            }
                            foreach(var w in EligiblePreparation(actor,row,"manualWindow"))yield return w;
                            var original=ItemProof(openOff?main:off);
                            QueueNatural(19);
                            try { Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(actor,target,emptyItem,0)); }
                            finally { CancelNatural(); }
                            Expect(UsedAllowance(actor)==enhanced && (int)ItemProof(emptyItem)["loadedRounds"]==0,key+" carried round discharge");
                            if(enhanced) foreach(var w in EligiblePreparation(actor,row,"freshWindow"))yield return w;
                            stock.Exactly(0,0,1);
                            selector.IsOn=openOff;
                            var fresh=new JObject();
                            row["manualFresh"]=fresh;
                            foreach(var w in ReloadByCommand(actor,ability,fresh,false,slotData,copies))yield return w;
                            fresh["item"]=ItemProof(emptyItem);
                            fresh["usesAfter"]=Uses(actor);
                            fresh["stock"]=stock.Counts();
                            Expect((bool?)fresh["acted"]==true && Uses(actor)==balance-(enhanced?2:1) &&
                                (int)fresh["stock"]["paperCartridges"]==0 && SamePaid22(original,ItemProof(openOff?main:off)) &&
                                LivePreparation(fresh["item"]) && copies.Count==3 && copies.Take(2).All(x=>!ReferenceEquals(x.Spell,copies[2].Spell)) &&
                                !ReferenceEquals(copies[2].Spell,slotData),
                                key+" fresh manual payment or command copy");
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
}
