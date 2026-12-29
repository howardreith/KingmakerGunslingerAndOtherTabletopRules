using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.Tooltip;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using InventoryWindowGc = Kingmaker.UI.ServiceWindow.Inventory;
using InventorySlotGc = Kingmaker.UI.ServiceWindow.ItemSlot;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC12, the real game surfaces (native screenshots for owner review; the structured rows record
    /// what each surface drew). The native level-up screen's class phase with the Alchemist's archetype list, the Gun
    /// Chemist row (does it draw any picture?), its description panel and its tooltip; the level-2 discovery selection with
    /// the converted discoveries; a level-8 Gun Chemist party companion selected: the activatable palette with Infuse Next
    /// Reload and Infuse Full Attack off and on, a toggle tooltip, the palette with no uses left, the abilities palette (the
    /// two recipes, Clear Misfire, the Dragon's Breath action) and a recipe tooltip; the inventory with both cartridge stacks
    /// and an infused loaded pistol, each with its tooltip; a refused second infused shot's warning; and the Dragon's
    /// Breath action selected for targeting. Nothing is saved.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        // Checks only. ItemProof includes the instant of sampling as well as the
        // absolute expiry. Preserve the latter and every field of the actual load.
        internal static bool SamePreviewItem(JObject before, JObject after)
        {
            if (before == null || after == null || before["instanceHash"] == null ||
                before["observedTicks"] == null || after["observedTicks"] == null ||
                (long)before["observedTicks"] > (long)after["observedTicks"] ||
                ((string)before["layerStatus"] == "Present" && (before["deadlineTicks"] == null ||
                    (long)after["observedTicks"] >= (long)before["deadlineTicks"]))) return false;
            var comparison = (JObject)after.DeepClone();
            comparison["observedTicks"] = before["observedTicks"].DeepClone();
            if (before["remainingSeconds"] != null)
            {
                if (after["remainingSeconds"] == null || (long)after["remainingSeconds"] < 0 ||
                    (long)after["remainingSeconds"] > (long)before["remainingSeconds"]) return false;
                comparison["remainingSeconds"] = before["remainingSeconds"].DeepClone();
            }
            return JToken.DeepEquals(before, comparison);
        }

        private IEnumerable<object> Counters22(UnitEntityData unit, ItemEntityWeapon item, BlueprintAbilityResource pool,
            AmmunitionScope stock, JObject rows)
        {
            var row = new JObject { ["actor"]=unit.UniqueId };
            rows["counters"]=row;
            var levelOne=StarterCompanion(Near(2f,2f));
            levelOne.Descriptor.Stats.Intelligence.BaseValue=16;
            Level(levelOne,ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                ChemistArchetype(),1);
            levelOne.IsBrainActive=false;
            row["levelOne"]=new JObject { ["intelligence"]=levelOne.Descriptor.Stats.Intelligence.ModifiedValue,
                ["maximum"]=pool.GetMaxAmount(levelOne.Descriptor),["uses"]=Uses(levelOne),
                ["display"]=Toggle(levelOne)?.ResourceCount };
            Expect((int?)row["levelOne"]["intelligence"]==16 && (int?)row["levelOne"]["maximum"]==4 &&
                Uses(levelOne)==4 && Toggle(levelOne)?.ResourceCount==4,"level 1 Int 16 balance");
            var photos = new JArray();
            row["photos"]=photos;
            Game.Instance.IsPaused=true;
            unit.Commands.InterruptAll(true);
            unit.AutoUseAbility=null;
            unit.Descriptor.Resources.Restore(pool);
            PaperMode(unit,true);
            stock.Exactly(0,0,6);
            SetState(item,EmptyNormal());
            var next=Toggle(unit);
            var full=FullAttackArm(unit);
            if (next==null || full==null) { Expect(false,"missing preference"); yield break; }
            full.IsOn=false;
            int maximum=Uses(unit);
            row["maximum"]=pool.GetMaxAmount(unit.Descriptor);
            Expect(maximum>1 && maximum==(int)row["maximum"],"counter fixture initial maximum");
            unit.Descriptor.Resources.Spend(pool,Math.Max(0,maximum-5));
            next.IsOn=true;
            SelectAsPlayer(unit);
            foreach(object w in Frames(24)) yield return w;
            var bar = ActionBarManager.Instance;
            var menu = bar?.Group.GroupElements.SingleOrDefault(s=>s.SlotType==ActionBarSlotType.ActivatableAbility);
            if(menu==null) { Expect(false,"missing HUD palette"); yield break; }
            try
            {
                foreach(string point in new[]{"five","four","three","two","one","zero","rest"})
                {
                    if(point=="four" || point=="three" || point=="two" || point=="one")
                    {
                        // A genuine manual purchase for a fresh held item. Preserve
                        // each earlier paid item instead of clearing its layer.
                        var main=unit.Body.PrimaryHand;
                        int prior=Uses(unit);
                        if(menu.ToggleState) menu.OnClick();
                        if(point=="four") full.IsOn=true;
                        if(point=="two") next.IsOn=true;
                        var step=new JObject { ["prior"]=prior, ["afterSwitch"]=Uses(unit),
                            ["full"]=full.IsOn, ["next"]=next.IsOn, ["beforeStock"]=stock.Counts() };
                        row[point+"Purchase"]=step;
                        main.RemoveItem(false);
                        var spare=new ItemEntityWeapon(Firearm("Pistol"));
                        main.InsertItem(spare);
                        SetState(spare,EmptyNormal());
                        if(point=="three")
                        {
                            step["purchased"]=PreparationSpent(unit);
                            Expect((bool)step["purchased"] && full.IsOn,"Full retry lost the original window");
                        }
                        else foreach(var w in EligiblePreparation(unit,step,"window")) yield return w;
                        step["reload"]=ProductReload(unit,Ammo("BlackPowder"),Ammo("LeadBall"));
                        step["after"]=Uses(unit);
                        step["loaded"]=ItemProof(spare);
                        step["afterStock"]=stock.Counts();
                        main.RemoveItem(false);
                        if(point=="two")
                        {
                            var retry=new ItemEntityWeapon(Firearm("Pistol"));
                            main.InsertItem(retry);
                            SetState(retry,EmptyNormal());
                            step["purchased"]=PreparationSpent(unit);
                            step["retry"]=ProductReload(unit,Ammo("BlackPowder"),Ammo("LeadBall"));
                            step["retryItem"]=ItemProof(retry);
                            step["retryStock"]=stock.Counts();
                            Expect((bool)step["purchased"] && Uses(unit)==prior-1 &&
                                (int)step["retryItem"]["loadedRounds"]==1 &&
                                (string)step["retryItem"]["layerStatus"]=="Absent" &&
                                SamePaid22(step["loaded"],ItemProof(spare)) &&
                                (int)step["retryStock"]["paperCartridges"]==(int)step["afterStock"]["paperCartridges"]-1,
                                "same-round retry must respect current mode "+point);
                            main.RemoveItem(false);
                        }
                        main.InsertItem(item);
                        Expect(ReferenceEquals(main.MaybeWeapon,item) && prior==(int)step["afterSwitch"] &&
                            Uses(unit)==prior-1 && (string)step["loaded"]["layerStatus"]=="Present" &&
                            (int)step["loaded"]["loadedRounds"]==1,"manual paid countdown "+point);
                        foreach(object w in Frames(8)) yield return w;
                    }
                    if (point=="zero")
                    {
                        foreach(var w in EligiblePreparation(unit,row,"lastWindow")) yield return w;
                        row["load"]=ProductReload(unit,Ammo("BlackPowder"),Ammo("LeadBall"));
                        row["paid"]=ItemProof(item);
                    }
                    if(point=="rest")
                    {
                        if(menu.ToggleState) menu.OnClick();
                        row["inParty"]=Game.Instance.Player.PartyCharacters.Any(r=>r.Value==unit);
                        row["inCombat"]=unit.IsInCombat;
                        Expect((bool)row["inParty"] && !unit.IsInCombat,"rest requires an out-of-combat party member");
                        if (!(bool)row["inParty"] || unit.IsInCombat || Game.Instance.Player.MainCharacter.Value.IsInCombat)
                            yield break;
                        foreach(var w in RestOnce(row)) yield return w;
                        SelectAsPlayer(unit);
                        foreach(object w in Frames(24)) yield return w;
                    }
                    if(!menu.ToggleState) menu.OnClick();
                    foreach(object w in Frames(20)) yield return w;
                    var slots=menu.GetComponentsInChildren<ActionBarGroupSlot>(false);
                    var basic=slots.FirstOrDefault(s=>SlotFact(s)==(object)next.Blueprint);
                    var other=slots.FirstOrDefault(s=>SlotFact(s)==(object)full.Blueprint);
                    if (point=="five" && basic?.MechanicSlot!=null && other?.MechanicSlot!=null)
                    {
                        unit.UISettings.SetSlot(basic.MechanicSlot,0);
                        unit.UISettings.SetSlot(other.MechanicSlot,1);
                    }
                    if(basic!=null) RevealIconRow(basic.transform);
                    foreach(object w in Frames(10)) yield return w;
                    int left=point=="five"?5:point=="four"?4:point=="three"?3:point=="two"?2:point=="one"?1:point=="zero"?0:maximum;
                    var data=new JObject { ["uses"]=Uses(unit),["next"]=next.ResourceCount,["full"]=full.ResourceCount,
                        ["armed"]=next.IsOn,["enhanced"]=full.IsOn,["available"]=next.IsAvailable,
                        ["otherAvailable"]=full.IsAvailable,["nextPalette"]=basic?.MechanicSlot?.GetResource(),
                        ["fullPalette"]=other?.MechanicSlot?.GetResource(),
                        ["selected"]=Kingmaker.UI.Selection.SelectionManager.Instance.GetSingleSelectedUnit()==unit };
                    row[point]=data;
                    data["nextBar"]=unit.UISettings.GetSlot(0,unit)?.GetResource();
                    data["fullBar"]=unit.UISettings.GetSlot(1,unit)?.GetResource();
                    Expect((int?)data["nextBar"]==left && (int?)data["fullBar"]==left,"bar "+point);
                    foreach(object w in CaptureGc(photos,"counter-"+point)) yield return w;
                    Expect((bool)data["selected"] && Uses(unit)==left && next.ResourceCount==left && full.ResourceCount==left &&
                        (int?)data["nextPalette"]==left && (int?)data["fullPalette"]==left &&
                        next.IsAvailable==(left>0) && full.IsAvailable==(left>0) && next.IsOn==(point=="five" || point=="two" || point=="one") && full.IsOn==(point=="four" || point=="three") &&
                        (point!="zero" || (string)row["paid"]["layerStatus"]=="Present") &&
                        (point!="rest" || (bool?)row["restSucceeded"]==true),"counter "+point);
                    if (point=="zero")
                    {
                        if (menu.ToggleState) menu.OnClick();
                        var exhaustedNext=unit.UISettings.GetSlot(0,unit);
                        var exhaustedFull=unit.UISettings.GetSlot(1,unit);
                        data["disabledNext"]=(bool)Member(exhaustedNext,"IsNotAvailable");
                        data["disabledFull"]=(bool)Member(exhaustedFull,"IsNotAvailable");
                        Expect((bool)Member(exhaustedNext,"IsNotAvailable") && (bool)Member(exhaustedFull,"IsNotAvailable"),"disabled at zero");
                        Game.Instance.IsPaused=false;
                        yield return GameSeconds(6.5);
                        var victim=Dummy(unit,unit.Position+unit.OrientationDirection*5f);
                        try
                        {
                            foreach(var w in FireHeld(unit,victim,row,"lastPaid")) yield return w;
                            Game.Instance.IsPaused=true;
                            stock.Exactly(0,0,1);
                            row["ordinaryReload"]=ProductReload(unit,Ammo("BlackPowder"),Ammo("LeadBall"));
                            row["ordinaryItem"]=ItemProof(item);
                            Game.Instance.IsPaused=false;
                            yield return GameSeconds(6.5);
                            foreach(var w in FireHeld(unit,victim,row,"ordinary")) yield return w;
                            Expect((long?)row["lastPaid"]["liveDischargesDelta"]==1 &&
                                (long?)row["ordinary"]["liveDischargesDelta"]==0 && Uses(unit)==0 &&
                                (int?)row["ordinaryItem"]["loadedRounds"]==1 && (int?)ItemProof(item)["loadedRounds"]==0,
                                "last paid load then ordinary play at zero");
                        }
                        finally { unit.Commands.InterruptAll(true); RemoveWitness(victim); }
                        Game.Instance.IsPaused=false;
                        yield return Until("party clear for rest",()=>!unit.IsInCombat &&
                            !Game.Instance.Player.MainCharacter.Value.IsInCombat,30);
                        Game.Instance.IsPaused=true;
                    }
                }
                if(menu.ToggleState) menu.OnClick();
                // This is a separate final debit after the actual rest. Keep the paid record intact.
                stock.Exactly(0,0,1);
                SetState(item,EmptyNormal());
                next.IsOn=true;
                ProductReload(unit,Ammo("BlackPowder"),Ammo("LeadBall"));
                SetLoadedState(item,"Broken");
                unit.Descriptor.Resources.Spend(pool,Math.Max(0,Uses(unit)-1));
                var before=ItemProof(item);
                var fact=unit.Descriptor.Abilities.GetAbility((BlueprintAbility)Member(
                    ProductStatic(GunChemistRuntimeType,"Blueprints"),"ClearMisfire"));
                var order=new Kingmaker.UnitLogic.Commands.UnitUseAbility(new AbilityData(fact),
                    new Kingmaker.Utility.TargetWrapper(unit)){CreatedByPlayer=true};
                var clear=new JObject{["before"]=before,["uses"]=Uses(unit)};
                row["clear"]=clear;
                unit.Commands.Run(order);
                Game.Instance.IsPaused=false;
                yield return Until("Clear Misfire last use",()=>order.IsFinished,25);
                foreach(var w in Frames(10)) yield return w;
                Game.Instance.IsPaused=true;
                var after=ItemProof(item);
                clear["after"]=after;
                clear["usesAfter"]=Uses(unit);
                clear["result"]=order.Result.ToString();
                clear["next"]=unit.UISettings.GetSlot(0,unit).GetResource();
                clear["full"]=unit.UISettings.GetSlot(1,unit).GetResource();
                Expect((int)clear["next"]==0 && (int)clear["full"]==0,"bar after Clear Misfire");
                foreach(object w in CaptureGc(photos,"counter-clear")) yield return w;
                Expect((int)clear["uses"]==1 && (string)before["condition"]=="Broken" && (string)after["condition"]=="Normal" &&
                    (string)before["layerStatus"]=="Present" && (string)after["layerStatus"]=="Present" &&
                    (int)after["loadedRounds"]==1 && (string)before["loadedAmmunition"]==(string)after["loadedAmmunition"] &&
                    (long?)before["deadlineTicks"]==(long?)after["deadlineTicks"] && (string)before["record"]==(string)after["record"] &&
                    Uses(unit)==0 && !next.IsOn && !full.IsOn && !next.IsAvailable && !full.IsAvailable,"last use clear and live load");
            }
            finally { if(menu!=null && menu.ToggleState) menu.OnClick(); }
        }

        private IEnumerable<object> CaptureGc(JArray photos, string name)
        {
            if (string.IsNullOrEmpty(evidenceDirectory)) { photos.Add("NO-EVIDENCE-DIRECTORY:" + name); yield break; }
            string path = Path.Combine(evidenceDirectory, "gun-chemist-ui-" + name + ".png");
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            float until = Time.realtimeSinceStartup + 10f;
            while ((!File.Exists(path) || new FileInfo(path).Length == 0) && Time.realtimeSinceStartup < until) yield return null;
            photos.Add(File.Exists(path) && new FileInfo(path).Length > 0 ? Path.GetFileName(path) : "MISSING:" + Path.GetFileName(path));
        }

        private static List<string> VisibleTexts()
        {
            var texts = new List<string>();
            foreach (Component c in UnityEngine.Object.FindObjectsOfType<Component>())
            {
                if (c == null || !(c.GetType().Name == "TextMeshProUGUI" || c.GetType().Name == "Text")) continue;
                if (!c.gameObject.activeInHierarchy) continue;
                var property = c.GetType().GetProperty("text");
                string value = property == null ? null : property.GetValue(c, null) as string;
                if (!string.IsNullOrEmpty(value)) texts.Add(value);
            }
            return texts;
        }

        internal static bool MatchesRulesText(string text, string expected)
        {
            if (!text.Contains(expected)) return false;
            if (!char.IsDigit(expected[expected.Length - 1])) return true;
            return System.Text.RegularExpressions.Regex.IsMatch(text,
                System.Text.RegularExpressions.Regex.Escape(expected) + @"(?![\d–-])");
        }

        private IEnumerable<object> CaptureRulesTip(TooltipTrigger trigger, string key, string expected,
            JObject rows, JArray photos)
        {
            if (trigger == null) { Expect(false, "missing native tooltip " + key); yield break; }
            try
            {
                // Inventory rebuilds and panel fades can outlast the initial
                // request. Retain every sample and allow one clean re-entry
                // only if no item description was visible at all.
                string[] facts=Array.Empty<string>();
                var attempts=new JArray();
                rows[key+"Samples"]=attempts;
                for(int attempt=0;attempt<2;attempt++)
                {
                    trigger.ShowTooltipManual(true);
                    for(int sample=0;sample<5;sample++)
                    {
                        foreach(var w in Frames(sample==0 ? 26 : 12)) yield return w;
                        facts=VisibleTexts().Select(Plain).Where(t=>t!=null &&
                            (t == "Normal" || t.StartsWith("Wrecked.") || t.StartsWith("Broken.") || t.Contains("Capacity 1") ||
                            t.Contains(expected) || t.Contains("Misfire") || t.Contains("damage die") || t.Contains("per rest") ||
                            t.Contains("Dragon's Breath") || t.Contains("Loaded:"))).Distinct().ToArray();
                        attempts.Add(new JObject { ["request"]=attempt+1,["frame"]=Time.frameCount,["text"]=new JArray(facts) });
                        if(facts.Any(t=>t.Contains(expected))) break;
                    }
                    if(attempt==1 || facts.Any(t=>t.Contains(expected) || t.Contains("Misfire") ||
                        t.Contains("Loaded:") || t.Contains("damage die") || t.Contains("per rest"))) break;
                    trigger.ShowTooltipManual(false);
                    trigger.OnPointerExit(null);
                    foreach(var w in Frames(20)) yield return w;
                }
                rows[key + "Texts"] = new JArray(facts);
                foreach (object w in CaptureGc(photos, "rules-" + key)) yield return w;
                Expect(facts.Any(t => MatchesRulesText(t, expected)),
                    key + " visible tooltip missing " + expected);
            }
            finally { trigger.ShowTooltipManual(false); trigger.OnPointerExit(null); }
            foreach (object w in Frames(10)) yield return w;
        }

        private IEnumerable<object> InventoryRulesTip(UnitEntityData character, ItemEntity item, string key,
            string expected, JObject rows, JArray photos)
        {
            SelectAsPlayer(character);
            foreach (object w in Frames(15)) yield return w;
            var opened = new JObject();
            rows[key] = opened;
            foreach (object w in OpenInventoryFor(character, opened)) yield return w;
            foreach (object w in Frames(20)) yield return w;
            try
            {
                var slot = StashSlot(item) ?? UnityEngine.Object.FindObjectsOfType<InventorySlotGc>()
                    .FirstOrDefault(s => s.gameObject.activeInHierarchy && ReferenceEquals(s.Item, item));
                if (slot == null) { Expect(false, key + " item slot missing"); yield break; }
                if (slot == StashSlot(item))
                {
                    RevealIconRow(slot.transform);
                    // The stash rebuilds when a freshly unequipped item enters the bag.
                    foreach(var w in Frames(40)) yield return w;
                    slot=StashSlot(item);
                    if(slot==null || !ReferenceEquals(slot.Item,item)) { Expect(false,key+" stash rebound"); yield break; }
                }
                // Equipment uses a child trigger that may be inactive until shown.
                var trigger = slot.GetComponentInChildren<TooltipTrigger>(true) ?? slot.GetComponentInParent<TooltipTrigger>();
                foreach (object w in CaptureRulesTip(trigger, key, expected, rows, photos)) yield return w;
            }
            finally { CloseServiceWindow(); }
            foreach (object w in Frames(18)) yield return w;
        }

        // Native palette tooltip requests only. This fixture never acquires the desktop pointer.
        // The caller passes the blueprint key, not the localized display name.
        // Earlier English for the cone advice. It must never appear beside, or instead of, the current text.
        private static readonly string[] PriorConeAdvice =
        {
            "No area dispel or alchemical damage.", "Only the splash rider applies.",
            "No ordnance effect on a cone.", "no benefit from the infusion",
        };

        private static bool AnyText(JArray text, params string[] parts) =>
            text != null && text.Values<string>().Any(t => t != null && parts.Any(t.Contains));

        // Required text counts only rendered labels (visibleText). Forbidden text is
        // searched in every label of the tooltip (allText), rendered or not.
        private static JArray AllText(JObject proof) => proof["allText"] as JArray ?? proof["visibleText"] as JArray;

        private static bool Clipped(JObject proof) => (proof["truncated"] as JArray)?.Count > 0;

        // `promised` is false when Reload Firearm forecasts an ordinary next reload:
        // then neither the dispel nor the splash advice may appear.
        private static bool ConeTooltipMatches(JObject proof, string advice, bool promised)
        {
            const string standalone = "Dispelling requires a direct hit. The cone deals no extra alchemical damage.";
            const string combined = "The cone cannot dispel or deal extra alchemical damage. The discovery’s splash effect still applies.";
            var text = proof["visibleText"] as JArray;
            var all = AllText(proof);
            if (text == null || Clipped(proof) || AnyText(all, PriorConeAdvice)) return false;
            var words = string.Join(" ", text.Values<string>());
            bool paired = advice.StartsWith("paired-", StringComparison.Ordinal);
            bool dragon = advice.EndsWith("-breath", StringComparison.Ordinal);
            // The action description and the loaded-round preview appear on the same tooltip.
            if (dragon && (!words.Contains("If the infusion deals damage, add its minimum. Apply splash effects separately.") ||
                AnyText(all, "An infusion adds its minimum damage"))) return false;
            bool hands = words.Contains("Main hand") && words.Contains("Loaded · " + (dragon ? "Dragon’s Breath" : "Basic") + " · Infused") &&
                words.Contains("Next reload · Dragon’s Breath");
            if (!promised)
                return hands && !AnyText(all, "Dispelling requires", "cannot dispel", "splash effect still applies");
            return hands && words.Contains(paired ? combined : standalone) && !AnyText(all, paired ? standalone : combined);
        }

        // Reload Firearm on an empty gun with Dragon's Breath selected. Only a gun that
        // can load the cartridge shows a cost and the paired advice. The equipped gun's
        // own hand details must name it and end with the expected cost.
        private static bool EmptyReloadMatches(JObject proof, string gun, string cost, bool legal)
        {
            const string combined = "The cone cannot dispel or deal extra alchemical damage. The discovery’s splash effect still applies.";
            var text = proof["visibleText"] as JArray;
            var all = AllText(proof);
            if (text == null || string.IsNullOrEmpty(gun) || string.IsNullOrEmpty(cost) || Clipped(proof) ||
                AnyText(all, PriorConeAdvice)) return false;
            var hand = new System.Text.RegularExpressions.Regex(System.Text.RegularExpressions.Regex.Escape(
                "Main hand · " + gun + " · Empty Next reload · Dragon’s Breath · " + cost) + @"(?=\s|$)");
            if (!text.Values<string>().Any(t => t != null && hand.IsMatch(t))) return false;
            var words = string.Join(" ", text.Values<string>());
            if (!legal)
                return cost == "Unavailable" && !AnyText(all, "Free once", "Dispelling requires", "cannot dispel", "splash effect");
            return cost != "Unavailable" && words.Contains(combined) && !AnyText(all, "Dispelling requires");
        }

        // Every label under the one open tooltip, in layout order, plus which data it
        // shows. There is no keyword filter: a separate stale sentence must reach the
        // matcher and the clipping check. Identity uses the project's native hover check
        // and the exact blueprint of the slot; opacity includes parent canvas groups.
        private static JObject OpenTooltipLabels(TooltipTrigger trigger, ActionBarSlot slot, out TMPro.TextMeshProUGUI[] shown)
        {
            var tips = UnityEngine.Object.FindObjectsOfType<TooltipBase>().Where(t => t.isActiveAndEnabled).ToArray();
            shown = tips.Length != 1 ? new TMPro.TextMeshProUGUI[0] :
                tips[0].GetComponentsInChildren<TMPro.TextMeshProUGUI>(false).Where(t => t.isActiveAndEnabled)
                    .OrderByDescending(t => t.rectTransform.TransformPoint(t.rectTransform.rect.center).y).ToArray();
            var fully = Product("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner")
                .GetMethod("Cleanup2TooltipGraphicVisible", Any);
            var labels = new JArray();
            foreach (var t in shown)
                labels.Add(new JObject { ["name"] = t.name, ["text"] = t.text, ["truncated"] = t.isTextTruncated,
                    ["culled"] = t.canvasRenderer.cull, ["tooltip"] = true,
                    ["alpha"] = t.color.a * t.canvasRenderer.GetAlpha() * t.GetComponentsInParent<CanvasGroup>(true)
                        .Aggregate(1f, (product, group) => product * group.alpha),
                    ["fullyVisible"] = fully != null && (bool)fully.Invoke(null, new object[] { t }) });
            var data = trigger == null ? null : trigger.Data;
            object shows = data == null ? null : (object)data.Ability?.Blueprint ?? (object)data.AbilityData?.Blueprint ??
                data.ActivatableAbility?.Blueprint;
            object fact = SlotFact(slot);
            var owns = Product("KingmakerGunslinger.RuntimeTesting.NativeIconScreenEvidence").GetMethod("OwnsHover", Any);
            return new JObject { ["tooltips"] = tips.Length, ["labels"] = labels,
                ["ownsHover"] = owns != null && data != null && (bool)owns.Invoke(null, new object[] { trigger, data }),
                ["shows"] = (shows as BlueprintScriptableObject)?.name, ["slotFact"] = (fact as BlueprintScriptableObject)?.name,
                ["sameBlueprint"] = shows != null && ReferenceEquals(shows, fact), ["buff"] = data?.Buff?.Blueprint?.name };
        }

        // The collection step shared by the live capture and the offline controls.
        // Only labels of exactly one open tooltip, natively owned by the hovered slot
        // and showing that slot's own ability, count. Background labels never enter.
        // Culled or transparent labels stay in allText for the stale-text check but
        // cannot supply required text.
        private static JObject TooltipText(JObject capture, string slot)
        {
            int tips = (int?)capture?["tooltips"] ?? 0;
            string shows = (string)capture?["shows"];
            bool owned = (bool?)capture?["ownsHover"] == true && (bool?)capture?["sameBlueprint"] == true &&
                string.IsNullOrEmpty((string)capture?["buff"]) && shows != null && shows == (string)capture?["slotFact"] &&
                shows.StartsWith("KMG_" + slot + "_", StringComparison.Ordinal);
            var labels = ((capture?["labels"] as JArray) ?? new JArray()).OfType<JObject>()
                .Where(l => (bool?)l["tooltip"] == true && !string.IsNullOrWhiteSpace(Plain((string)l["text"]))).ToArray();
            Func<JObject, bool> rendered = l => (bool?)l["culled"] != true && ((double?)l["alpha"] ?? 1d) >= .99d;
            Func<JObject, string> words = l => string.Join(" ",
                Plain((string)l["text"]).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            var result = new JObject { ["tooltips"] = tips, ["owned"] = owned,
                ["truncated"] = new JArray(labels.Where(l => (bool?)l["truncated"] == true).Select(l => (string)l["name"] ?? "")),
                ["culled"] = new JArray(labels.Where(l => !rendered(l)).Select(l => (string)l["name"] ?? "")) };
            if (tips == 1 && owned)
            {
                result["visibleText"] = new JArray(labels.Where(rendered).Select(words));
                result["allText"] = new JArray(labels.Select(words));
            }
            return result;
        }

        // Offline readers: raw labels pass through the same collection step as the live capture.
        private static bool CapturedModeTooltipMatches(JObject capture, string key) =>
            ModeTooltipMatches(TooltipText(capture, key), key);

        private static bool CapturedConeTooltipMatches(JObject capture, string advice, bool promised, string slot) =>
            ConeTooltipMatches(TooltipText(capture, slot), advice, promised);

        private static bool CapturedEmptyReloadMatches(JObject capture, string gun, string cost, bool legal) =>
            EmptyReloadMatches(TooltipText(capture, "ReloadTestMusket"), gun, cost, legal);

        private static bool ModeTooltipMatches(JObject proof, string key)
        {
            var text = proof["visibleText"] as JArray;
            if (text == null || (proof["truncated"] as JArray)?.Count != 0) return false;
            string basic = "Spend one use of alchemical ordnance on your first reload each round. Automatic reloads count. " +
                "Both hands share this limit. Changing discoveries affects future reloads. Loaded rounds keep their effects.";
            string full = "Spend one use of alchemical ordnance each time you reload, manually or automatically. " +
                "During a full attack, you can fire multiple infused shots, even after switching targets. " +
                "A paid round stays loaded if you have to wait to fire it.";
            var words = text.Values<string>().Where(t => !string.IsNullOrEmpty(t))
                .Select(t => string.Join(" ",t.Split((char[])null,StringSplitOptions.RemoveEmptyEntries))).ToArray();
            var every = AllText(proof).Values<string>().Where(t => !string.IsNullOrEmpty(t))
                .Select(t => string.Join(" ",t.Split((char[])null,StringSplitOptions.RemoveEmptyEntries))).ToArray();
            if (every.Any(w => w.Contains("same target") || w.Contains("Next reload · ") || w.Contains("one daily use") ||
                w.Contains("first eligible") || w.Contains("Later reloads in the same full attack") ||
                w.IndexOf("wait until next round to infuse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                w.Contains("Later reloads in a full attack use ordinary ammunition") ||
                w.Contains("infuse each reload during the same full attack"))) return false;
            bool isFull = key == "GunChemist_InfuseFullAttack";
            return (isFull || key == "GunChemist_InfuseNextReload") &&
                words.Any(w => w.Contains(isFull ? full : basic)) &&
                !every.Any(w => w.Contains(isFull ? basic : full));
        }

        private static JObject ActiveCraftTooltip()
        {
            var tips=new JArray();
            foreach(var tip in UnityEngine.Object.FindObjectsOfType<TooltipBase>())
            {
                if(!tip.isActiveAndEnabled)continue;
                var fields=new JArray();
                foreach(var c in tip.GetComponentsInChildren<Graphic>(false)
                    .Where(c=>c.isActiveAndEnabled && (c.GetType().Name=="TextMeshProUGUI" || c is Text))
                    .OrderByDescending(c=>c.rectTransform.TransformPoint(c.rectTransform.rect.center).y))
                {
                    var raw=c.GetType().GetProperty("text")?.GetValue(c,null) as string;
                    if(!string.IsNullOrWhiteSpace(raw))fields.Add(raw);
                }
                if(fields.Count>0)tips.Add(new JObject { ["type"]=tip.GetType().Name, ["raw"]=fields });
            }
            return new JObject { ["active"]=tips };
        }

        private static bool CraftParentFields(JObject proof)
        {
            var tips=proof["active"] as JArray;
            if(tips==null)return false;
            int matches=0;
            foreach(var tip in tips)
            {
                if(!(tip["raw"] is JArray fields))return false;
                var raw=fields.Values<string>().ToArray();
                // Check raw placeholders before stripping rich text. The native tooltip
                // lays out a heading, its value, then the following heading in Y order.
                if(!raw.Any(x=>x!=null && x.Contains("Choose a recipe")))continue;
                if(raw.Any(x=>x==null || x.IndexOf("<null>",StringComparison.OrdinalIgnoreCase)>=0))return false;
                var lines=raw.Select(Plain).Where(x=>x.Length>0).ToList();
                int d=lines.FindIndex(x=>x.Equals("Duration",StringComparison.OrdinalIgnoreCase));
                if(!lines.Contains("Craft Ammunition") || d<0 || d+4>=lines.Count ||
                    lines[d+1]!="Instantaneous" || !lines[d+2].Equals("Saving Throw",StringComparison.OrdinalIgnoreCase) ||
                    lines[d+3]!="None" || !lines[d+4].Equals("Spell resistance",StringComparison.OrdinalIgnoreCase))return false;
                matches++;
            }
            return matches==1;
        }

        private IEnumerable<object> CraftParentTip(ActionBarSlot slot, string key, JObject rows, JArray photos)
        {
            var trigger=slot==null ? null : (TooltipTrigger)Member(slot,"Tooltip");
            if (trigger==null) { Expect(false,"missing "+key+" trigger"); yield break; }
            try
            {
                trigger.ShowTooltipManual(true);
                foreach(var w in Frames(32)) yield return w;
                var fields=ActiveCraftTooltip();
                rows[key]=fields;
                Expect(CraftParentFields(fields),key+" visible fields");
                foreach(var w in CaptureGc(photos,key)) yield return w;
            }
            finally { trigger.ShowTooltipManual(false); trigger.OnPointerExit(null); }
            foreach(var w in Frames(12)) yield return w;
        }

        private static bool Backed(ActionBarSpontaneousConvertedSlot slot)
        {
            var icon=slot.Icon;
            var layer=icon?.transform.parent.Find("KMG_CraftRecipeBacking");
            var image=layer?.GetComponent<Image>();
            return icon!=null && icon.isActiveAndEnabled && image!=null && image.isActiveAndEnabled &&
                !image.raycastTarget && layer.GetSiblingIndex()<icon.transform.GetSiblingIndex() &&
                image.color.r<0.25f && image.color.a>0.99f;
        }

        private IEnumerator<object> GunChemistTooltips26()
        {
            var rows = new JObject();
            var photos = new JArray();
            rows["captures"] = photos;
            Record["actionTips"] = rows;
            Game.Instance.IsPaused=true;
            using (var ammo=new AmmunitionScope())
            {
                ammo.Exactly(16,16,16);
                foreach(int level in new[] { 1, 2, 8 })
                {
                    var actor=StarterCompanion(Near(3f,level==8 ? -2f : (float)level));
                    actor.Descriptor.Stats.Intelligence.BaseValue=18;
                    Level(actor,ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                        ChemistArchetype(),level);
                    var set=ProductStatic(GunChemistRuntimeType,"Blueprints");
                    if(level==8) actor.Descriptor.AddFact((BlueprintFeature)Member(set,"FastOrdnance"));
                    var pool=(BlueprintAbilityResource)Member(set,"Resource");
                    actor.Descriptor.Resources.Restore(pool);
                    var primary=Equip(actor,Firearm("Pistol"));
                    SetState(primary,EmptyNormal());
                    PaperMode(actor,level==8);
                    Toggle(actor).IsOn=true;
                    ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                    Toggle(actor).IsOn=false;
                    PaperMode(actor,level!=8);
                    if(level==8)
                    {
                        var other=new ItemEntityWeapon(Firearm("Pistol"));
                        actor.Body.SecondaryHand.InsertItem(other);
                        SetRounds(other,true);
                        actor.View.HandsEquipment.UpdateAll();
                    }
                    foreach(var w in TooltipPage26(actor,level,rows,photos,false)) yield return w;
                    if(level!=8) continue;
                    var cone=Equip(actor,Firearm("Blunderbuss"));
                    var craft=Crafting();
                    Game.Instance.Player.Inventory.Add(craft.Dragon,2);
                    var breath=Activatable(actor,(BlueprintActivatableAbility)Member(Cartridges(),"UseDragonsBreath"));
                    breath.IsOn=true;
                    SetState(cone,EmptyNormal());
                    ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                    breath.IsOn=false;
                    PaperMode(actor,true);
                    foreach(var w in TooltipPage26(actor,level,rows,photos,true)) yield return w;

                    // Verify both the live round and an independently quoted next purchase.
                    // Keep the comparison with the uninfused cone above.
                    foreach(BlueprintFeature feature in ((System.Collections.IDictionary)Member(set,"ConversionFeatures")).Values)
                        actor.Descriptor.AddFact(feature);
                    var choices=(System.Collections.IDictionary)Member(set,"ConversionToggles");
                    var dispelling=Owned(actor,(BlueprintActivatableAbility)Member(set,"DispellingToggle"));
                    var blinding=Owned(actor,(BlueprintActivatableAbility)choices[5]);
                    Game.Instance.Player.Inventory.Add(craft.Dragon,6);
                    foreach(bool paired in new[]{false,true})
                    foreach(bool dragon in new[]{false,true})
                    {
                        actor.Descriptor.Resources.Restore(pool);
                        var testItem=Equip(actor,Firearm("Blunderbuss"));
                        SetState(testItem,EmptyNormal());
                        PaperMode(actor,false);
                        breath.IsOn=dragon;
                        blinding.IsOn=paired;
                        dispelling.IsOn=true;
                        Toggle(actor).IsOn=true;
                        int before=Uses(actor);
                        string id=(paired?"paired":"alone")+(dragon?"-breath":"-scatter");
                        foreach(var w in EligiblePreparation(actor,rows,id+"-window",tickNormally:true)) yield return w;
                        rows[id+"-load"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                        Expect(Uses(actor)==before-1 && dispelling.IsOn && blinding.IsOn==paired && PreparationSpent(actor),
                            "paid dispel preparation "+id);
                        breath.IsOn=true;
                        // Basic is spent for this round: the loaded round keeps its advice,
                        // but the next reload would be ordinary.
                        foreach(var w in TooltipPage26(actor,level,rows,photos,true,id,"paid",reloadBuys:false)) yield return w;
                        if(dragon) continue;
                        // Only the native clock closes the window. The loaded round outlives it.
                        foreach(var w in EligiblePreparation(actor,rows,id+"-reopen",tickNormally:true)) yield return w;
                        Expect(Toggle(actor).IsOn && !PreparationSpent(actor) && Uses(actor)==before-1,"Basic available again "+id);
                        foreach(var w in TooltipPage26(actor,level,rows,photos,true,id,"open",reloadBuys:true)) yield return w;
                        // Full pays for every eligible reload, even inside a paid window.
                        var full=FullAttackArm(actor);
                        Toggle(actor).IsOn=false;
                        full.IsOn=true;
                        breath.IsOn=false;
                        var second=Equip(actor,Firearm("Blunderbuss"));
                        SetState(second,EmptyNormal());
                        rows[id+"-fullLoad"]=ProductReload(actor,Ammo("BlackPowder"),Ammo("LeadBall"));
                        Expect(Uses(actor)==before-2 && full.IsOn && PreparationSpent(actor),"paid Full preparation "+id);
                        breath.IsOn=true;
                        foreach(var w in TooltipPage26(actor,level,rows,photos,true,id,"full",reloadBuys:true)) yield return w;
                        full.IsOn=false;
                    }
                    // The same actor and fresh Basic purchase, switching guns: only the
                    // blunderbuss can load Dragon's Breath, so only it shows a cost and advice.
                    foreach(var w in EligiblePreparation(actor,rows,"empty-window",tickNormally:true)) yield return w;
                    actor.Descriptor.Resources.Restore(pool);
                    breath.IsOn=true;
                    blinding.IsOn=true;
                    dispelling.IsOn=true;
                    Toggle(actor).IsOn=true;
                    foreach(var kind in new[]{"Pistol","Musket","Blunderbuss"})
                    {
                        var gun=Equip(actor,Firearm(kind));
                        SetState(gun,EmptyNormal());
                        int before=Uses(actor);
                        Expect(!PreparationSpent(actor) && Toggle(actor).IsOn,"fresh Basic before "+kind);
                        foreach(var w in TooltipPage26(actor,level,rows,photos,true,"empty-"+kind.ToLowerInvariant())) yield return w;
                        Expect(Uses(actor)==before && !PreparationSpent(actor),"reading "+kind+" bought nothing");
                    }
                }
            }
        }

        private IEnumerable<object> TooltipPage26(UnitEntityData actor,int level,JObject rows,JArray photos,bool cone,string advice=null,
            string phase=null,bool reloadBuys=true)
        {
            SelectAsPlayer(actor);
            foreach(var w in Frames(32)) yield return w;
            var group=ActionBarManager.Instance.Group.GroupElements.First(v=>v.SlotType==ActionBarSlotType.ActivatableAbility);
            if(!group.ToggleState) group.OnClick();
            foreach(var w in Frames(25)) yield return w;
            try
            {
                var slots=group.GetComponentsInChildren<ActionBarGroupSlot>(false);
                var names=cone ? new[]{"ReloadTestMusket","ScatterShot","GunChemist_DragonsBreathCone"} :
                    level==8 ? new[]{"ReloadTestMusket","GunChemist_InfuseFullAttack"} :
                    new[]{"ReloadTestMusket","GunChemist_InfuseNextReload"};
                if(advice!=null)
                    names=advice.EndsWith("-breath",StringComparison.Ordinal) ? new[]{"GunChemist_DragonsBreathCone"} :
                        advice.StartsWith("empty-",StringComparison.Ordinal) ? new[]{"ReloadTestMusket"} :
                        new[]{"ScatterShot","ReloadTestMusket"};
                foreach(var name in names)
                {
                    string key=(advice??(cone?"cone":"level"+level))+(phase==null?"":"-"+phase)+"-"+name;
                    var unit=Kingmaker.UI.Selection.SelectionManager.Instance.GetSingleSelectedUnit();
                    var first=actor.Body.PrimaryHand.MaybeWeapon;
                    var second=actor.Body.SecondaryHand.MaybeWeapon;
                    var proof=new JObject { ["selected"]=unit==actor,["uses"]=Uses(actor),
                        ["primary"]=ItemProof(first),["secondary"]=ItemProof(second),["purchased"]=PreparationSpent(actor) };
                    rows[key]=proof;
                    var slot=slots.SingleOrDefault(s=>(SlotFact(s) as BlueprintScriptableObject)?.name.StartsWith(
                        "KMG_"+name+"_",StringComparison.Ordinal)==true);
                    if(slot==null) { Expect(false,"palette slot "+key); continue; }
                    RevealIconRow(slot.transform);
                    var trigger=(TooltipTrigger)Member(slot,"Tooltip");
                    foreach(var w in Frames(12)) yield return w;
                    try
                    {
                        trigger.ShowTooltipManual(true);
                        foreach(var w in Frames(35)) yield return w;
                        TMPro.TextMeshProUGUI[] visible;
                        var capture=OpenTooltipLabels(trigger,slot,out visible);
                        proof["capture"]=capture;
                        var text=TooltipText(capture,name);
                        proof["tooltips"]=text["tooltips"];
                        proof["visibleText"]=text["visibleText"];
                        proof["truncated"]=text["truncated"];
                        proof["culled"]=text["culled"];
                        proof["owned"]=text["owned"];
                        proof["allText"]=text["allText"];
                        var words=string.Join(" ",(text["visibleText"] as JArray)?.Values<string>() ?? new string[0]);
                        bool pair=level==8 && !cone;
                        bool mode=name.Contains("Infuse");
                        bool matching=mode ? ModeTooltipMatches(proof,name) :
                            words.Contains("Main hand") && words.Contains("Loaded · "+(cone?"Dragon’s Breath · Ordinary":
                            pair?"Paper · Infused":"Basic · Infused")) && words.Contains("Next reload · "+(pair?"Basic":"Paper")) &&
                            (!pair || words.Contains("Off hand") && words.Contains("Loaded · Basic · Ordinary") &&
                                words.Split(new[]{"Next reload · Basic"},StringSplitOptions.None).Length==3);
                        // Scatter Shot and the cone read the loaded round. Reload Firearm
                        // reads the forecast for the next purchase, so it can differ.
                        bool empty=advice!=null && advice.StartsWith("empty-",StringComparison.Ordinal);
                        bool legal=advice=="empty-blunderbuss";
                        bool promised=empty ? legal : name!="ReloadTestMusket" || reloadBuys;
                        proof["promised"]=promised;
                        if (empty)
                        {
                            // An ordinary blunderbuss reload is a full round; Dragon's Breath saves one step.
                            string cost=legal ? "Standard" : "Unavailable";
                            proof["expectedGun"]=first?.Name;
                            proof["expectedCost"]=cost;
                            matching=EmptyReloadMatches(proof, first?.Name, cost, legal);
                        }
                        else if (advice != null) matching = ConeTooltipMatches(proof, advice, promised);
                        proof["matches"]=matching;
                        proof["textBounds"]=new JArray(visible.Select(t=>new JObject {
                            ["name"]=t.name,["size"]=t.fontSize,["truncated"]=t.isTextTruncated,
                            ["width"]=t.rectTransform.rect.width,["height"]=t.rectTransform.rect.height,
                            ["alpha"]=t.color.a*t.canvasRenderer.GetAlpha() }));
                        foreach(var w in CaptureGc(photos,"tip-"+key)) yield return w;
                        Expect((bool)proof["selected"] && matching && !proof["truncated"].Any() &&
                            (int)proof["uses"]==Uses(actor) && (bool)proof["purchased"]==PreparationSpent(actor) &&
                            SamePreviewItem((JObject)proof["primary"],ItemProof(first)) &&
                            (!pair || SamePreviewItem((JObject)proof["secondary"],ItemProof(second))),"visible palette tooltip "+key);
                    }
                    finally { trigger.ShowTooltipManual(false); trigger.OnPointerExit(null); }
                    foreach(var w in Frames(12)) yield return w;
                }
            }
            finally { if (group.ToggleState) group.OnClick(); }
        }

        private static bool BatteredCardMatches(JObject row, string key, string role, bool damaged, bool loaded)
        {
            var texts = row[key + "Texts"] as JArray;
            if (texts == null) return false;
            var visible = texts.Values<string>().Where(t => t != null).ToArray();
            if (!visible.Any(t => damaged ? t.StartsWith("Broken.") && t.Contains("Quick Clear") : t == "Normal"))
                return false;
            bool borrowed = role == "borrower";
            string risk = !loaded || role == "stowed" || (damaged && borrowed)
                ? "Base misfire on a natural 1"
                : (damaged || borrowed ? "· Misfire on a natural 1–5" : "· Misfire on a natural 1");
            return visible.Any(t => t.Contains("Capacity 1") && MatchesRulesText(t, risk) &&
                !t.Contains("· Normal") && !t.Contains("· Broken") && !t.Contains("Quick Clear") &&
                t.Contains("This firearm counts as Broken for this wielder.") == (borrowed && !damaged) &&
                t.Contains("This wielder cannot fire it.") == (borrowed && damaged));
        }

        private static bool BreathCardMatches(JObject row, string key, bool loaded)
        {
            var texts = row[key + "Texts"] as JArray;
            if (texts == null) return false;
            var visible = texts.Values<string>().Where(t => t != null).ToArray();
            const string die = "Dragon’s Breath misfires on a natural 1 on either damage die.";
            return visible.Any(t => t.Contains("Capacity 1") &&
                (loaded ? t.Contains(die) && !t.Contains("1–2") :
                    MatchesRulesText(t, "Base misfire on a natural 1–2") && !t.Contains("damage die"))) &&
                visible.Any(t => t.Contains("Loaded: Dragon's Breath Cartridge")) == loaded &&
                (loaded || !visible.Any(t => t.Contains("either damage die")));
        }

        private static bool RulesPhotoSet(JObject row)
        {
            var photos = row["screenshots"] as JArray;
            if (photos == null) return false;
            var expected = new[] { "craft-ammunition-menu", "paper-menu-payment",
                "parent-palette", "parent-bar", "craft-bar-expanded", "craft-disabled",
                "rules-basic", "rules-paper", "rules-flare", "rules-dragon", "rules-feature", "rules-kit",
                "rules-empty", "rules-wrecked", "rules-broken", "rules-trained", "rules-broken-stowed",
                "rules-ordinary", "rules-stable", "rules-expired", "rules-stowed", "rules-transferred", "rules-breath",
                "rules-breath-stowed", "rules-breath-reequipped", "rules-breath-unloaded" };
            var names = new HashSet<string>(expected.Select(key=>"gun-chemist-ui-"+key+".png"),StringComparer.Ordinal);
            foreach (string state in new[] { "normal", "broken" })
            foreach (string load in new[] { "loaded", "empty" })
            foreach (string role in new[] { "owner", "borrower", "stowed" })
                names.Add("gun-chemist-ui-rules-battered-" + state + "-" + load + "-" + role + ".png");
            return photos.Count == names.Count && names.SetEquals(photos.Values<string>());
        }

        private IEnumerator<object> GunChemistRulesUi()
        {
            var photos = new JArray();
            var rows = new JObject { ["screenshots"] = photos };
            Record["rulesUi"] = rows;
            Game.Instance.IsPaused = true;
            var chemist = StarterCompanion(Near(2f, 3f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(chemist, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                ChemistArchetype(), 8);
            var set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var stability = (BlueprintFeature)Member(set, "ChemicalStability");
            if (!chemist.Descriptor.HasFact(stability)) chemist.Descriptor.AddFact(stability);
            var next = Toggle(chemist);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            var hand = chemist.Body.HandsEquipmentSets[0].PrimaryHand;
            hand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            chemist.View.HandsEquipment.UpdateAll();
            var craft = Crafting();
            var bag = Game.Instance.Player.Inventory;
            using (var ammo = new AmmunitionScope())
            {
                ammo.Exactly(20, 20, 10);
                bag.Add(craft.Kit, 1);
                bag.Add(craft.Dragon, 5);
                PaperMode(chemist, false);
                PrepareLoad(chemist, pistol, resource, next, false);
                SelectAsPlayer(chemist);
                foreach (object w in Frames(32)) yield return w;
                // Native KMG recipes occupy the activatable palette even though their facts are BlueprintAbility.
                var group = ActionBarManager.Instance.Group.GroupElements.First(v => v.SlotType == ActionBarSlotType.ActivatableAbility);
                if (!group.ToggleState) group.OnClick();
                foreach (object w in Frames(22)) yield return w;
                var slots = group.GetComponentsInChildren<ActionBarGroupSlot>(false);
                rows["palette"] = new JArray(slots.Select(s => SlotFact(s) as BlueprintScriptableObject)
                    .Where(f => f != null).Select(f => f.AssetGuid));
                var recipes = new Dictionary<string, BlueprintAbility>
                {
                    ["basic"] = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("8d7bb3a3e9444600b636fa58076a219b"),
                    ["paper"] = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("936ffac5400b46b3a72fe503e0947288"),
                    ["flare"] = craft.CraftFlare, ["dragon"] = craft.CraftDragon
                };
                var parent = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("ad3bd5d24e5844d89181eb660efad9c2");
                var anchor = slots.SingleOrDefault(s => ReferenceEquals(SlotFact(s), parent));
                Expect(parent != null && anchor != null &&
                    !slots.Any(s => recipes.Values.Any(bp => ReferenceEquals(SlotFact(s), bp))),
                    "expected exactly one crafting menu and no top-level recipes");
                if (anchor != null)
                {
                    RevealIconRow(anchor.transform);
                    foreach(var w in Frames(15)) yield return w;
                    foreach(var w in CraftParentTip(anchor,"parent-palette",rows,photos)) yield return w;
                    SetMoney(200);
                    foreach(var w in Frames(18)) yield return w;
                    rows["beforeOpen"]=Balances(craft,chemist);
                    anchor.OnToggleGroupClick();
                    foreach (object w in Frames(20)) yield return w;
                    var menu = (ActionBarSpellsGroup)Member(anchor, "SubGroup");
                    try
                    {
                        var children = menu != null && menu.gameObject.activeInHierarchy
                            ? menu.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false)
                                .Where(s => s.MechanicSlot?.GetContentData() is AbilityData).ToArray()
                            : new ActionBarSpontaneousConvertedSlot[0];
                        var visible = children.Select(s => ((AbilityData)s.MechanicSlot.GetContentData()).Blueprint).ToArray();
                        rows["craftMenu"] = new JArray(visible.Select(bp => bp.AssetGuid));
                        Expect(visible.SequenceEqual(Recipes24()),
                            "expected all four native crafting variants exactly once");
                        rows["paletteBacking"]=new JArray(children.Select(Backed));
                        Expect(children.Length==4 && children.All(Backed),"palette recipe backings");
                        foreach (object w in CaptureGc(photos, "craft-ammunition-menu")) yield return w;
                        rows["afterOpen"]=Balances(craft,chemist);
                        Expect(JToken.DeepEquals(rows["beforeOpen"],rows["afterOpen"]),"opening a menu consumed resources");
                        menu.Hide(true);
                        if (group.ToggleState) group.OnClick();
                        var fact=chemist.Descriptor.Abilities.GetAbility(parent);
                        chemist.UISettings.SetSlot(new MechanicActionBarSlotAbility{Unit=chemist,Ability=fact.Data},4);
                        chemist.UISettings.SetSlot(new MechanicActionBarSlotAbility{Unit=chemist,Ability=new AbilityData(fact.Data,recipes["paper"])},5);
                        SelectAsPlayer(chemist);
                        foreach(var w in Frames(26)) yield return w;
                        var bar=ActionBarManager.Instance;
                        var pin=bar.GetComponentsInChildren<ActionBarIndexSlot>(false)
                            .SingleOrDefault(s=>(int)Member(s,"m_Index")==4);
                        if(pin!=null && ReferenceEquals(SlotFact(pin),parent))
                        {
                            foreach(var w in CraftParentTip(pin,"parent-bar",rows,photos)) yield return w;
                            pin.OnToggleGroupClick();
                            foreach(var w in Frames(25)) yield return w;
                            var popup=(ActionBarSpellsGroup)Member(pin,"SubGroup");
                            if (popup!=null)
                            {
                                var pins=popup.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false)
                                    .Where(s => s.MechanicSlot?.GetContentData() is AbilityData).ToArray();
                                rows["barBacking"]=new JArray(pins.Select(Backed));
                                Expect(pins.Length==4 && pins.All(Backed) &&
                                    pins.Select(s=>((AbilityData)s.MechanicSlot.GetContentData()).Blueprint).SequenceEqual(Recipes24()),
                                    "four dark bar variants");
                                foreach(var w in CaptureGc(photos,"craft-bar-expanded")) yield return w;
                                popup.Hide(true);
                                foreach(var w in Frames(16)) yield return w;
                                Expect(!pins.Any(s=>s!=null && Backed(s)),"closed popup retained active backing");
                            }
                            else Expect(false,"missing bar popup");
                        }
                        else Expect(false,"wallet not pinned");
                        Expect(JToken.DeepEquals(rows["beforeOpen"],Balances(craft,chemist)),"bar opening consumed resources");
                        if(!group.ToggleState) group.OnClick();
                        foreach(var w in Frames(20)) yield return w;
                        anchor=group.GetComponentsInChildren<ActionBarGroupSlot>(false).Single(s=>ReferenceEquals(SlotFact(s),parent));
                        RevealIconRow(anchor.transform);
                        anchor.OnToggleGroupClick();
                        foreach(var w in Frames(22)) yield return w;
                        menu=(ActionBarSpellsGroup)Member(anchor,"SubGroup");
                        children=menu.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false)
                            .Where(s => s.MechanicSlot?.GetContentData() is AbilityData).ToArray();
                        foreach (var recipe in recipes)
                        {
                            var slot = children.SingleOrDefault(s =>
                                ((AbilityData)s.MechanicSlot.GetContentData()).Blueprint == recipe.Value);
                            // Converted slots extend ActionBarSlot, not ActionBarGroupSlot.
                            // Inspect the live component without assuming the palette field exists.
                            var trigger = slot == null ? null : slot.GetComponentInChildren<TooltipTrigger>(true);
                            rows[recipe.Key+"Trigger"] = trigger?.gameObject.name;
                            foreach (object w in CaptureRulesTip(trigger, recipe.Key, "one batch per rest", rows, photos)) yield return w;
                        }
                        var payment = new JObject();
                        rows["paperFromMenu"] = payment;
                        var paperSlot = children.SingleOrDefault(s => ReferenceEquals(SlotFact(s),recipes["paper"]));
                        foreach (var w in PayFromSlot(chemist,paperSlot,payment,true)) yield return w;
                        foreach (var w in CaptureGc(photos,"paper-menu-payment")) yield return w;
                        menu.Hide(true);
                        if(!group.ToggleState) group.OnClick();
                        foreach(var w in Frames(20)) yield return w;
                        anchor=group.GetComponentsInChildren<ActionBarGroupSlot>(false).Single(s=>ReferenceEquals(SlotFact(s),parent));
                        RevealIconRow(anchor.transform);
                        anchor.OnToggleGroupClick();
                        foreach(var w in Frames(25)) yield return w;
                        menu=(ActionBarSpellsGroup)Member(anchor,"SubGroup");
                        var disabled=menu.GetComponentsInChildren<ActionBarSpontaneousConvertedSlot>(false)
                            .Where(s => s.MechanicSlot?.GetContentData() is AbilityData).ToArray();
                        Expect(disabled.Length==4 && disabled.All(Backed) &&
                            disabled.All(s=>!((AbilityData)s.MechanicSlot.GetContentData()).IsAvailableForCast),
                            "post-purchase recipe tiles");
                        foreach(var w in CaptureGc(photos,"craft-disabled")) yield return w;
                    }
                    finally { menu?.Hide(true); }
                }
                // Ask the native tooltip to render the actual owned feature, anchored on the crafting palette.
                if (anchor != null)
                {
                    RevealIconRow(anchor.transform);
                    var feature = anchor.gameObject.AddComponent<TooltipTrigger>();
                    try
                    {
                        feature.SetObject(craft.Gunsmithing);
                        foreach (object w in CaptureRulesTip(feature, "feature", "one batch per rest", rows, photos)) yield return w;
                    }
                    finally { UnityEngine.Object.Destroy(feature); }
                }
                if (group.ToggleState) group.OnClick();
                var kit = bag.Items.First(i => i.Blueprint == craft.Kit);
                foreach (object w in InventoryRulesTip(chemist, kit, "kit", "repair broken firearms and craft ammunition", rows, photos)) yield return w;
                foreach (object w in InventoryRulesTip(chemist, pistol, "ordinary", "· Misfire on a natural 1", rows, photos)) yield return w;
                SetState(pistol, EmptyNormal());
                foreach (object w in InventoryRulesTip(chemist, pistol, "empty", "Base misfire on a natural 1", rows, photos)) yield return w;
                SetState(pistol, WreckedEmpty());
                foreach (object w in InventoryRulesTip(chemist, pistol, "wrecked", "Base misfire on a natural 1", rows, photos)) yield return w;
                Expect(rows["wreckedTexts"] is JArray && rows["wreckedTexts"].Values<string>()
                    .Any(t => t != null && t.StartsWith("Wrecked. This firearm cannot fire or reload.")),
                    "visible Wrecked header");
                PrepareLoad(chemist, pistol, resource, next, true);
                rows["live"] = ItemProof(pistol);
                foreach (object w in InventoryRulesTip(chemist, pistol, "stable", "· Misfire value 0", rows, photos)) yield return w;
                Game.Instance.AdvanceGameTime(TimeSpan.FromSeconds(40));
                foreach (object w in InventoryRulesTip(chemist, pistol, "expired", "· Misfire on a natural 1", rows, photos)) yield return w;
                PrepareLoad(chemist, pistol, resource, next, true);
                hand.RemoveItem(false);
                if (!bag.Contains(pistol)) bag.Add(pistol);
                foreach (object w in InventoryRulesTip(chemist, pistol, "stowed", "Base misfire on a natural 1", rows, photos)) yield return w;
                var other = StarterCompanion(Near(-3f, 2f));
                Level(other, Blueprint<BlueprintCharacterClass>("class"), null, 1);
                other.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
                other.Body.CurrentHandEquipmentSetIndex = 0;
                other.View.HandsEquipment.UpdateAll();
                rows["otherLive"] = ItemProof(pistol);
                foreach (object w in InventoryRulesTip(other, pistol, "transferred", "· Misfire on a natural 1–5", rows, photos)) yield return w;
                // Keep the same physical pistol and origin through each owner, borrower and stash visit.
                other.Body.PrimaryHand.RemoveItem(false);
                var battered = new ItemEntityWeapon(Firearm("Pistol"));
                ProductItems.BindBattered(battered, chemist);
                foreach (bool damaged in new[] { false, true })
                foreach (bool loaded in new[] { true, false })
                {
                    hand.InsertItem(battered);
                    SetState(battered, StateOf(loaded ? 1 : 0, damaged ? "Broken" : "Normal"));
                    var before = FullState(battered);
                    string prefix = "battered-" + (damaged ? "broken-" : "normal-") + (loaded ? "loaded-" : "empty-");
                    foreach (string role in new[] { "owner", "borrower", "stowed" })
                    {
                        if (role == "borrower")
                        {
                            hand.RemoveItem(false);
                            other.Body.PrimaryHand.InsertItem(battered);
                        }
                        if (role == "stowed")
                        {
                            other.Body.PrimaryHand.RemoveItem(false);
                            if (!bag.Contains(battered)) bag.Add(battered);
                        }
                        string key = prefix + role;
                        foreach (object w in InventoryRulesTip(role == "owner" ? chemist : other,
                            battered, key, "Capacity 1", rows, photos)) yield return w;
                        Expect(BatteredCardMatches(rows, key, role, damaged, loaded), key + " condition and risk");
                        Expect(JToken.DeepEquals(before, FullState(battered)) &&
                            ReferenceEquals(ProductItems.BatteredOwner(battered), chemist), key + " unchanged item and owner");
                    }
                }
                // Use a separate ordinary round, without the transferred infusion.
                var broken = Equip(other, Firearm("Pistol"));
                SetState(broken, StateOf(1, "Broken"));
                foreach (object w in InventoryRulesTip(other, broken, "broken", "· Misfire on a natural 1–5", rows, photos)) yield return w;
                other.Descriptor.Progression.Features.AddFeature(FeatureNamed("KMG_GunTraining_Pistol"));
                foreach (object w in InventoryRulesTip(other, broken, "trained", "· Misfire on a natural 1–3", rows, photos)) yield return w;
                other.Body.PrimaryHand.RemoveItem(false);
                if (!bag.Contains(broken)) bag.Add(broken);
                foreach (object w in InventoryRulesTip(other, broken, "broken-stowed", "Base misfire on a natural 1", rows, photos)) yield return w;
                var cone = new ItemEntityWeapon(Firearm("Blunderbuss"));
                hand.InsertItem(cone);
                SetState(cone, EmptyNormal());
                var breath = Activatable(chemist, (BlueprintActivatableAbility)Member(Cartridges(), "UseDragonsBreath"));
                breath.IsOn = true;
                rows["breathLoad"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                breath.IsOn = false;
                var loadedCone = FullState(cone);
                foreach (string key in new[] { "breath", "breath-stowed", "breath-reequipped", "breath-unloaded" })
                {
                    if (key == "breath-stowed")
                    {
                        hand.RemoveItem(false);
                        if (!bag.Contains(cone)) bag.Add(cone);
                    }
                    if (key == "breath-reequipped") hand.InsertItem(cone);
                    bool loaded = key != "breath-unloaded";
                    if (!loaded) SetState(cone, EmptyNormal());
                    foreach (object w in InventoryRulesTip(chemist, cone, key,
                        loaded ? "natural 1 on either damage die" : "Base misfire on a natural 1–2", rows, photos)) yield return w;
                    Expect(BreathCardMatches(rows, key, loaded), key + " cartridge-specific risk");
                    Expect(loaded ? JToken.DeepEquals(loadedCone, FullState(cone)) : (int)FullState(cone)["loadedRounds"] == 0,
                        key + " preserved load");
                }
            }
            Expect(RulesPhotoSet(rows), "F27 capture set incomplete");
        }

        private IEnumerator<object> GunChemistPresentation()
        {
            var rows = new JObject();
            Record["presentation"] = rows;
            var photos = new JArray();
            rows["screenshots"] = photos;
            rows["mods"]=new JArray(UnityModManagerNet.UnityModManager.modEntries.Where(entry=>entry.Active)
                .Select(entry=>entry.Info.Id+"@"+entry.Info.Version));
            foreach (string kind in new[]{"creation","retraining"})
            {
                foreach (object w in Round2Step(kind, rows, () => PresentationArchetype(rows, photos,kind))) yield return w;
                var view=rows[kind];
                Expect(view!=null && (bool?)view["selectedArchetype"]==true && (bool?)view["matched"]==true &&
                    (bool?)view["visibleOrder"]==true && rows[kind+"Fault"]==null,kind+" rendered archetype ordering");
                if (UnityModManagerNet.UnityModManager.modEntries.Any(e=>e.Active && e.Info.Id=="ZFavoredClass"))
                    Expect(view!=null && (bool?)view["pairVisible"]==true && (bool?)view["pairPictureMatches"]==true &&
                        (bool?)view["pairSelected"]==true && view["pairDescription"].Any(),kind+" rendered the combined row");
            }
            foreach (object w in Round2Step("discoveries", rows, () => PresentationDiscoveries(rows, photos))) yield return w;
            foreach (object w in Round2Step("actionBar", rows, () => PresentationActionBar(rows, photos))) yield return w;
        }

        /// <summary>The first class page of the real creator and the disposable campaign actor’s native retraining.</summary>
        /// <summary>Scrolls a native list to a row, whatever the content's pivot, and records how far it moved.</summary>
        private static IEnumerable<object> RevealListRow(RectTransform row,JObject record)
        {
            Canvas.ForceUpdateCanvases();
            var scroll=row.GetComponentInParent<ScrollRect>();
            if (scroll==null || scroll.content==null) { record["listScroll"]="no scroll list"; yield break; }
            var view=scroll.viewport!=null?scroll.viewport:(RectTransform)scroll.transform;
            Func<float> offset=()=>view.InverseTransformPoint(row.TransformPoint(row.rect.center)).y-view.rect.center.y;
            float before=offset(), height=scroll.content.rect.height, overflow=height-view.rect.height;
            float distance=scroll.content.rect.yMax-scroll.content.InverseTransformPoint(row.TransformPoint(row.rect.center)).y-view.rect.height*0.5f;
            if (overflow>0f) scroll.verticalNormalizedPosition=1f-Mathf.Clamp01(distance/overflow);
            foreach(object w in Frames(20)) yield return w;
            float after=offset();
            bool shifted=Mathf.Abs(after)>view.rect.height*0.5f-row.rect.height;
            if (shifted)
            {
                // Move the content by the whole rows it still lacks. The list's own clamp keeps it inside its bounds.
                scroll.StopMovement();
                scroll.content.anchoredPosition-=new Vector2(0f,after);
                foreach(object w in Frames(20)) yield return w;
            }
            record["listScroll"]=new JObject { ["contentHeight"]=height,["viewHeight"]=view.rect.height,["pivot"]=scroll.content.pivot.y,
                ["before"]=before,["afterNormalized"]=after,["shifted"]=shifted,["final"]=offset() };
        }

        private IEnumerable<object> PresentationArchetype(JObject rows, JArray photos, string kind)
        {
            var game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            var record = new JObject();
            rows[kind]=record;
            bool creation=kind=="creation";
            bool stacked=UnityModManagerNet.UnityModManager.modEntries.Any(e=>e.Active && e.Info.Id=="ZFavoredClass");
            if (screen == null || screen.IsShow || screen.LevelUpController != null) { record["refused"] = "the build screen is unavailable"; yield break; }
            game.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            var original=game.Player.MainCharacter.Value;
            UnitEntityData unit=creation ? new ChargenUnit(game.BlueprintRoot.DefaultPlayerCharacter).Unit : original;
            if (creation && ReferenceEquals(unit,original)) throw new InvalidOperationException("creator requires a disposable unit");
            var oldUnit = screen.Unit;
            var oldController = game.UI.LevelUpController;
            LevelUpController controller = null;
            TooltipTrigger tooltip = null;
            try
            {
                if (creation)
                    screen.HandleLevelUpStart(unit.Descriptor,null,()=>{},LevelUpState.CharBuildMode.CharGen);
                else game.Player.RespecCompanion(original,()=>{});
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { record["refused"] = "the native build screen did not open"; yield break; }
                record["mode"]=controller.State.Mode.ToString();
                record["level"]=controller.State.NextLevel;
                record["separate"]=!ReferenceEquals(controller.Unit.Unit,original);
                if (controller.State.Mode!=(creation?LevelUpState.CharBuildMode.CharGen:LevelUpState.CharBuildMode.Respec) ||
                    !(bool)record["separate"] || controller.State.NextLevel!=1) yield break;
                foreach(object w in Frames(35)) yield return w;
                // SetRace updates the phase's description, which doesn't exist on
                // the portrait page. Follow the same phase sequence as native chargen.
                var navigation = new JArray();
                record["phases"] = navigation;
                for(int step=0;step<8;step++)
                {
                    var phase=screen.CurrentPhase;
                    navigation.Add(phase.ToString());
                    if(phase==CharBPhase.Type.Class || phase==CharBPhase.Type.ClassInChargen) break;
                    if(phase==CharBPhase.Type.Portrait && controller.State.CanSelectPortrait)
                        screen.SetPortrait(game.BlueprintRoot.CharGen.Portraits.First(x=>x!=null));
                    if(phase==CharBPhase.Type.Race)
                    {
                        if(controller.State.CanSelectGender) screen.SetGender(Gender.Female);
                        foreach(object w in Frames(6)) yield return w;
                        if(controller.State.CanSelectRace) screen.SetRace(original.Descriptor.Progression.Race ??
                            game.BlueprintRoot.Progression.CharacterRaces.First());
                        foreach(object w in Frames(12)) yield return w;
                        if(controller.State.CanSelectRaceStat) screen.SetRacialBonus(Kingmaker.EntitySystem.Stats.StatType.Intelligence);
                    }
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    foreach(object w in Frames(24)) yield return w;
                    if(screen.CurrentPhase==phase) break;
                }
                var classRow = UnityEngine.Object.FindObjectsOfType<CharBuildSelectorItem>()
                    .FirstOrDefault(entry => entry.gameObject.activeInHierarchy && entry.CharacterClass == alchemist && entry.Archetype == null);
                record["classRow"] = classRow != null;
                if (classRow == null) yield break;
                classRow.Toggle.isOn = true;
                if (controller.State.SelectedClass != alchemist) yield break;
                foreach (object w in Frames(30)) yield return w;
                var items = UnityEngine.Object.FindObjectsOfType<CharBuildSelectorItem>().Where(item => item != null && item.gameObject.activeInHierarchy).ToList();
                // The native selector stores either a class or an archetype.
                // Compare *all* active archetype rows in visual order, including
                // any unexpected rows, to the selected Alchemist catalog.
                var ordered = items.Where(item => item.Archetype != null)
                    .OrderByDescending(item => item.transform.position.y).ToList();
                record["drawnIds"] = new JArray(ordered.Select(item => item.Archetype.AssetGuid));
                record["catalogIds"] = new JArray(alchemist.Archetypes.Select(a => a.AssetGuid));
                Expect(JToken.DeepEquals(record["drawnIds"], record["catalogIds"]), "drawn archetype order differs from catalog");
                record["archetypeRows"] = new JArray(items.Where(item => item.Archetype != null).Select(item => item.Archetype.name));
                CharBuildSelectorItem row = items.FirstOrDefault(item => item.Archetype == archetype);
                record["gunChemistRow"] = row != null;
                record["archetypeBlueprintIcon"] = archetype.Icon != null;
                foreach (object w in CaptureGc(photos, kind+"-archetype-list")) yield return w;
                if (row == null) yield break;
                ObserveProfile(record,alchemist,stacked);
                record["matched"]=(bool)record["profileMatched"] && JToken.DeepEquals(record["drawnIds"],record["catalogIds"]);
                Func<IEnumerable<CharBuildSelectorItem>,JArray> show=shown=>
                {
                var visible=new JArray();
                foreach(var entry in shown)
                {
                    var rect=(RectTransform)entry.transform;
                    var scroll=rect.GetComponentInParent<ScrollRect>();
                    var canvas=rect.GetComponentInParent<Canvas>();
                    var corners=new Vector3[4]; rect.GetWorldCorners(corners);
                    var cam=canvas?.rootCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas?.worldCamera;
                    var lo=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);
                    var hi=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
                    var texts=entry.GetComponentsInChildren<TMPro.TextMeshProUGUI>(false);
                    var ok=canvas!=null && canvas.isActiveAndEnabled && entry.isActiveAndEnabled &&
                        lo.y>=0 && hi.y>lo.y && hi.y<=Screen.height &&
                        (scroll?.viewport==null || corners.All(c=>scroll.viewport.rect.Contains(
                            (Vector2)scroll.viewport.InverseTransformPoint(c),true)) ||
                            (scroll.viewport.rect.yMin<=scroll.viewport.InverseTransformPoint(corners[0]).y &&
                            scroll.viewport.rect.yMax>=scroll.viewport.InverseTransformPoint(corners[2]).y));
                    visible.Add(new JObject { ["id"]=entry.Archetype.AssetGuid,["name"]=entry.Archetype.name,
                        ["y"]=new JArray(lo.y,hi.y),["visible"]=ok,["text"]=new JArray(texts.Select(t=>t.text)) });
                }
                return visible;
                };
                Func<JArray,bool> readable=shown=>shown.All(v=>(bool)v["visible"] &&
                    v["text"].Values<string>().Any(t=>!string.IsNullOrWhiteSpace(t)));
                RevealIconRow(row.transform);
                foreach(object w in Frames(20)) yield return w;
                int index=ordered.IndexOf(row);
                var around=show(ordered.Skip(Math.Max(0,index-1)).Take(stacked?3:2));
                record["neighborRows"]=around;
                record["visibleOrder"]=index>0 && around.Count==(stacked?3:2) &&
                    (string)around[1]["id"]==GunChemistArchetypeGuid && readable(around);
                foreach (object w in CaptureGc(photos,kind+"-neighbors")) yield return w;
                var image = (Image)Member(row, "m_ItemIcon");
                record["rowDrawsPicture"] = image != null && image.isActiveAndEnabled && image.sprite != null;
                record["rowImages"] = new JArray(row.GetComponentsInChildren<Image>(false).Where(value => value.sprite != null).Select(value => value.sprite.name));
                if (!row.Toggle.isOn) row.Toggle.isOn = true;
                record["selectedArchetype"] = controller.Preview.Progression.GetClassData(alchemist)?.Archetypes.Contains(archetype) == true;
                foreach (object w in Frames(30)) yield return w;
                record["descriptionTexts"] = new JArray(VisibleTexts().Where(text => text.IndexOf("Gun Chemist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.IndexOf("ordnance", StringComparison.OrdinalIgnoreCase) >= 0).Distinct().Take(10));
                foreach (object w in CaptureGc(photos, kind+"-archetype-description")) yield return w;
                try { tooltip = (TooltipTrigger)Member(row, "m_TooltipTrigger"); } catch (MissingMemberException) { tooltip = null; }
                if (tooltip != null)
                {
                    tooltip.ShowTooltipManual(true);
                    foreach (object w in Frames(25)) yield return w;
                    foreach (object w in CaptureGc(photos, kind+"-archetype-tooltip")) yield return w;
                    tooltip.ShowTooltipManual(false);
                    tooltip = null;
                }
                if (!stacked) yield break;
                // The combined row, further down the same list: shown, read, selected and described like its neighbors.
                var pair=ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(ToxicantPairGuid);
                ordered=UnityEngine.Object.FindObjectsOfType<CharBuildSelectorItem>().Where(item=>item!=null &&
                    item.gameObject.activeInHierarchy && item.Archetype!=null).OrderByDescending(item=>item.transform.position.y).ToList();
                var pairItem=ordered.SingleOrDefault(item=>item.Archetype==pair);
                record["pairRow"]=pairItem!=null;
                if (pair==null || pairItem==null) yield break;
                foreach(object w in RevealListRow((RectTransform)pairItem.transform,record)) yield return w;
                index=ordered.IndexOf(pairItem);
                var pairRows=show(ordered.Skip(Math.Max(0,index-1)).Take(3));
                record["pairNeighborRows"]=pairRows;
                record["pairVisible"]=readable(pairRows) && pairRows.Any(v=>(string)v["id"]==ToxicantPairGuid &&
                    v["text"].Values<string>().Contains(pair.Name));
                foreach (object w in CaptureGc(photos,kind+"-pair-neighbors")) yield return w;
                // Neither combination row shows a picture.
                Func<CharBuildSelectorItem,bool> pictured=item=>{ var drawn=(Image)Member(item,"m_ItemIcon"); return drawn!=null &&
                    drawn.isActiveAndEnabled && drawn.sprite!=null; };
                record["pairPictureMatches"]=pictured(pairItem)==pictured(ordered[index-1]);
                if (!pairItem.Toggle.isOn) pairItem.Toggle.isOn=true;
                foreach (object w in Frames(30)) yield return w;
                record["pairMembers"]=new JArray(controller.Preview.Progression.GetClassData(alchemist).Archetypes.Select(a=>a.AssetGuid)
                    .OrderBy(id=>id,StringComparer.Ordinal));
                record["pairDescription"]=new JArray(VisibleTexts().Where(text=>text.Contains(pair.Description.Substring(0,Math.Min(40,pair.Description.Length)))).Distinct().Take(3));
                foreach (object w in CaptureGc(photos,kind+"-pair-description")) yield return w;
                record["pairSelected"]=((JArray)record["pairMembers"]).Values<string>().SequenceEqual(new[]{ToxicantPairGuid,
                    GunChemistArchetypeGuid,ToxicantMemberGuid}.OrderBy(id=>id,StringComparer.Ordinal));
            }
            finally
            {
                if (tooltip != null) tooltip.ShowTooltipManual(false);
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                game.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
            }
            Expect(ReferenceEquals(game.Player.MainCharacter.Value,original),kind+" retained original");
        }

        /// <summary>The level-2 discovery selection of a Gun Chemist on the native screen (Show All).</summary>
        private IEnumerable<object> PresentationDiscoveries(JObject rows, JArray photos)
        {
            var game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            var record = new JObject();
            rows["discoveries"] = record;
            if (screen == null || screen.IsShow || screen.LevelUpController != null) { record["refused"] = "the build screen is unavailable"; yield break; }
            game.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            UnitEntityData unit = SpawnFriendly("DiscoveryView", Near(2f, 1.5f));
            unit.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(unit, alchemist, archetype, 1);
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(unit.Descriptor.Progression, game.BlueprintRoot.Progression.XPTable.GetBonus(2), null);
            var oldUnit = screen.Unit;
            var oldController = game.UI.LevelUpController;
            LevelUpController controller = null;
            try
            {
                screen.HandleLevelUpStart(unit.Descriptor, null, () => { });
                controller = screen.LevelUpController;
                if (controller == null || !screen.IsShow) { record["refused"] = "the native level-up screen did not open"; yield break; }
                foreach (object w in Frames(20)) yield return w;
                screen.SetPhase((int)CharBPhase.Type.Class);
                foreach (object w in Frames(15)) yield return w;
                var classRow = UnityEngine.Object.FindObjectsOfType<CharBuildSelectorItem>()
                    .FirstOrDefault(entry => entry.gameObject.activeInHierarchy && entry.CharacterClass == alchemist && entry.Archetype == null);
                record["classRow"] = classRow != null;
                if (classRow == null) yield break;
                classRow.Toggle.isOn = true;
                if (controller.State.SelectedClass != alchemist) yield break;
                foreach (object w in Frames(20)) yield return w;
                // The native UI puts FeatureGroup.Discovery on the Determinator page.
                screen.SetPhase((int)CharBPhase.Type.Determinator);
                foreach (object w in Frames(20)) yield return w;
                record["phase"] = screen.CurrentPhase.ToString();
                if (screen.CurrentPhase != CharBPhase.Type.Determinator) yield break;
                var phaseView = screen.Determinators;
                var selector = (CharBFeatureSelector)Member(phaseView, "m_Selector");
                var switcher = (CharBSelectionSwitchFeatures)Member(phaseView, "m_CollectionSwitcher");
                var collections = (List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections");
                int index = collections.FindIndex(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == "cd86c437488386f438dcc9ae727ea2a6");
                record["discoverySelectionOnScreen"] = index >= 0;
                if (index < 0 || index >= switcher.Items.Count) yield break;
                var item = switcher.Items[index];
                if (!item.Toggle.isOn) item.Toggle.isOn = true;
                switcher.OnChangeSelectedItem(item);
                foreach (object w in Frames(24)) yield return w;
                var filter = (CharBSelectorFilter)Member(selector, "Filter");
                var showAll = filter == null ? null : (Toggle)Member(filter, "m_ShowAllButton");
                if (showAll != null) { showAll.isOn = true; foreach (object w in Frames(18)) yield return w; }
                var drawn = selector.SelectorLayerBody.SelectorItems.Where(r => r != null && r.gameObject.activeInHierarchy && r.Feature != null && r.Feature.Feature != null).ToList();
                record["rows"] = new JArray(drawn.Select(r => new JObject
                {
                    ["id"] = r.Feature.Feature.AssetGuid, ["name"] = r.Feature.Feature.Name, ["blueprint"] = r.Feature.Feature.name, ["selectable"] = r.Toggle.interactable,
                    ["drawnSprite"] = ((Image)Member(r, "m_ItemIcon")) != null && ((Image)Member(r, "m_ItemIcon")).sprite != null ? ((Image)Member(r, "m_ItemIcon")).sprite.name : null
                }));
                foreach (object w in CaptureGc(photos, "discoveries")) yield return w;
                var allConversions = ((System.Collections.IDictionary)Member(
                    ProductStatic(GunChemistRuntimeType, "Blueprints"), "ConversionFeatures"))
                    .Values.Cast<BlueprintFeature>().ToArray();
                var visible = new JObject
                {
                    ["offeredIds"] = new JArray(drawn.Select(r => r.Feature.Feature.AssetGuid)),
                    ["selectableIds"] = new JArray(drawn.Where(r => r.Toggle.interactable).Select(r => r.Feature.Feature.AssetGuid))
                };
                Expect(ValidDiscoveryOffers(visible, true, allConversions.Select(c => c.AssetGuid).ToArray()),
                    "native level-two UI has a disabled duplicate, missing catalog or replaced discovery");
                foreach (var option in allConversions)
                {
                    bool eligible = option.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteClassLevel>()
                        .All(gate => gate.CharacterClass != alchemist || gate.Level <= 2);
                    Expect(drawn.Count(r => r.Feature.Feature.AssetGuid == option.AssetGuid && r.Toggle.interactable) ==
                        (eligible ? 1 : 0), "level-two eligibility for " + option.AssetGuid);
                }
                var converted = drawn.FirstOrDefault(r => r.Feature.Feature.name.StartsWith("KMG_GunChemist_", StringComparison.Ordinal));
                if (converted != null)
                {
                    RevealIconRow(converted.transform);
                    if (!converted.Toggle.isOn) converted.Toggle.isOn = true;
                    foreach (object w in Frames(24)) yield return w;
                    foreach (object w in CaptureGc(photos, "discovery-description")) yield return w;
                }
            }
            finally
            {
                if (screen.IsShow && ReferenceEquals(screen.LevelUpController, controller)) screen.Show(false);
                if (controller != null) controller.Cancel();
                game.UI.LevelUpController = oldController;
                screen.Unit = oldUnit;
            }
            RemoveWitness(unit);
        }

        /// <summary>A level-8 Gun Chemist party companion selected: palettes, tooltips, inventory, a warning and targeting.</summary>
        private IEnumerable<object> PresentationActionBar(JObject rows, JArray photos)
        {
            var game = Game.Instance;
            var record = new JObject();
            rows["actionBar"] = record;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            object cartridges = Cartridges();
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            game.IsPaused = true;
            UnitEntityData chemist = StarterCompanion(Near(2f, 3f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            var fast = (BlueprintFeature)Member(set, "FastOrdnance");
            if (!chemist.Descriptor.HasFact(fast)) chemist.Descriptor.AddFact(fast);
            chemist.IsBrainActive = false;
            observer.Units.Add(chemist);
            var pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            chemist.View.HandsEquipment.UpdateAll();
            var ammo = new AmmunitionScope();
            ammo.Exactly(20, 20, 10);
            ItemsCollection inventory = game.Player.Inventory;
            inventory.Add((BlueprintItem)Member(cartridges, "Flare"), 20);
            inventory.Add((BlueprintItem)Member(cartridges, "DragonsBreath"), 20);
            chemist.Descriptor.Resources.Restore(resource);
            var bar = ActionBarManager.Instance;
            TooltipTrigger tooltip = null;
            try
            {
                SelectAsPlayer(chemist);
                foreach (object w in Frames(30)) yield return w;
                record["selected"] = Kingmaker.UI.Selection.SelectionManager.Instance.GetSingleSelectedUnit() == chemist;
                var activatable = bar == null ? null : bar.Group.GroupElements.SingleOrDefault(value => value.SlotType == ActionBarSlotType.ActivatableAbility);
                var spells = bar == null ? null : bar.Group.GroupElements.FirstOrDefault(value => value.SlotType == ActionBarSlotType.Spell);
                record["activatableGroup"] = activatable != null;
                record["abilityGroup"] = spells != null;
                ActivatableAbility next = Toggle(chemist), full = FullAttackArm(chemist);
                if (activatable != null)
                {
                    if (!activatable.ToggleState) activatable.OnClick();
                    foreach (object w in Frames(20)) yield return w;
                    var slots = activatable.GetComponentsInChildren<ActionBarGroupSlot>(false);
                    record["paletteSlots"] = new JArray(slots.Select(s => SlotFact(s) is BlueprintScriptableObject ? ((BlueprintScriptableObject)SlotFact(s)).name : null).Where(n => n != null));
                    foreach (object w in CaptureGc(photos, "palette-off")) yield return w;
                    next.IsOn = true;
                    foreach (object w in Frames(15)) yield return w;
                    foreach (object w in CaptureGc(photos, "palette-infuse-next-reload-on")) yield return w;
                    if (full != null)
                    {
                        full.IsOn = true;
                        foreach (object w in Frames(15)) yield return w;
                        record["exclusiveOnScreen"] = full.IsOn && !next.IsOn;
                        foreach (object w in CaptureGc(photos, "palette-infuse-full-attack-on")) yield return w;
                        full.IsOn = false;
                    }
                    var nextSlot = slots.FirstOrDefault(s => SlotFact(s) == (object)next.Blueprint);
                    if (nextSlot != null)
                    {
                        try { tooltip = (TooltipTrigger)Member(nextSlot, "Tooltip"); } catch (MissingMemberException) { tooltip = null; }
                        if (tooltip != null)
                        {
                            tooltip.ShowTooltipManual(true);
                            foreach (object w in Frames(25)) yield return w;
                            record["infuseTooltipTexts"] = new JArray(VisibleTexts().Where(t => t.IndexOf("Infuse", StringComparison.OrdinalIgnoreCase) >= 0).Distinct().Take(6));
                            foreach (object w in CaptureGc(photos, "infuse-next-reload-tooltip")) yield return w;
                            tooltip.OnPointerExit(null);
                            tooltip = null;
                        }
                    }
                    // Inspect both native ResourceCount properties before, between and after
                    // real reloads. This actor already has Fast, so prime the remaining pool to four.
                    var countdown = new JArray();
                    record["poolCountdown"] = countdown;
                    chemist.Descriptor.Resources.Spend(resource, Uses(chemist) - 4);
                    next.IsOn = true;
                    for (int left = 4; left >= 0; left--)
                    {
                        foreach (object frame in Frames(12)) yield return frame;
                        var point = new JObject { ["uses"] = Uses(chemist), ["basic"] = next.ResourceCount,
                            ["enhanced"] = full?.ResourceCount, ["active"] = next.IsOn,
                            ["enabled"] = next.IsAvailable, ["enhancedEnabled"] = full?.IsAvailable,
                            ["item"] = ItemProof(pistol) };
                        point["nativePalette"] = nextSlot?.MechanicSlot?.GetResource();
                        point["enhancedPalette"] = slots.FirstOrDefault(s => SlotFact(s) == (object)full.Blueprint)?.MechanicSlot?.GetResource();
                        countdown.Add(point);
                        Expect(next.ResourceCount == left && full != null && full.ResourceCount == left &&
                            next.IsOn == (left > 0) && !full.IsOn && next.IsAvailable == (left > 0) &&
                            full.IsAvailable == (left > 0), "native remaining pool or preference at " + left);
                        foreach (object w in CaptureGc(photos, "pool-" + left)) yield return w;
                        if (left > 0)
                        {
                            foreach(var w in EligiblePreparation(chemist,point,"window")) yield return w;
                            SetState(pistol, EmptyNormal());
                            point["reload"]=ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                            Expect(Uses(chemist)==left-1 && LivePreparation(ItemProof(pistol)), "countdown payment "+left);
                        }
                    }
                    Expect((string)ItemProof(pistol)["layerStatus"] == "Present", "the last paid round vanished at zero");
                    next.IsOn = false;
                    Expect(!full.IsOn && !next.IsAvailable, "exhaustion did not settle immediately");
                    record["nextAvailableWithNoUses"] = next.IsAvailable;
                    foreach (var entry in new[] { "CraftAmmunition", "UseFlare", "UseDragonsBreath" })
                    {
                        var slot = slots.FirstOrDefault(s => SlotFact(s) == Member(cartridges, entry));
                        if (slot == null) continue;
                        RevealIconRow(slot.transform);
                        tooltip = (TooltipTrigger)Member(slot, "Tooltip");
                        if (tooltip == null) continue;
                        tooltip.ShowTooltipManual(true);
                        foreach (object w in Frames(20)) yield return w;
                        foreach (object w in CaptureGc(photos, entry + "-tooltip")) yield return w;
                        tooltip.OnPointerExit(null);
                        tooltip = null;
                    }
                    foreach (object w in Frames(15)) yield return w;
                    foreach (object w in CaptureGc(photos, "palette-no-uses")) yield return w;
                    chemist.Descriptor.Resources.Restore(resource);
                    Expect(!next.IsOn && !full.IsOn && next.ResourceCount == Uses(chemist) &&
                        full.ResourceCount == Uses(chemist), "replenishment changed a preference or left stale counts");
                    var craftFixture = Crafting();
                    SetMoney(100);
                    if (inventory.Count(craftFixture.Kit) == 0) inventory.Add(craftFixture.Kit, 1);
                    var crafted = new JObject { ["before"] = Balances(craftFixture, chemist) };
                    record["recipeOnBar"] = crafted;
                    foreach (object step in CraftByCommand(chemist, craftFixture.CraftFlare, crafted)) yield return step;
                    crafted["after"] = Balances(craftFixture, chemist);
                    var alternate = chemist.Descriptor.Abilities.GetAbility(craftFixture.CraftDragon);
                    crafted["otherRecipeAvailable"] = alternate != null && new AbilityData(alternate).IsAvailableForCast;
                    if (!activatable.ToggleState) activatable.OnClick();
                    foreach (object w in Frames(15)) yield return w;
                    var dragonMode = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
                    dragonMode.IsOn = true;
                    foreach (object w in Frames(15)) yield return w;
                    foreach (object w in CaptureGc(photos, "selected-dragon-spent-crafting-allowance")) yield return w;
                    dragonMode.IsOn = false;
                    if (activatable.ToggleState) activatable.OnClick();
                }
                if (spells != null)
                {
                    if (!spells.ToggleState) spells.OnClick();
                    foreach (object w in Frames(20)) yield return w;
                    var slots = spells.GetComponentsInChildren<ActionBarGroupSlot>(false);
                    record["abilitySlots"] = new JArray(slots.Select(s => SlotFact(s) is BlueprintScriptableObject ? ((BlueprintScriptableObject)SlotFact(s)).name : null).Where(n => n != null));
                    foreach (object w in CaptureGc(photos, "abilities")) yield return w;
                    var craft = slots.FirstOrDefault(s => SlotFact(s) == (object)Member(cartridges, "CraftAmmunition"));
                    if (craft != null)
                    {
                        try { tooltip = (TooltipTrigger)Member(craft, "Tooltip"); } catch (MissingMemberException) { tooltip = null; }
                        if (tooltip != null)
                        {
                            tooltip.ShowTooltipManual(true);
                            foreach (object w in Frames(25)) yield return w;
                            foreach (object w in CaptureGc(photos, "craft-ammunition-tooltip")) yield return w;
                            tooltip.OnPointerExit(null);
                            tooltip = null;
                        }
                    }
                    if (spells.ToggleState) spells.OnClick();
                }

                // The inventory with both stacks and an infused loaded pistol in the stash.
                var spare = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(spare);
                chemist.Body.CurrentHandEquipmentSetIndex = 1;
                SetState(spare, EmptyNormal());
                next.IsOn = true;
                record["infusedLoad"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                chemist.Body.HandsEquipmentSets[1].PrimaryHand.RemoveItem(false);
                if (!inventory.Contains(spare)) inventory.Add(spare);
                chemist.Body.CurrentHandEquipmentSetIndex = 0;
                var opened = new JObject();
                record["inventory"] = opened;
                foreach (object w in OpenInventoryFor(chemist, opened)) yield return w;
                foreach (object w in Frames(20)) yield return w;
                foreach (object w in CaptureGc(photos, "inventory")) yield return w;
                foreach (var pair in new[] { new KeyValuePair<string, ItemEntity>("flare-stack", inventory.Items.FirstOrDefault(i => i.Blueprint == Member(cartridges, "Flare"))),
                    new KeyValuePair<string, ItemEntity>("dragons-breath-stack", inventory.Items.FirstOrDefault(i => i.Blueprint == Member(cartridges, "DragonsBreath"))),
                    new KeyValuePair<string, ItemEntity>("infused-pistol", spare) })
                {
                    InventorySlotGc slot = StashSlot(pair.Value);
                    opened[pair.Key + "Slot"] = slot != null;
                    if (slot == null) continue;
                    RevealIconRow(slot.transform);
                    TooltipTrigger trigger = slot.GetComponentInChildren<TooltipTrigger>(true) ?? slot.GetComponentInParent<TooltipTrigger>();
                    if (trigger == null) continue;
                    trigger.ShowTooltipManual(true);
                    foreach (object w in Frames(25)) yield return w;
                    opened[pair.Key + "Texts"] = new JArray(VisibleTexts().Where(t => t.IndexOf("Cartridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.IndexOf("infus", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("Loaded", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("ordnance", StringComparison.OrdinalIgnoreCase) >= 0).Distinct().Take(16));
                    foreach (object w in CaptureGc(photos, pair.Key + "-tooltip")) yield return w;
                    trigger.ShowTooltipManual(false);
                }
                CloseServiceWindow();
                foreach (object w in Frames(20)) yield return w;

                // The Dragon's Breath action selected for targeting.
                var cone = (BlueprintAbility)Member(cartridges, "DragonsBreathCone");
                Ability coneFact = chemist.Descriptor.Abilities.GetAbility(cone);
                record["dragonsBreathAction"] = coneFact != null;
                if (coneFact != null)
                {
                    // Select the native action with a compatible, loaded gun and cancel the preview.
                    var gun = new ItemEntityWeapon(Firearm("Blunderbuss"));
                    chemist.Body.HandsEquipmentSets[2].PrimaryHand.InsertItem(gun);
                    chemist.Body.CurrentHandEquipmentSetIndex = 2;
                    SetState(gun, EmptyNormal());
                    var dragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
                    dragon.IsOn = true;
                    record["targetingLoad"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    dragon.IsOn = false;
                    var data = new AbilityData(coneFact);
                    record["targetingAvailable"] = data.IsAvailableForCast;
                    record["beforePreview"] = ItemProof(gun);
                    game.SelectedAbilityHandler.SetAbility(data);
                    foreach (object w in Frames(20)) yield return w;
                    foreach (object w in CaptureGc(photos, "dragons-breath-targeting")) yield return w;
                    game.DefaultPointerController.ClearPointerMode();
                    record["afterCancel"] = ItemProof(gun);
                    Expect((bool)record["targetingAvailable"] && (int)record["beforePreview"]["loadedRounds"] == 1 &&
                        SamePreviewItem((JObject)record["beforePreview"], (JObject)record["afterCancel"]), "Dragon's Breath preview was unavailable or consumed its round");
                }
            }
            finally
            {
                if (tooltip != null) tooltip.OnPointerExit(null);
                CloseServiceWindow();
                ammo.Dispose();
            }
        }
    }
}
