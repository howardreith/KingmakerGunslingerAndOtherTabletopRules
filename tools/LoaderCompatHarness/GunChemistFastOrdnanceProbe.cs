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

        private IEnumerator<object> GunChemistFastOrdnance(bool playerOnly = false,bool contactsOnly=false)
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            if (set == null) throw new InvalidOperationException("the Gun Chemist did not start");
            var fastOrdnance = (BlueprintFeature)Member(set, "FastOrdnance");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            UnitEntityData chemist = playerOnly ? StarterCompanion(Near(3f, 0f)) : PersistentWitness(Near(3f, 0f));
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
                if (contactsOnly)
                {
                    foreach(var w in ObserveContacts(chemist,target,pistol,resource,nextReload,set,rows)) yield return w;
                    yield break;
                }
                if (playerOnly)
                {
                    rows["inputRoute"]=handlerOnly24?"handler only":"pointer hover and handler";
                    foreach (object step in Round2Step("desktop",rows,()=>PlayerFollowUps(rows,ammunition,rapid))) yield return step;
                    // Counter and impact checks have their own outcomes and fixture.
                    rows[handlerOnly24?"handlerCompleted":"desktopCompleted"]=rows["desktopFault"]==null &&
                        (bool?)rows["playerOrders"]?["chemist-basic"]?["handled"]==true;
                    Game.Instance.IsPaused = false;
                    ammunition.Exactly(20, 20, 20);
                    foreach (object step in Round2Step("impacts",rows,()=>
                        ObserveContacts(chemist,target,pistol,resource,nextReload,set,rows,true))) yield return step;
                    Expect(rows["impactsFault"]==null && rows["cue-1"]!=null,"missing independent impact observation");
                    RemoveWitness(target);
                    Game.Instance.IsPaused=false;
                    yield return Until("leave combat before counter rest",()=>!chemist.IsInCombat &&
                        !Game.Instance.Player.MainCharacter.Value.IsInCombat,30);
                    foreach (var w in Round2Step("party",rows,()=>Counters22(chemist,pistol,resource,ammunition,rows))) yield return w;
                    Expect(rows["partyFault"]==null && rows["counters"]?["rest"]!=null,"missing independent rest observation");
                    Expect((bool)rows[handlerOnly24?"handlerCompleted":"desktopCompleted"],"missing Basic handler click");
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

        private static bool ValidContact(JObject row, int code, bool miss, bool immune)
        {
            var attempts = row["attempts"] as JArray;
            if (attempts == null || attempts.Count == 0 || attempts.Count > 3 || (int?)row["activeAfter"] != 0 ||
                (int?)row["failures"] != 0 || (int?)row["itemAfter"]?["loadedRounds"] != 0 ||
                (int?)row["itemAfter"]?["instanceHash"] != (int?)row["item"]?["instanceHash"]) return false;
            foreach (var previous in attempts.Take(attempts.Count - 1))
                if ((bool?)previous["finished"] != true || (int?)previous["loadedRoundsAfter"] != 1 ||
                    !(previous["discharges"] is JArray) || previous["discharges"].Any() ||
                    (int?)previous["deliveries"] != 0 || (int?)previous["impacts"] != 0 ||
                    (int?)previous["rings"] != 0) return false;
            var last = attempts.Last as JObject;
            var rolls = last?["discharges"] as JArray;
            bool paid = code >= 0, delivered = paid && !miss;
            bool visible = delivered && !immune;
            int rings = visible && code == 1 ? 1 : 0;
            if (last == null || (bool?)last["finished"] != true || (string)last["result"] != "Success" ||
                (int?)last["loadedRoundsAfter"] != 0 || rolls == null || rolls.Count != 1 ||
                !BoundRoll(last, rolls[0], 0, paid ? "live" : "ordinary")) return false;
            var roll = rolls[0];
            string kind = code == 2 ? "Acid" : code == 3 ? "Force" : code == 4 ? "Holy" : "Fire";
            string expected = kind + "/" + (string)row["targetId"] + "/" + (string)row["actorId"] + "/" + code;
            return (string)roll["actorId"] == (string)row["actorId"] &&
                (string)roll["targetId"] == (string)row["targetId"] &&
                (int?)roll["itemId"] == (int?)row["item"]?["instanceHash"] &&
                (bool?)roll["observed"]?["hit"] == !miss && (bool?)roll["delivered"] == delivered &&
                (int?)row["liveDischargesDelta"] == (paid ? 1 : 0) &&
                (int?)row["deliveriesDelta"] == (delivered ? 1 : 0) && (int?)last["deliveries"] == (int?)row["deliveriesDelta"] &&
                (int?)row["impactCount"] == (visible ? 1 : 0) && (int?)last["impacts"] == (int?)row["impactCount"] &&
                (int?)row["rings"] == rings && (int?)last["rings"] == rings &&
                (visible ? (int?)roll["applied"] > 0 && (string)roll["contact"] == expected &&
                    (string)row["lastCue"] == expected : (int?)roll["applied"] == 0 && (string)roll["contact"] == null);
        }

        private static int rejectedLight26;
        private static void RejectLight26()
        {
            rejectedLight26++;
            throw new InvalidOperationException("controlled disposable visual fault");
        }

        private IEnumerable<object> ContactFault26(UnitEntityData actor,UnitEntityData target,ItemEntityWeapon pistol,
            BlueprintAbilityResource pool,ActivatableAbility next,JObject rows)
        {
            yield return GameSeconds(6.5);
            actor.Stats.AdditionalAttackBonus.BaseValue=100;
            PrepareLoad(actor,pistol,pool,next,true);
            int uses=Uses(actor);
            JArray Counts() => new JArray(new[]{"BlackPowder","LeadBall","PaperCartridge"}
                .Select(key=>Game.Instance.Player.Inventory.Count(Ammo(key))));
            var stock=Counts();
            var show=Product(CueType).GetMethod("Show",Any);
            var probe=Harmony12.HarmonyInstance.Create("KmgLoaderCompatHarness.LightFailure26");
            rejectedLight26=0;
            probe.Patch(show,new Harmony12.HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("RejectLight26",Any)));
            try
            {
                foreach(var wait in FireHeld(actor,target,rows,"cue-rejected-render")) yield return wait;
            }
            finally { probe.Unpatch(show,Harmony12.HarmonyPatchType.Prefix,probe.Id); }
            var row=(JObject)rows["cue-rejected-render"];
            row["faultsInjected"]=rejectedLight26;
            row["usesBefore"]=uses;
            row["usesAfter"]=Uses(actor);
            row["stockBefore"]=stock;
            row["stockAfter"]=Counts();
            var shots=((JArray)row["attempts"]).SelectMany(a=>a["discharges"]).ToArray();
            var last=(JObject)row["attempts"].Last;
            Expect(rejectedLight26==1 && (int)row["failures"]==1 && (int)row["activeAfter"]==0 &&
                (int)row["impactCount"]==0 && (long)row["liveDischargesDelta"]==1 &&
                (long)row["deliveriesDelta"]==1 && (int)row["itemAfter"]["loadedRounds"]==0 &&
                (int)row["usesAfter"]==uses && JToken.DeepEquals(row["stockAfter"],stock) &&
                shots.Length==1 && BoundRoll(last,shots[0],0,"live") && (bool)shots[0]["delivered"] &&
                (int)shots[0]["applied"]>0 && (string)shots[0]["contact"]==null &&
                (string)last["result"]=="Success","controlled rendering failure affected gameplay");
            yield return GameSeconds(6.5);
            PrepareLoad(actor,pistol,pool,next,true);
            int rings=Convert.ToInt32(ProductStatic(CueType,"Rings"));
            foreach(var wait in FireHeld(actor,target,rows,"cue-render-retry")) yield return wait;
            rows["cue-render-retry"]["rings"]=Convert.ToInt32(ProductStatic(CueType,"Rings"))-rings;
            Expect(ValidContact((JObject)rows["cue-render-retry"],0,false,false),"render recovery did not settle");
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
            int originalBonus = chemist.Stats.AdditionalAttackBonus.BaseValue;
            Vector3 was = rig == null ? Vector3.zero : rig.GetPosition();
            try
            {
                if (rig != null) rig.ScrollToImmediately((chemist.Position + target.Position) * 0.5f);
                foreach (int code in explosionOnly ? new[] { 1 } : new[] { -1, 0, 2, 3, 4, 1 })
                {
                    chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
                    yield return GameSeconds(6.5);
                    if(code==4) target.Descriptor.Alignment.Set(Kingmaker.Enums.Alignment.ChaoticEvil);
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
                    Expect(ValidContact((JObject)rows[label], code, false, false),
                        label + " missing or unrelated delivery, effect or cleanup");
                }
                if (!explosionOnly)
                {
                    var immunity = NativeFireImmunity();
                    if (immunity == null) throw new InvalidOperationException("No fire immunity control");
                    foreach (bool miss in new[] { true, false })
                    {
                        yield return GameSeconds(6.5);
                        var witness = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                        try
                        {
                            yield return GameSeconds(0.5);
                            if (!miss) witness.Descriptor.AddFact(immunity);
                            chemist.Stats.AdditionalAttackBonus.BaseValue = miss ? -100 : 100;
                            PrepareLoad(chemist, pistol, pool, next, true);
                            string label = miss ? "cue-miss" : "cue-immune";
                            int rings = Convert.ToInt32(ProductStatic(CueType, "Rings"));
                            foreach (var w in FireHeld(chemist, witness, rows, label)) yield return w;
                            rows[label]["rings"] = Convert.ToInt32(ProductStatic(CueType, "Rings")) - rings;
                            if (!miss) rows[label]["immunity"] = immunity.AssetGuid;
                            Expect(ValidContact((JObject)rows[label], 0, miss, !miss), label + " control failed");
                        }
                        finally { RemoveWitness(witness); }
                    }
                    foreach(var w in ContactFault26(chemist,target,pistol,pool,next,rows)) yield return w;
                }
            }
            finally
            {
                chemist.Stats.AdditionalAttackBonus.BaseValue = originalBonus;
                if (rig != null) rig.ScrollToImmediately(was);
            }
        }

        // Move only inside the foreground disposable player. Never synthesize a desktop
        // click or steal focus. Restore a pointer we still own after the native click.
        // Only the first proven player window can own this interaction.
        // Never rebase a failed interaction onto another app or a moved pointer.
        private sealed class Foreground24
        {
            internal long Window;
            internal uint Owner;
            internal string Failure;
            private int x, y;
            internal bool Stop(string reason)
            {
                if (Failure == null) Failure = reason;
                return false;
            }
            internal bool Check(long candidate, uint process, uint game, bool focused, int px, int py)
            {
                if (Failure != null) return false;
                if (!focused) return Stop("unity-unfocused");
                if (candidate == 0 || process == 0 || process != game) return Stop("foreign-or-unverified");
                if (Window == 0) { Window=candidate; Owner=process; Sent(px,py); }
                if (candidate != Window || process != Owner) return Stop("changed-window");
                return px==x && py==y || Stop("pointer-moved");
            }
            internal void Sent(int px, int py) { x=px; y=py; }
        }

        internal static bool SafePointer24(JObject sample)
        {
            var state = new Foreground24();
            if (!state.Check(11,7,7,true,50,50)) return false;
            state.Sent(60,60);
            bool second = state.Check((long)sample["window"],(uint)sample["pid"],7,
                (bool)sample["focus"],(int)sample["x"],(int)sample["y"]);
            // Simulate disposal after returning focus and the original sent position.
            bool dispose = state.Check(11,7,7,true,60,60);
            if (!second && dispose) throw new InvalidOperationException("Unsafe pointer restoration");
            return second && dispose;
        }

        private sealed class Pointer22 : IDisposable
        {
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
            private struct Point { internal int x,y; }
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
            private struct Rect { internal int l,t,r,b; }
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetCursorPos(out Point point);
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point point);
            [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rect rect);
            private readonly Foreground24 guard = new Foreground24();
            private Point original;
            private bool moved, disposed;
            private static bool aborted;
            internal string Status => guard.Failure ?? (aborted ? "interaction-aborted" : "own-foreground-window");
            private bool Stop(string reason) { aborted=true; return guard.Stop(reason); }
            internal bool Ready()
            {
                if (aborted || disposed) return false;
                IntPtr candidate=GetForegroundWindow();
                uint pid;
                Point now;
                if (candidate==IntPtr.Zero || GetWindowThreadProcessId(candidate,out pid)==0 ||
                    !GetCursorPos(out now)) return Stop("unverified-window-or-pointer");
                bool first = guard.Window==0;
                if (!guard.Check(candidate.ToInt64(),pid,(uint)System.Diagnostics.Process.GetCurrentProcess().Id,
                    Application.isFocused,now.x,now.y) || GetForegroundWindow()!=candidate)
                    return Stop("changed-window");
                if (first) original=now;
                return true;
            }
            internal bool Move(Vector3 point)
            {
                Rect rect;
                if (!Ready()) return false;
                var window=new IntPtr(guard.Window);
                if (!GetClientRect(window,out rect) || Screen.width<=0 || Screen.height<=0) return Stop("client");
                var p = new Point { x=Mathf.RoundToInt(point.x * rect.r / Screen.width),
                    y=Mathf.RoundToInt((Screen.height - 1 - point.y) * rect.b / Screen.height) };
                if (p.x < 30 || p.y < 30 || p.x >= rect.r-30 || p.y >= rect.b-30) return false;
                if (!ClientToScreen(window,ref p) || !Ready() || !SetCursorPos(p.x,p.y)) return Stop("move-refused");
                guard.Sent(p.x,p.y);
                moved=true;
                return Ready();
            }
            public void Dispose()
            {
                if (!disposed && moved && Ready() && !SetCursorPos(original.x,original.y)) Stop("restore-refused");
                disposed=true;
            }
        }

        internal static bool HasControl23(JObject row)
        {
            return !string.IsNullOrWhiteSpace((string)row?["cursor"]) &&
                (bool?)row["cursorReadback"]?["visible"]==true;
        }

        private static UnitEntityData Hit22()
        {
            var hit = Game.Instance.DefaultPointerController?.PointerOn;
            return hit == null ? null : hit.GetComponentInParent<Kingmaker.View.UnitEntityView>()?.EntityData;
        }
        private static JObject Cursor22(UnitEntityData actor, UnitEntityData target)
        {
            var game = Game.Instance;
            var native = Kingmaker.UI.AbilityTarget.PCCursor.Instance.Text;
            var display = Product(PreviewType + "+DesktopLabel");
            var text = display.GetField("caption",Any).GetValue(null) as TMPro.TextMeshProUGUI;
            if (native.gameObject.activeInHierarchy || text == null) text = native;
            var canvas = text.canvas;
            var chain = new JArray();
            float alpha = text.color.a * text.canvasRenderer.GetAlpha();
            bool enabled = canvas != null && canvas.isActiveAndEnabled;
            for(var tr = text.transform; tr != null; tr = tr.parent)
            {
                var group = tr.GetComponent<CanvasGroup>();
                if (group != null && group.enabled) alpha *= group.alpha;
                var c = tr.GetComponent<Canvas>();
                if (c != null && !c.isActiveAndEnabled) enabled = false;
                chain.Add(new JObject{["name"]=tr.name,["active"]=tr.gameObject.activeInHierarchy,
                    ["alpha"]=group?.alpha,["canvas"]=c?.enabled});
            }
            var cam = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var bounds = text.textBounds;
            var lo = RectTransformUtility.WorldToScreenPoint(cam,text.transform.TransformPoint(bounds.min));
            var hi = RectTransformUtility.WorldToScreenPoint(cam,text.transform.TransformPoint(bounds.max));
            var selected = game.UI.SelectionManagerPC.SelectedUnits;
            var source = display.GetField("source",Any).GetValue(null) as UnitEntityData;
            var panel=display.GetField("panel",Any).GetValue(null) as RectTransform;
            bool intercepts=panel!=null && panel.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).Any(g=>g.raycastTarget);
            return new JObject {
                ["frame"]=Time.frameCount,["selected"]=new JArray(selected.Select(a=>a.UniqueId)),
                ["panel"]=panel!=null && panel.gameObject.activeInHierarchy,["intercepts"]=intercepts,
                ["clipped"]=text.isTextOverflowing,
                ["actor"]=actor.UniqueId,["target"]=target.UniqueId,["hit"]=UnitName(Hit22()),
                ["source"]=UnitName(source),["focused"]=Application.isFocused,["paused"]=game.IsPaused,
                ["gamepad"]=game.IsControllerGamepad,["inGui"]=Kingmaker.Controllers.Clicks.PointerController.InGui,
                ["cursorTarget"]=UnitName((UnitEntityData)Member(game.CursorController,"m_UnitData")),
                ["position"]=Input.mousePosition.ToString(),["ancestors"]=chain,
                ["cursorType"]=source==null?"unconfirmed":"AttackCursor",["nativeActive"]=native.gameObject.activeInHierarchy,
                ["active"]=text.isActiveAndEnabled,["canvas"]=enabled,["alpha"]=alpha,["culled"]=text.canvasRenderer.cull,
                ["rawText"]=native.text,["text"]=text.text,["emitted"]=(string)display.GetField("emitted",Any).GetValue(null),
                ["bounds"]=new JArray(lo.x,lo.y,hi.x,hi.y),["screen"]=new JArray(Screen.width,Screen.height),
                ["onScreen"]=hi.x>lo.x && hi.y>lo.y && lo.x>=0 && lo.y>=0 && hi.x<=Screen.width && hi.y<=Screen.height
            };
        }
        internal static bool Visible22(JObject ui, string actor, string target, string expected)
        {
            return !string.IsNullOrEmpty(actor) && !string.IsNullOrEmpty(target) && !string.IsNullOrEmpty(expected) &&
                ui != null && (string)ui["source"]==actor && (string)ui["hit"]==target &&
                (string)ui["cursorTarget"]==target && (string)ui["cursorType"]=="AttackCursor" &&
                (bool?)ui["focused"]==true && (bool?)ui["inGui"]==false && (bool?)ui["gamepad"]==false &&
                ui["selected"] is JArray && ui["selected"].Count()==1 && (string)ui["selected"][0]==actor &&
                (bool?)ui["active"]==true && (bool?)ui["canvas"]==true && (bool?)ui["culled"]==false &&
                (double?)ui["alpha"]>=0.9 && (bool?)ui["onScreen"]==true &&
                (string)ui["emitted"]==expected && (string)ui["rawText"]==expected && (string)ui["text"]==expected &&
                (bool?)ui["held"]==true && (bool?)ui["stable"]==true && (bool?)ui["image"]==true;
        }

        private JObject HoverState22(UnitEntityData actor,AmmunitionScope stock)
        {
            return new JObject{
                ["selected"]=new JArray(Game.Instance.UI.SelectionManagerPC.SelectedUnits.Select(u=>u.UniqueId)),
                ["commands"]=new JArray(actor.Commands.Raw.Select(c=>Id19(c))),
                ["queue"]=new JArray(actor.Commands.Queue.Select(c=>Id19(c))),
                ["auto"]=Id19(actor.AutoUseAbility),["grit"]=Grit(actor),
                ["allowance"]=UsedAllowance(actor),["uses"]=Uses(actor),["stock"]=stock.Counts(),
                ["next"]=Toggle(actor)?.IsOn,["full"]=FullAttackArm(actor)?.IsOn,
                ["main"]=Id19(actor.Body.PrimaryHand.MaybeWeapon),["off"]=Id19(actor.Body.SecondaryHand.MaybeWeapon),
                ["banners"]=Counter(Eligibility17,"BannerCount")
            };
        }
        private bool handlerOnly24;

        private bool HandlerTarget24(Pointer22 pointer,UnitEntityData target)
        {
            return handlerOnly24 || pointer.Ready() && ReferenceEquals(Hit22(),target);
        }

        // The isolated handler fixture reads the decision directly using the
        // engine's actual hand sequence. This is never emitted or rendered evidence.
        private void Decision24(UnitEntityData actor,ItemEntityWeapon main,ItemEntityWeapon off,
            AmmunitionScope stock,JObject row,string key)
        {
            var before=HoverState22(actor,stock);
            var a=ItemProof(main);
            var b=off==null?null:ItemProof(off);
            var order=Order17(actor);
            // The public estimate includes the native additional-limb scan after
            // EnumerateAttacks. Read the estimate it just published in this handler-only
            // process. Never warm the cursor or enter this branch for a desktop test.
            int count=UnitAttack.EstimateFullAttacks(actor);
            object recent=Product(PreviewType).GetField("Recent",Any).GetValue(null);
            object[] args={actor,null};
            bool present=(bool)recent.GetType().GetMethod("TryGetValue").Invoke(recent,args);
            var estimate=args[1];
            string label=present?(string)Member(estimate,"Label"):null;
            var nativeOrder=present?(IList<ItemEntityWeapon>)Member(estimate,"Order"):null;
            var kinds=nativeOrder==null?new JArray():new JArray(nativeOrder.Select(x=>
                x!=null && ReferenceEquals(x,main)?"primary":x!=null && ReferenceEquals(x,off)?"secondary":"other"));
            var stable=JToken.DeepEquals(before,HoverState22(actor,stock)) && SamePreviewItem(a,ItemProof(main)) &&
                (off==null || SamePreviewItem(b,ItemProof(off)));
            row[key+"Decision"]=new JObject { ["count"]=count,["label"]=label,["order"]=order,["nativeOrder"]=kinds,
                ["stable"]=stable,["route"]="EstimateFullAttacks / direct game handler",["visible"]=false };
            Expect(stable && present && label!=null && ReferenceEquals(actor,Member(estimate,"Actor")) &&
                kinds.Count>=order.Count,"read-only native estimate "+key);
        }

        private string DecisionText24(JObject row,string key)
        {
            return handlerOnly24 ? (string)row[key+"Decision"]?["label"] : (string)row[key];
        }

        private IEnumerable<object> Hover22(UnitEntityData actor,UnitEntityData target, ItemEntityWeapon main,
            ItemEntityWeapon off,AmmunitionScope stock, JObject row,string key,string name,Pointer22 pointer)
        {
            if (handlerOnly24) { Decision24(actor,main,off,stock,row,key); yield break; }
            var rig = UnityEngine.Object.FindObjectOfType<Kingmaker.View.CameraRig>();
            if (rig == null || rig.Camera == null) throw new InvalidOperationException("Missing desktop camera");
            if (!pointer.Ready())
            {
                row[key+"Readback"]=new JObject {["visible"]=false,["desktop"]=pointer.Status,["focused"]=Application.isFocused};
                row[key]=JValue.CreateNull();
                yield break;
            }
            rig.ScrollToImmediately((actor.Position+target.Position)*0.5f);
            for(int i=0; i<4; i++) yield return null;
            var a = HoverState22(actor,stock);
            var ma=ItemProof(main);
            var oa=off==null?null:ItemProof(off);
            var attempts = new JArray();
            // Leave the unit between observations so the normal input controller
            // has to acquire the new target and calculate its own estimate.
            bool parked = false;
            bool left = false;
            int first = -1;
            bool held = false;
            var start = Input.mousePosition;
            bool InViewport(Vector3 p) => p.x>60 && p.x<Screen.width-60 && p.y>100 && p.y<Screen.height-80;
            bool InGame() => InViewport(Input.mousePosition) && !Kingmaker.Controllers.Clicks.PointerController.InGui &&
                !Game.Instance.IsControllerGamepad && Kingmaker.UI.Group.GroupController.Instance?.FullScreenEnabled!=true;
            bool Hidden()
            {
                var panel=Product(PreviewType+"+DesktopLabel").GetField("panel",Any).GetValue(null) as RectTransform;
                return panel==null || !panel.gameObject.activeInHierarchy;
            }
            for (int i=0;i<3 && pointer.Ready();i++)
            {
                if (InGame() && Hit22()==null && Hidden()) { left=true; break; }
                parked |= pointer.Move(new Vector3(Screen.width*(i==0 ? .33f : .63f),Screen.height*.63f,0));
                for(int j=0;j<5 && pointer.Ready();j++) yield return null;
            }
            if (left && pointer.Ready())
            {
                var mouse=Input.mousePosition;
                foreach(float height in new[]{.85f,.45f,1.15f,.15f})
                {
                    if(!pointer.Ready() || !InGame() || (Input.mousePosition-mouse).sqrMagnitude>1f) break;
                    Vector3 a0=rig.Camera.ScreenToWorldPoint(new Vector3(mouse.x,mouse.y,1f));
                    Vector3 a1=rig.Camera.ScreenToWorldPoint(new Vector3(mouse.x,mouse.y,50f));
                    if(Mathf.Abs(a1.y-a0.y)<0.001f) break;
                    var point=target.Position+Vector3.up*height;
                    var intercept=a0+(a1-a0)*((point.y-a0.y)/(a1.y-a0.y));
                    if((point-intercept).sqrMagnitude>35f*35f) break;
                    rig.ScrollToImmediately(rig.GetPosition()+point-intercept);
                    first=-1;
                    for(int i=0;i<15 && pointer.Ready();i++)
                    {
                        yield return null;
                        if(!InGame() || !ReferenceEquals(Hit22(),target)) { first=-1; continue; }
                        if(first<0) first=Time.frameCount;
                        if(Time.frameCount-first>=4) { held=true; break; }
                    }
                    attempts.Add(new JObject { ["route"]="camera",["height"]=height,["hit"]=UnitName(Hit22()),
                        ["pointer"]=Input.mousePosition.ToString(),["projected"]=rig.Camera.WorldToScreenPoint(point).ToString(),
                        ["frame"]=Time.frameCount });
                    if(held) break;
                }
                if (!held && pointer.Ready() && InGame())
                {
                    // The camera may be clamped near a boundary. Use the actual
                    // projected unit, never a fabricated hit or collider.
                    foreach(float height in new[]{.85f,.35f,1.25f})
                    {
                        var point=rig.Camera.WorldToScreenPoint(target.Position+Vector3.up*height);
                        if(!InViewport(point) || !pointer.Move(point)) continue;
                        parked=true;
                        first=-1;
                        for(int i=0;i<15 && pointer.Ready();i++)
                        {
                            yield return null;
                            if(!InGame() || !ReferenceEquals(Hit22(),target)) { first=-1; continue; }
                            if(first<0) first=Time.frameCount;
                            if(Time.frameCount-first>=4) { held=true; break; }
                        }
                        attempts.Add(new JObject { ["route"]="projection",["height"]=height,["hit"]=UnitName(Hit22()),
                            ["pointer"]=Input.mousePosition.ToString(),["projected"]=point.ToString(),["frame"]=Time.frameCount });
                        if(held) break;
                    }
                }
            }
            var ui = Cursor22(actor,target);
            row[key+"Readback"] = ui;
            ui["attempts"]=attempts;
            ui["moved"]=parked;
            ui["left"]=left;
            ui["startingPosition"]=start.ToString();
            ui["desktop"]=pointer.Status;
            ui["first"]=first;
            var photos = new JArray();
            foreach(var w in CaptureGc(photos,name+"-"+key)) yield return w;
            yield return null;
            var after = Cursor22(actor,target);
            ui["photos"]=photos;
            ui["after"]=after;
            ui["image"]=photos.Count==1 && ((string)photos[0]).EndsWith(".png") &&
                ((string)photos[0]).StartsWith("gun-chemist-ui-");
            ui["held"]=left && held && pointer.Ready() && ReferenceEquals(Hit22(),target) && (int)after["frame"]>(int)ui["frame"] &&
                (string)ui["text"]==(string)after["text"] && (bool)after["active"] && (bool)after["focused"] &&
                (bool)after["canvas"] && (bool)after["onScreen"] && (double)after["alpha"]>=.9 && !(bool)after["culled"] &&
                (string)after["source"]==actor.UniqueId && (string)after["cursorTarget"]==target.UniqueId;
            ui["before"]=a;
            ui["stateAfter"]=HoverState22(actor,stock);
            ui["stable"]=JToken.DeepEquals(a,ui["stateAfter"]) && SamePreviewItem(ma,ItemProof(main)) &&
                (off==null || SamePreviewItem(oa,ItemProof(off)));
            row[key+"Emitted"]=ui["emitted"];
            ui["visible"]=Visible22(ui,actor.UniqueId,target.UniqueId,(string)ui["emitted"]) &&
                (bool?)ui["intercepts"]==false && (bool?)after["intercepts"]==false &&
                (bool?)ui["clipped"]==false && (bool?)after["clipped"]==false;
            row[key]=(bool)ui["visible"]?ui["text"].DeepClone():JValue.CreateNull();
        }

        internal static bool CompleteHands22(JObject row, string key, string mode)
        {
            return MatchCompleteHands22(row,key,mode,false);
        }

        private static bool MatchCompleteHands22(JObject row, string key, string mode,bool decision)
        {
            bool zero=key=="zeroCursor";
            bool reverse=(string)row["setup"]=="PE";
            bool grit=mode=="grit";
            string a=zero?(grit?"Empty":"Loaded · Paper · Ordinary"):reverse?"Loaded · Paper · Infused":"Empty";
            string b=zero||reverse?"Empty":"Loaded · Paper · Infused";
            string count=zero?(grit?"×0":"1 shot"):reverse?"×2":"1 shot";
            string why=zero?"Both hands are occupied. Put one weapon away first to free a hand for reloading.":
                reverse?"No ammunition left.":"One infused shot per round.";
            string expected=count+" · Main hand · "+a+"\nNext reload · Paper · Free\nOff hand · "+b+
                "\nNext reload · Paper · Free\n"+why;
            if (decision && row[key+"Decision"]!=null)
                return (string)row[key+"Decision"]["label"]==expected && (bool?)row[key+"Decision"]["stable"]==true;
            return (string)row[key]==expected && Visible22((JObject)row[key+"Readback"],(string)row["actor"],
                (string)row["target"],expected) && (zero ? (int?)row["zeroGrit"]==0 :
                (string)row["setup"]==(reverse?"PE":"EP") && (bool?)row["handled"]==true &&
                (bool?)row["clickStable"]==true && (bool?)row["paper"]==true && (bool?)row["freeMain"]==true &&
                (int?)row["uses"]==1 && (int?)row["clickUses"]==1 && (int?)row["stock"]?["paperCartridges"]==1 &&
                JToken.DeepEquals(row["stock"],row["clickStock"]));
        }

        private IEnumerable<object> ObserveStance26(UnitEntityData actor, Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility stance,
            bool enabled, bool hasted, JObject transitions, string step)
        {
            stance.IsOn=enabled;
            // Native OnTurnOff may defer removing the buff until the next round.
            // Always settle the native stance before starting the read-only sample.
            Game.Instance.IsPaused=false;
            double started=Now();
            bool Applied() => actor.Descriptor.Buffs.RawFacts.Any(b=>b.Blueprint==stance.Blueprint.Buff);
            yield return Until("Rapid Shot transition",()=>Applied()==enabled || Now()-started>7.5,18);
            yield return GameSeconds(0.2);
            Game.Instance.IsPaused=true;
            var buffs=actor.Descriptor.Buffs.RawFacts.Select(b=>b.Blueprint).ToArray();
            var sample=new JObject { ["toggle"]=stance.IsOn,["applied"]=Applied(),["elapsed"]=Now()-started,
                ["haste"]=buffs.Any(b=>b.AssetGuid==NativeHasteBuff),
                ["buffs"]=new JArray(buffs.Select(b=>b.name)) };
            transitions[step+"Effects"]=sample;
            Expect(stance.IsOn==enabled && Applied()==enabled && (bool)sample["haste"]==hasted,
                "native effects not settled "+step);
        }

        private IEnumerable<object> Refusal22(UnitEntityData actor,UnitEntityData foe,AmmunitionScope stock,JObject rows)
        {
            var blocked = Product("KingmakerGunslinger.Firing.AutomaticAttackAvailability").GetMethod("Unavailable",Any);
            foreach(string mode in new[]{"wrecked","off","depleted","class","cone","other","spent"})
            {
                Game.Instance.IsPaused=true;
                var who=mode=="class"?StarterCompanion(Near(-2f,3f)):actor;
                who.Commands.InterruptAll(true);
                who.IsBrainActive=false;
                who.AutoUseAbility=null;
                var item = new ItemEntityWeapon(Firearm("Pistol"));
                who.Body.PrimaryHand.InsertItem(item);
                Game.Instance.UI.SelectionManager.SelectUnit(who.View,true,false,false);
                if (who==actor) { Toggle(actor).IsOn=false; PaperMode(actor,mode=="depleted"); }
                stock.Exactly(4,4,0);
                SetRounds(item,true);
                if (who==actor) blocked.Invoke(null,new object[]{who});
                string expected;
                if (mode=="cone")
                {
                    var t=Product("KingmakerGunslinger.Firearms.FirearmState");
                    var profile=ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog","DragonsBreathCartridge");
                    SetState(item,t.GetConstructors(Any).Single(c=>c.GetParameters().Length==4).Invoke(new object[]{
                        t.GetField("CurrentSchemaVersion",Any).GetValue(null),1,Member(profile,"LoadedAmmunition"),
                        Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"),"Normal")}));
                    expected="Dragon’s Breath requires the cone action.";
                }
                else if(mode=="spent")
                {
                    for(int i=0;i<2;i++)
                    {
                        SetState(item,EmptyNormal());
                        Toggle(actor).IsOn=true;
                        ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                        if(i==1) break;
                        QueueNatural(19);
                        try { Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(actor,foe,item,0)); }
                        finally { CancelNatural(); }
                    }
                    expected="One infused shot per round.";
                }
                else if(mode=="class") expected="This character cannot fire this weapon right now.";
                else if(mode=="off" || mode=="depleted")
                {
                    SetState(item,EmptyNormal());
                    if(mode=="depleted") AutoUseReload(who);
                    expected=mode=="off"?"Automatic reload is off.":"No paper cartridges.";
                }
                else
                {
                    SetState(item,WreckedEmpty());
                    expected=mode=="other"?"Other attack only.":"This firearm is Wrecked.";
                }
                int limb=mode=="other"?who.Body.AddAdditionalLimb(ResourcesLibrary.TryGetBlueprint<
                    Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>(NativeLargeBite)):-1;
                var row=new JObject{["actor"]=who.UniqueId,["target"]=foe.UniqueId,["expected"]=expected,
                    ["authorized"]=MayFire(who),["used"]=UsedAllowance(who),["item"]=ItemProof(item)};
                rows["refusal-"+mode]=row;
                float then=Time.realtimeSinceStartup;
                yield return Until("separate refusal",()=>Time.realtimeSinceStartup-then>3.2f,12);
                using(var p = new Pointer22())
                {
                    foreach(var w in Hover22(who,foe,item,null,stock,row,"cursor","refusal-"+mode,p)) yield return w;
                    string label=DecisionText24(row,"cursor");
                    long count=Counter(Eligibility17,"BannerCount");
                    row["blocked"]=(bool)blocked.Invoke(null,new object[]{who});
                    row["bannerDelta"]=Counter(Eligibility17,"BannerCount")-count;
                    if ((long)row["bannerDelta"]>0)
                    {
                        row["warning"]=(string)ProductStatic(Eligibility17,"LastBanner");
                        row["recipient"]=(string)ProductStatic(Eligibility17,"LastBannerActor");
                    }
                    row["sameTarget"]=!handlerOnly24 && p.Ready() && ReferenceEquals(Hit22(),foe);
                    row["handled"]=(handlerOnly24 || (bool)row["sameTarget"]) && new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler()
                        .OnClick(foe.View.gameObject,foe.Position,0);
                    row["queued"]=new JArray(who.Commands.Raw.Where(x=>x!=null && !x.IsFinished).Select(c=>c.GetType().Name));
                    row["accepted"]=row["queued"].Any();
                    row["reasonMatches"]=label!=null && label.EndsWith("\n"+expected,StringComparison.Ordinal) &&
                        label.Contains("\nNext reload · ") && (mode=="other"?!label.StartsWith("×0"):label.StartsWith("×0 · "));
                    row["visual"]=!handlerOnly24 && (bool)row["reasonMatches"];
                    Expect((bool)row["reasonMatches"] && (handlerOnly24 || (bool)row["sameTarget"]) && (bool)row["blocked"]==(mode!="other") &&
                        (bool)row["accepted"]==(mode=="other") && (mode!="class" || !MayFire(who)) &&
                        (mode!="spent" || UsedAllowance(who)), "refusal "+mode);
                }
                who.Commands.InterruptAll(true);
                if (limb>=0) who.Body.RemoveAdditionalLimb(limb);
            }
        }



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
                try
                {
                foe.IsBrainActive = false;
                foe.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.CantMove);
                foe.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                var haste = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(NativeHasteBuff);
                var hasteEffect = unit.Descriptor.AddBuff(haste, unit, TimeSpan.FromMinutes(3));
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
                    PaperMode(unit, paper && !miss);
                    if (toggle != null) toggle.IsOn = paid;
                    SetState(item, EmptyNormal());
                    ProductReload(unit, Ammo("BlackPowder"), Ammo("LeadBall"));
                    Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, false, false);
                    // No estimate warm-up. Exercise the patched native cursor and read its actual TMP field.
                    if (miss) PaperMode(unit, paper);
                    int available = paper && scenario != "autoOff" ? 2 : 1;
                    string label = (gunChemist ? "chemist-" : "gunslinger-") + scenario;
                    var row = new JObject { ["actorId"] = unit.UniqueId, ["targetId"] = foe.UniqueId,
                        ["input"] = "ClickUnitHandler.OnClick", ["auto"] = unit.AutoUseAbility != null,
                        ["supply"] = paper ? "paper" : "basic", ["flareBefore"] = inventory.Count(craft.Flare),
                        ["before"] = stock.Counts(), ["usesBefore"] = gunChemist ? Uses(unit) : 0, ["itemBefore"] = ItemProof(item),
                        ["standardBefore"] = unit.CombatState.Cooldown.StandardAction,
                        ["moveBefore"] = unit.CombatState.Cooldown.MoveAction };
                    controls[label] = row;
                    int shots = observer.Shots.Count;
                    int effects = Convert.ToInt32(ProductStatic(CueType, "Impacts"));
                    using (var pointer = new Pointer22())
                    {
                        foreach(var w in Hover22(unit,foe,item,null,stock,row,"cursor",label,pointer)) yield return w;
                        if (!handlerOnly24 && !HasControl23(row))
                        {
                            Expect(false,"Desktop control failed, inspect focus, hit and rendered hierarchy before matrix");
                            yield break;
                        }
                        row["inputRoute"]=handlerOnly24?"handler only":"pointer hover and handler";
                        row["sameTarget"]=!handlerOnly24 && pointer.Ready() && ReferenceEquals(Hit22(),foe);
                        row["handled"]=(handlerOnly24 || (bool)row["sameTarget"]) && new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler()
                            .OnClick(foe.View.gameObject,foe.Position,0);
                    }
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
                    row["commandResult"] = command?.Result.ToString();
                    row["finished"] = command != null && command.IsFinished;
                    row["acted"] = command != null && command.IsActed;
                    row["interrupted"] = command == null ||
                        command.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Interrupt;
                    row["action"] = command?.Type.ToString();
                    row["flareAfter"] = inventory.Count(craft.Flare);
                    var rolls = DischargesSince(shots, unit, item, command);
                    row["discharges"] = rolls;
                    row["mechanics"]=ClickMechanics22(row,available,paid,miss);
                    row["visible"]=ValidClick(row,available,paid,miss);
                    if (miss)
                    {
                        string expected=(paper?"×2":"1 shot")+" · Loaded · Basic · Infused\nNext reload · "+
                            (paper?"Paper · Free":"Basic · Move\nReloading takes a move action.");
                        row["expected"]=expected;
                        row["emittedCorrect"]=(string)row["cursorEmitted"]==expected;
                        Expect(DecisionText24(row,"cursor")==expected && (handlerOnly24 || (bool)row["emittedCorrect"]),label+" exact label");
                    }
                    Expect(handlerOnly24 ? (bool)row["mechanics"] && (int?)row["cursorDecision"]["count"]==available :
                        (bool)row["visible"],label + " decision, command, action or discharge mismatch");
                }
                // Same equipment throughout. Sample after each native change has taken effect.
                var transitions = new JObject();
                rows[gunChemist ? "chemistCursor" : "gunslingerCursor"] = transitions;
                unit.AutoUseAbility = new AbilityData(ability);
                if (toggle != null) toggle.IsOn = false;
                unit.Commands.InterruptAll(true);
                unit.CombatState.Cooldown.StandardAction = unit.CombatState.Cooldown.MoveAction = 0f;
                stock.Exactly(0, 0, 4);
                PaperMode(unit, true);
                SetState(item, EmptyNormal());
                ProductReload(unit, Ammo("BlackPowder"), Ammo("LeadBall"));
                if (hasteEffect != null) unit.Descriptor.Buffs.RemoveFact(hasteEffect);
                var rapidShot = FeatureNamed("RapidShotFeature", "RapidShot");
                if (rapidShot == null) throw new InvalidOperationException("Rapid Shot fixture unavailable");
                if (!unit.Descriptor.HasFact(rapidShot)) unit.Descriptor.Progression.Features.AddFeature(rapidShot);
                var stance = unit.Descriptor.ActivatableAbilities.Enumerable.Single(a =>
                    a.Blueprint.name.IndexOf("RapidShot", StringComparison.OrdinalIgnoreCase) >= 0);
                foreach(var w in ObserveStance26(unit,stance,false,false,transitions,"before")) yield return w;
                using (var pointer = new Pointer22())
                    foreach (var w in Hover22(unit,foe,item,null,stock,transitions,"before",gunChemist?"chemist":"gunslinger",pointer))
                        yield return w;
                var effect = unit.Descriptor.AddBuff(haste, unit, TimeSpan.FromMinutes(1));
                using (var pointer = new Pointer22())
                    foreach (var w in Hover22(unit,foe,item,null,stock,transitions,"haste",gunChemist?"chemist":"gunslinger",pointer))
                        yield return w;
                foreach(var w in ObserveStance26(unit,stance,true,true,transitions,"both")) yield return w;
                using (var pointer = new Pointer22())
                    foreach (var w in Hover22(unit,foe,item,null,stock,transitions,"both",gunChemist?"chemist":"gunslinger",pointer))
                        yield return w;
                stock.Exactly(0, 0, 1);
                using (var pointer = new Pointer22())
                    foreach (var w in Hover22(unit,foe,item,null,stock,transitions,"oneSpare",gunChemist?"chemist":"gunslinger",pointer))
                        yield return w;
                stock.Exactly(0, 0, 3);
                if (effect != null) unit.Descriptor.Buffs.RemoveFact(effect);
                using (var pointer = new Pointer22())
                    foreach (var w in Hover22(unit,foe,item,null,stock,transitions,"rapid",gunChemist?"chemist":"gunslinger",pointer))
                        yield return w;
                foreach(var w in ObserveStance26(unit,stance,false,false,transitions,"after")) yield return w;
                using (var pointer = new Pointer22())
                {
                    foreach (var w in Hover22(unit,foe,item,null,stock,transitions,"after",gunChemist?"chemist":"gunslinger",pointer))
                        yield return w;
                    if (!handlerOnly24 && (bool?)transitions["afterReadback"]?["visible"]==true && pointer.Ready())
                    {
                        // Use two different live acquisitions. No synthetic loss of
                        // OS focus, gamepad toggling or pointer event injection.
                        if(!gunChemist)
                        {
                            var main=Game.Instance.Player.MainCharacter.Value;
                            Game.Instance.UI.SelectionManager.SelectUnit(main.View,true,false,false);
                            foreach(var w in Frames(8)) yield return w;
                            var check=Cursor22(unit,foe);
                            transitions["selectionChange"]=check;
                            Expect(check["selected"].Count()==1 && (string)check["selected"][0]==main.UniqueId &&
                                !(bool)check["panel"],"previous cursor survived selection change");
                            if(pointer.Ready()) Game.Instance.UI.SelectionManager.SelectUnit(unit.View,true,false,false);
                        }
                        else
                        {
                            Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IServiceWindowUIHandler>(
                                h=>h.HandleOpenInventory());
                            foreach(var w in Frames(28)) yield return w;
                            var inventoryWindow=UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.Inventory>();
                            var check=Cursor22(unit,foe);
                            transitions["inventoryOpen"]=check;
                            check["shown"]=inventoryWindow!=null && inventoryWindow.IsShow;
                            check["fullScreen"]=Kingmaker.UI.Group.GroupController.Instance?.FullScreenEnabled;
                            Expect((bool)check["shown"] && (bool?)check["fullScreen"]==true && !(bool)check["panel"],
                                "modal window did not hide previous cursor");
                            if((bool)check["shown"] && pointer.Ready())
                            {
                                var tabs=UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.ServiceWindowTabs>();
                                if(tabs!=null) tabs.GetType().GetMethod("Hide",Any, null, Type.EmptyTypes,null).Invoke(tabs,null);
                                foreach(var w in Frames(25)) yield return w;
                                check["closed"]=inventoryWindow==null || !inventoryWindow.IsShow;
                                Expect((bool)check["closed"],"modal fixture still open");
                            }
                        }
                        foreach(var w in Frames(8)) yield return w;
                    }
                }
                Expect((DecisionText24(transitions,"before") ?? "").StartsWith("1 shot · ") &&
                    (DecisionText24(transitions,"haste") ?? "").StartsWith("×2 · ") &&
                    (DecisionText24(transitions,"both") ?? "").StartsWith("×3 · ") &&
                    (DecisionText24(transitions,"oneSpare") ?? "").StartsWith("×2 · ") &&
                    (DecisionText24(transitions,"oneSpare") ?? "").Contains("No ammunition left.") &&
                    (DecisionText24(transitions,"rapid") ?? "").StartsWith("×2 · ") &&
                    DecisionText24(transitions,"after") == DecisionText24(transitions,"before"), "cursor order did not follow live effects");
                if(gunChemist) foreach(var w in Refusal22(unit,foe,stock,controls)) yield return w;
                }
                finally
                {
                    unit.Commands.InterruptAll(true);
                    unit.AutoUseAbility=null;
                    RemoveWitness(foe);
                }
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
        private static bool BoundRoll(JObject row, JToken roll, int ordinal, string layer)
        {
            return roll != null && (bool?)roll["bound"] == true && (int?)roll["ordinal"] == ordinal &&
                (long?)roll["receiptId"] > 0 && (int?)roll["rollId"] != null &&
                (string)roll["hand"] == "primary" && (string)roll["receipt"] == layer + "/1/0" &&
                (int?)roll["commandId"] != null && (int?)roll["commandId"] == (int?)(row["command"] ?? row["commandId"]) &&
                (string)roll["actorId"] != null && (string)roll["actorId"] == (string)row["actorId"] &&
                (string)roll["targetId"] != null && (string)roll["targetId"] == (string)row["targetId"] &&
                (int?)roll["itemId"] != null && (int?)roll["itemId"] == (int?)row["itemBefore"]?["instanceHash"];
        }

        private static bool CommittedPair(JObject row, string opener, string follow)
        {
            var rolls = row["discharges"] as JArray;
            return rolls != null && rolls.Count == 2 && (string)row["commandResult"] == "Success" &&
                BoundRoll(row, rolls[0], 0, opener) && BoundRoll(row, rolls[1], 1, follow) &&
                (int)rolls[0]["rollId"] != (int)rolls[1]["rollId"] &&
                (long)rolls[0]["receiptId"] != (long)rolls[1]["receiptId"];
        }

        private static bool ValidClick(JObject row, int expected, bool paid, bool miss)
        {
            string text=(string)row["cursor"];
            return text!=null && text.StartsWith(expected==2?"×2 · ":"1 shot · ",StringComparison.Ordinal) &&
                ClickMechanics22(row,expected,paid,miss);
        }

        private static bool ClickMechanics22(JObject row, int expected, bool paid, bool miss)
        {
            var rolls = row["discharges"] as JArray;
            string first = paid ? "live" : "ordinary";
            bool full = expected == 2;
            return (bool?)row["handled"] == true && (bool?)row["finished"] == true && (bool?)row["acted"] == true &&
                (bool?)row["interrupted"] == false && (string)row["commandResult"] == "Success" &&
                (bool?)row["full"] == full && (string)row["action"] == "Standard" &&
                (double?)row["standardBefore"] == 0 && (double?)row["standardAfter"] > 0 &&
                (double?)row["moveBefore"] == 0 && (double?)row["moveAfter"] == 0 &&
                row["planned"] is JArray && row["planned"].Count() == expected &&
                row["planned"].All(x => (string)x == "primary") && rolls != null && rolls.Count == expected &&
                (full ? CommittedPair(row, first, "ordinary") : BoundRoll(row, rolls[0], 0, first)) &&
                (bool?)rolls[0]["observed"]?["hit"] == !miss && (!full || (bool?)rolls[1]["observed"]?["hit"] == true) &&
                (!miss || (int?)row["impactCount"] == 0) && (int?)row["usesBefore"] != null &&
                (int?)row["usesBefore"] == (int?)row["usesAfter"] && (!paid || (bool?)row["preference"] == true) &&
                (int?)row["before"]?["paperCartridges"] - (int?)row["after"]?["paperCartridges"] == expected - 1 &&
                (int?)row["flareBefore"] != null && (int?)row["flareBefore"] == (int?)row["flareAfter"] &&
                (int?)row["itemAfter"]?["loadedRounds"] == 0 &&
                (int?)row["itemBefore"]?["instanceHash"] == (int?)row["itemAfter"]?["instanceHash"];
        }

        private JArray DischargesSince(int start, UnitEntityData shooter, ItemEntityWeapon item, UnitAttack command)
        {
            var method = Product(PreviewType).GetMethod("Committed", Any);
            var result = new JArray();
            foreach (var pair in observer.Shots.Skip(start).Where(v =>
                v.Key.Initiator == shooter && ReferenceEquals(v.Key.Weapon, item)))
            {
                var binding = Product(PreviewType).GetMethod("CommitBinding", Any).Invoke(null, new object[] { pair.Key });
                var owner = binding == null ? null : Member(binding, "Command");
                bool bound = owner != null && ReferenceEquals(command, owner) &&
                    ReferenceEquals(Member(binding, "Actor"), shooter) && ReferenceEquals(command.Executor, shooter) &&
                    ReferenceEquals(Member(binding, "Target"), pair.Key.Target) &&
                    ReferenceEquals(command.Target, pair.Key.Target) && ReferenceEquals(Member(binding, "Item"), item);
                result.Add(new JObject
                {
                    ["bound"] = bound, ["ordinal"] = !bound ? -1 : (int)Member(binding, "Index"),
                    ["commandId"] = !bound ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner),
                    ["receiptId"] = !bound ? 0 : (long)Member(binding, "Sequence"),
                    ["hand"] = !bound ? null : ReferenceEquals(Member(binding, "Slot"), shooter.Body.PrimaryHand)
                        ? "primary" : ReferenceEquals(Member(binding, "Slot"), shooter.Body.SecondaryHand) ? "secondary" : "other",
                    ["delivered"] = bound && (bool)Member(binding, "Delivered"),
                    ["applied"] = !bound ? 0 : (int)Member(binding, "Applied"),
                    ["contact"] = !bound ? null : (string)Member(binding, "Contact"),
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
            row["discharges"] = DischargesSince(shots, shooter, pistol, command);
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
