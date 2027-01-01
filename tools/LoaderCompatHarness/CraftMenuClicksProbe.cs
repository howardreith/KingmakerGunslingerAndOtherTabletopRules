using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Draws the crafting mod's own window on every pass Unity gives it and clicks in it. A click is one pass with a mouse-down
    /// event and one with a mouse-up event over the middle of the named control; Unity's own button, grid or switch then decides
    /// what it reports. No result is replaced. For a comparison a button can also be reported as pressed while it is painted,
    /// as the other menu probes do it.
    /// </summary>
    internal sealed class CraftMouse : MonoBehaviour
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Vector2 Nowhere = new Vector2(-9000f, -9000f);
        private static bool installed;
        private static CraftMouse current;
        private static string grid;

        private UnityModManager.ModEntry entry;
        private string aimGrid, aimOption, aimButton, aimSection;
        private bool whilePainting, seen, found;
        private Vector2 spot;
        private int settled, stage;
        private EventType sending = EventType.Ignore;

        internal int Repaints;
        internal string Hit, HitEvent;
        internal readonly List<string> Passes = new List<string>(), Errors = new List<string>(), Labels = new List<string>(), Buttons = new List<string>();
        internal readonly Dictionary<string, string[]> Options = new Dictionary<string, string[]>();
        internal readonly Dictionary<string, string> Chosen = new Dictionary<string, string>();

        internal bool Busy => stage != 0;

        internal static CraftMouse Open(Type main)
        {
            if (!installed)
            {
                HarmonyInstance harmony = HarmonyInstance.Create("KmgLoaderCompatHarness.CraftMouse");
                Func<string, HarmonyMethod> own = name => new HarmonyMethod(typeof(CraftMouse).GetMethod(name, Any));
                Type ui = main.Assembly.GetType("CraftMagicItems.UI.UnityModManager.UmmUiRenderer", true);
                harmony.Patch(ui.GetMethod("RenderLabelRow", Any), own("OnLabel"), null);
                harmony.Patch(ui.GetMethod("RenderSelection", Any), own("BeforeSelection"), own("AfterSelection"));
                harmony.Patch(typeof(GUILayout).GetMethod("Button", new[] { typeof(string), typeof(GUILayoutOption[]) }), own("BeforeButton"), own("AfterButton"));
                harmony.Patch(typeof(GUILayout).GetMethod("Toggle", new[] { typeof(bool), typeof(string), typeof(GUILayoutOption[]) }), own("BeforeToggle"), own("AfterToggle"));
                harmony.Patch(typeof(GUILayout).GetMethod("SelectionGrid", new[] { typeof(int), typeof(string[]), typeof(int), typeof(GUILayoutOption[]) }), own("BeforeGrid"), own("AfterGrid"));
                harmony.Patch(typeof(UnityModManager.ModEntry.ModLogger).GetMethod("Error", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(string) }, null), own("OnError"), null);
                installed = true;
            }
            current = new GameObject("KmgCraftMouse").AddComponent<CraftMouse>();
            current.entry = UnityModManager.modEntries.Single(value => value.Assembly == main.Assembly);
            return current;
        }

        internal void Close()
        {
            current = null;
            Destroy(gameObject);
        }

        internal void Click(string toGrid = null, string option = null, string button = null, string section = null, bool painted = false)
        {
            aimGrid = toGrid; aimOption = option; aimButton = button; aimSection = section;
            whilePainting = painted;
            seen = false;
            settled = 0;
            Hit = HitEvent = null;
            Passes.Clear();
            Errors.Clear();
            stage = 1;
        }

        internal void GiveUp() { stage = 0; }

        private void OnGUI()
        {
            if (!ReferenceEquals(current, this)) return;
            EventType type = Event.current.type;
            if (type == EventType.Layout) { Labels.Clear(); Buttons.Clear(); Options.Clear(); Chosen.Clear(); }
            if (type != EventType.Repaint || stage < 2 || whilePainting)
            {
                Frame(type);
                if (type != EventType.Repaint) return;
                Repaints++;
                // The panels need a few passes to settle on what was picked before.
                if (stage == 1 && seen && ++settled == 3) stage = 2;
                return;
            }
            Event real = Event.current;
            sending = stage == 2 ? EventType.MouseDown : EventType.MouseUp;
            Event.current = new Event(real) { type = sending, button = 0, clickCount = 1 };
            try { Frame(sending); }
            finally
            {
                Event.current = real;
                sending = EventType.Ignore;
                stage = stage == 2 ? 3 : 0;
            }
        }

        private void Frame(EventType type)
        {
            int before = Errors.Count;
            found = false;
            // Unity ignores a mouse button outside the area that is drawn, and the real mouse can be anywhere.
            GUILayout.BeginArea(new Rect(-2000f, -2000f, 20000f, 20000f));
            GUILayout.Space(2020f);
            GUILayout.BeginHorizontal();
            GUILayout.Space(2020f);
            GUILayout.BeginVertical(GUILayout.Width(1100f));
            try { entry.OnGUI(entry); }
            catch (ExitGUIException) { throw; }
            catch (Exception exception) { Errors.Add(exception.GetType().Name + ": " + exception.Message); }
            string used = Event.current.type == type ? "" : " -> " + Event.current.type;
            try { GUILayout.EndVertical(); GUILayout.EndHorizontal(); }
            catch (Exception exception) { Errors.Add("after the window: " + exception.Message); }
            GUILayout.EndArea();
            if (stage != 0 || Passes.Count < 24) Passes.Add(type + used + (Errors.Count == before ? "" : " ! " + Errors[before]));
        }

        private static void OnError(string __0)
        {
            if (current == null || __0 == null || !__0.StartsWith("Error rendering GUI", StringComparison.Ordinal)) return;
            current.Errors.Add(__0.Split('\n')[0]);
        }

        private static void OnLabel(string __0) { if (current != null && __0 != null && !current.Labels.Contains(__0)) current.Labels.Add(__0); }

        private static void BeforeSelection(string __0) { grid = __0; }

        private static void AfterSelection(string __0, string[] __1, int __result)
        {
            grid = null;
            if (current == null) return;
            current.Options[__0] = __1.ToArray();
            current.Chosen[__0] = __result >= 0 && __result < __1.Length ? __1[__result] : null;
        }

        /// <summary>The mouse is over the named control and over no other.</summary>
        private static bool Point(bool named)
        {
            if (current == null || current.stage == 0) return false;
            bool here = named && !current.found;
            if (here) current.found = true;
            if (current.sending != EventType.Ignore) Event.current.mousePosition = here ? current.spot : Nowhere;
            return here;
        }

        private static void Saw(Vector2 middle)
        {
            current.spot = middle;
            current.seen = true;
        }

        private static void Report(string what)
        {
            current.Hit = what;
            current.HitEvent = current.sending == EventType.Ignore ? "painted" : current.sending.ToString();
        }

        private static void BeforeButton(string __0, ref bool __state) { __state = Point(current != null && current.aimButton != null && __0 != null && __0.StartsWith(current.aimButton, StringComparison.Ordinal)); }

        private static void AfterButton(string __0, bool __state, ref bool __result)
        {
            if (current == null) return;
            if (!current.Buttons.Contains(__0)) current.Buttons.Add(__0);
            if (!__state) return;
            if (Event.current.type == EventType.Repaint) Saw(GUILayoutUtility.GetLastRect().center);
            if (current.whilePainting && current.stage == 2 && Event.current.type == EventType.Repaint) { current.stage = 0; __result = true; }
            if (__result) Report(__0);
        }

        private static void BeforeToggle(string __1, ref bool __state) { __state = Point(current != null && current.aimSection != null && __1 != null && __1.Contains("<b>" + current.aimSection + "</b>")); }

        private static void AfterToggle(bool __0, string __1, bool __state, bool __result)
        {
            if (!__state) return;
            if (Event.current.type == EventType.Repaint) Saw(GUILayoutUtility.GetLastRect().center);
            if (__result != __0) Report(current.aimSection);
        }

        private static void BeforeGrid(ref bool __state) { __state = Point(current != null && current.aimGrid != null && current.aimGrid == grid); }

        private static void AfterGrid(int __0, string[] __1, int __2, bool __state, int __result)
        {
            if (!__state) return;
            string option = current.aimOption;
            int index = option.StartsWith("~", StringComparison.Ordinal) ? Array.FindIndex(__1, value => value.Contains(option.Substring(1))) : Array.IndexOf(__1, option);
            if (index >= 0 && Event.current.type == EventType.Repaint)
            {
                Rect all = GUILayoutUtility.GetLastRect();
                int rows = (__1.Length + __2 - 1) / __2;
                Saw(new Vector2(all.x + all.width * (index % __2 + 0.5f) / __2, all.y + all.height * (index / __2 + 0.5f) / rows));
            }
            if (__result != __0) Report(__1[__result]);
        }
    }

    /// <summary>
    /// "craftedMenuClicks": a player opens the mundane section, changes to the ammunition and back to ordinary weapons, orders,
    /// cancels and meets a failure, all by mouse clicks in one window that stays open. Every pass after every click must draw
    /// without an error, and the crafting mod's settings must be what they were.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerable<object> Clicked(JObject rows, string name, CraftMouse mouse, JObject settings, Action click, bool errorsAllowed = false)
        {
            var row = new JObject();
            rows[name] = row;
            long money = Game.Instance.Player.Money;
            click();
            for (int frame = 0; frame < 90 && mouse.Busy; frame++) yield return null;
            bool done = !mouse.Busy;
            mouse.GiveUp();
            int asked = mouse.Repaints;
            for (int frame = 0; frame < 60 && mouse.Repaints < asked + 5; frame++) yield return null;
            row["clicked"] = mouse.Hit;
            row["reportedDuring"] = mouse.HitEvent;
            row["passes"] = new JArray(mouse.Passes);
            row["errors"] = new JArray(mouse.Errors);
            row["chosen"] = new JObject(mouse.Chosen.Select(value => new JProperty(value.Key.Length == 0 ? "(none)" : value.Key, value.Value)));
            row["buttons"] = new JArray(mouse.Buttons);
            row["paid"] = money - Game.Instance.Player.Money;
            row["settingsAsBefore"] = JToken.DeepEquals(settings, SettingsNow());
            Expect(done && mouse.Repaints >= asked + 5, name + ": there was nothing to click, or the window was not drawn again: " + row);
            Expect(errorsAllowed || mouse.Errors.Count == 0, name + ": the window was drawn with errors: " + row);
            Expect((bool)row["settingsAsBefore"], name + ": the crafting mod's settings changed: " + SettingsNow());
        }

        private static long PriceIn(JToken row) => long.Parse(Regex.Match((string)row["clicked"] ?? "", " for (\\d+) ").Groups[1].Value.PadLeft(1, '0'));

        private IEnumerator<object> CraftedMenuClicks()
        {
            Game.Instance.IsPaused = true;
            CraftPress.Install(CraftMain());
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            ItemsCollection bag = Game.Instance.Player.Inventory;
            var held = new HashSet<ItemEntity>(bag);
            ModifiableValue world = main.Stats.GetStat(StatType.SkillKnowledgeWorld);
            int worldBefore = world.BaseValue;
            long money = Game.Instance.Player.Money;
            Game.Instance.Player.GainMoney(200000);
            bool instantBefore = (bool)Member(CraftSettings(), "CraftingTakesNoTime"), freeBefore = (bool)Member(CraftSettings(), "CraftingCostsNoGold");
            Setting("CraftingCostsNoGold", false);
            Setting("CraftingTakesNoTime", false);
            world.BaseValue += 90 - world.ModifiedValue;
            JObject settings = SettingsNow();
            Record["settings"] = settings;
            IList projects = Projects(main, out object timer);
            FieldInfo section = CraftMain().GetField("currentSection", CraftAny);
            object sectionBefore = section.GetValue(null);
            // As when the window is opened for the first time: the first section, and the first entry of every grid.
            section.SetValue(null, Enum.Parse(section.FieldType, "CraftMagicItemsSection"));
            var selected = (IDictionary)CraftMain().GetField("SelectedIndex", CraftAny).GetValue(null);
            KeyValuePair<object, object>[] selectedBefore = selected.Keys.Cast<object>().Select(key => new KeyValuePair<object, object>(key, selected[key])).ToArray();
            selected.Clear();
            int crafter = Kingmaker.UI.Common.UIUtility.GetGroup(false).ToList().IndexOf(main);
            selected["Crafter: "] = Math.Max(0, crafter);
            object batches = CraftData("KMGFirearmAmmunition");
            BlueprintItem[] ammunition = new[] { "LeadBall", "BlackPowder", "PaperCartridge" }.Select(name => (BlueprintItem)Member(ProductStatic(Bootstrap, "BasicAmmunition"), name)).ToArray();
            BlueprintItemWeapon pistol = Firearm("Pistol"), sword = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Single(value => value.name == "StandardLongsword");
            const string Section = "Craft Mundane Items", List = "Work in Progress", Cross = "<color=red>✖</color>", Category = "Mundane Crafting: ";
            CraftMouse mouse = CraftMouse.Open(CraftMain());
            var rows = new JObject();
            Record["clicks"] = rows;
            Func<int> count = () => projects.Count;
            Func<object, BlueprintItem, KeyValuePair<string, string>[]> way = (data, item) => Mundane(main, data, item.Name, null).Where(value => value.Key != "Crafter: ").OrderBy(value => value.Key == Category ? 0 : value.Key == "Item: " ? 2 : 1).ToArray();
            try
            {
                // 1. From another section into the ordinary weapons, as the window first shows them, and over to the ammunition.
                foreach (object w in Clicked(rows, "open the mundane section", mouse, settings, () => mouse.Click(section: Section))) yield return w;
                string first = mouse.Chosen.TryGetValue(Category, out string chosen) ? chosen : null;
                Record["firstCategory"] = first;
                Expect(mouse.Hit == Section && first != null && first == mouse.Options[Category][0] && first != DataName(batches), "the mundane section did not open with its first category: " + rows.Last);
                foreach (object w in Clicked(rows, "change to the ammunition", mouse, settings, () => mouse.Click(Category, DataName(batches)))) yield return w;
                string recipes = mouse.Options.FirstOrDefault(value => ammunition.All(item => value.Value.Any(text => text.Contains(item.Name)))).Key;
                Expect(mouse.Hit == DataName(batches) && mouse.Chosen[Category] == mouse.Hit && recipes != null && mouse.Buttons.Any(value => value.StartsWith("Craft ", StringComparison.Ordinal)), "the ammunition did not open with the change of category: " + rows.Last);
                foreach (object w in Clicked(rows, "pick the lead balls", mouse, settings, () => mouse.Click(recipes, "~" + ammunition[0].Name))) yield return w;

                // 2. The timed order. The crafting mod then shows its project list, in the same pass already.
                int before = bag.Count(ammunition[0]);
                foreach (object w in Clicked(rows, "order lead balls", mouse, settings, () => mouse.Click(button: "Craft "))) yield return w;
                JToken row = rows["order lead balls"];
                row["projects"] = count();
                Expect(mouse.HitEvent == EventType.MouseUp.ToString() && mouse.Hit.Contains(ammunition[0].Name) && (long)row["paid"] == PriceIn(row) && PriceIn(row) > 0 && count() == 1 && bag.Count(ammunition[0]) == before &&
                    mouse.Labels.Any(value => value.Contains("currently has 1 crafting projects")), "the lead balls were not ordered once: " + row);
                for (int day = 0; day < 8 && count() > 0; day++) RestDays(main, 1);
                row["made"] = bag.Count(ammunition[0]) - before;
                Expect(count() == 0 && (int)row["made"] == 20, "the ordered lead balls did not arrive: " + row);

                // 3. Back to the ordinary weapons: order a longsword, see it in the list, cancel it there.
                foreach (object w in Clicked(rows, "back to the mundane section", mouse, settings, () => mouse.Click(section: Section))) yield return w;
                Expect(mouse.Chosen[Category] == DataName(batches), "the section forgot its category: " + rows.Last);
                foreach (KeyValuePair<string, string> pick in way(CraftData("CraftMundaneMartialWeapons"), sword))
                {
                    foreach (object w in Clicked(rows, "ordinary: " + pick.Value, mouse, settings, () => mouse.Click(pick.Key, pick.Value))) yield return w;
                    Expect(mouse.Chosen[pick.Key] == pick.Value && !mouse.Options.Values.Any(value => value.Any(text => text.Contains(ammunition[0].Name))), "the ordinary weapons did not come back: " + rows.Last);
                }
                foreach (object w in Clicked(rows, "order a longsword", mouse, settings, () => mouse.Click(button: "Craft "))) yield return w;
                row = rows["order a longsword"];
                Expect(mouse.HitEvent == EventType.MouseUp.ToString() && (long)row["paid"] == PriceIn(row) && PriceIn(row) > 0 && count() == 1, "the longsword was not ordered once: " + row);
                foreach (object w in Clicked(rows, "cancel the longsword", mouse, settings, () => mouse.Click(button: Cross))) yield return w;
                Expect(count() == 0 && (long)rows["cancel the longsword"]["paid"] == -(long)row["paid"], "the cancelled longsword was not refunded: " + rows.Last);

                // 4. A new pistol from the firearms, ordered and finished.
                foreach (object w in Clicked(rows, "mundane section for a pistol", mouse, settings, () => mouse.Click(section: Section))) yield return w;
                foreach (KeyValuePair<string, string> pick in way(CraftData("CraftMundaneKMGFirearms"), pistol))
                    foreach (object w in Clicked(rows, "firearm: " + pick.Key + pick.Value, mouse, settings, () => mouse.Click(pick.Key, pick.Value))) yield return w;
                before = bag.Count(pistol);
                foreach (object w in Clicked(rows, "order a pistol", mouse, settings, () => mouse.Click(button: "Craft "))) yield return w;
                row = rows["order a pistol"];
                Expect(mouse.HitEvent == EventType.MouseUp.ToString() && (long)row["paid"] == PriceIn(row) && PriceIn(row) > 0 && count() == 1, "the pistol was not ordered once: " + row);
                for (int rest = 0; rest < 10 && count() > 0; rest++) RestDays(main, 5);
                row["made"] = bag.Count(pistol) - before;
                Expect(count() == 0 && (int)row["made"] == 1, "the ordered pistol did not arrive: " + row);

                // 5. A batch at once, which stays in its panel; then one that fails after the payment, and the same one again.
                Setting("CraftingTakesNoTime", true);
                JObject atOnce = SettingsNow();
                foreach (object w in Clicked(rows, "mundane section for powder", mouse, atOnce, () => mouse.Click(section: Section))) yield return w;
                foreach (object w in Clicked(rows, "ammunition again", mouse, atOnce, () => mouse.Click(Category, DataName(batches)))) yield return w;
                foreach (object w in Clicked(rows, "pick the powder", mouse, atOnce, () => mouse.Click(recipes, "~" + ammunition[1].Name))) yield return w;
                foreach (string name in new[] { "powder at once", "powder that fails", "powder after the failure" })
                {
                    bool fails = name == "powder that fails";
                    before = bag.Count(ammunition[1]);
                    CraftPress.Said.Clear();
                    CraftPress.Arm(fails ? "begin" : null, ammunition[1]);
                    foreach (object w in Clicked(rows, name, mouse, atOnce, () => mouse.Click(button: "Craft "), fails)) yield return w;
                    CraftPress.Point = null;
                    row = rows[name];
                    row["made"] = bag.Count(ammunition[1]) - before;
                    row["said"] = new JArray(CraftPress.Said);
                    row["thrown"] = CraftPress.Thrown;
                    Expect(mouse.HitEvent == EventType.MouseUp.ToString() && (int)row["made"] == (fails ? 0 : 20) && (long)row["paid"] == (fails ? 0 : PriceIn(row)) && (int)row["thrown"] == (fails ? 1 : 0) && CraftPress.Said.Any(value => value.Contains(GuardRefund)) == fails &&
                        mouse.Errors.Count == (fails ? 1 : 0) && mouse.Errors.All(value => value.Contains("harness fault")) && mouse.Chosen[Category] == DataName(batches) && mouse.Hit.Contains(ammunition[1].Name), name + ": " + row);
                }
                Setting("CraftingTakesNoTime", false);

                // 6. Where the error comes from that the other menu probes meet after a timed order. The crafting mod changes its
                // section inside the pass. After a mouse-up Unity does not count controls any more; in a painting pass it does.
                // The same happens for a longsword, which this mod has no part in.
                var compared = new JObject();
                Record["pressedWhilePainting"] = compared;
                foreach (string what in new[] { "ammunition", "longsword" })
                    foreach (bool painted in new[] { true, false })
                    {
                        string name = what + (painted ? ", reported while painting" : ", clicked");
                        var steps = new JObject();
                        compared[name] = steps;
                        foreach (object w in Clicked(steps, "section", mouse, settings, () => mouse.Click(section: Section))) yield return w;
                        foreach (KeyValuePair<string, string> pick in what == "ammunition" ? new[] { new KeyValuePair<string, string>(Category, DataName(batches)) } : way(CraftData("CraftMundaneMartialWeapons"), sword))
                            foreach (object w in Clicked(steps, pick.Value, mouse, settings, () => mouse.Click(pick.Key, pick.Value))) yield return w;
                        foreach (object w in Clicked(steps, "order", mouse, settings, () => mouse.Click(button: "Craft ", painted: painted), true)) yield return w;
                        string[] errors = mouse.Errors.ToArray();
                        Expect(count() == 1 && (painted ? errors.Length == 1 && errors[0].Contains("ArgumentException: Getting control ") : errors.Length == 0), name + ": " + steps);
                        foreach (object w in Clicked(steps, "cancel", mouse, settings, () => mouse.Click(button: Cross))) yield return w;
                        Expect(count() == 0, name + " was not cancelled: " + steps);
                    }
                foreach (object w in Clicked(rows, "list of work at the end", mouse, settings, () => mouse.Click(section: Section))) yield return w;
                Expect(mouse.Chosen.ContainsKey(Category) && mouse.Buttons.Any(value => value.StartsWith("Craft ", StringComparison.Ordinal)), "the window is not usable at the end: " + rows.Last);
            }
            finally
            {
                mouse.Close();
                CraftPress.Point = null;
                section.SetValue(null, sectionBefore);
                selected.Clear();
                foreach (KeyValuePair<object, object> one in selectedBefore) selected[one.Key] = one.Value;
                foreach (object project in projects.Cast<object>().ToArray()) CraftCall("CancelCraftingProject", project);
                Setting("CraftingCostsNoGold", freeBefore);
                Setting("CraftingTakesNoTime", instantBefore);
                world.BaseValue = worldBefore;
                foreach (ItemEntity left in bag.Where(value => !held.Contains(value)).ToArray()) bag.Remove(left);
                Game.Instance.Player.SpendMoney(Game.Instance.Player.Money - money);
            }
        }
    }
}
