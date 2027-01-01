using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R13: the race, class and archetype lists that the player sees, in the order drawn, against the game's own arrays, which
    /// must keep their order. "creation" runs at the main menu and goes forward, back and through a second opening; "levelUp"
    /// opens the level-up screen of a loaded save and closes it without taking the level. Mouse screens only.
    /// </summary>
    internal sealed class StolenLandsListsProbe : ScreenProbe
    {
        private readonly string script;
        private readonly JObject facts = new JObject();
        private readonly List<string> findings = new List<string>();
        private readonly CharacterBuildController build = Game.Instance.UI.CharacterBuildController;
        private readonly BlueprintCharacterClass[] classes = BlueprintRoot.Instance.Progression.CharacterClasses, classesBefore;
        private readonly BlueprintRace[] races = BlueprintRoot.Instance.Progression.CharacterRaces, racesBefore;
        private readonly Dictionary<string, bool> options = new Dictionary<string, bool>();
        private IEnumerator<object> routine;
        private Func<bool> pending;
        private string pendingName;
        private double deadline;

        internal StolenLandsListsProbe(string directory, string label, string script) : base(directory, label)
        {
            this.script = script;
            classesBefore = classes.ToArray();
            racesBefore = races.ToArray();
            Record["script"] = script;
            Record["facts"] = facts;
            Record["providerAtStart"] = StolenLandsObserver.ProviderState();
        }

        private static bool Provided => StolenLandsObserver.Provider()?.Active == true;

        protected override string Step()
        {
            if (pending != null)
            {
                if (!pending())
                {
                    if (Time.realtimeSinceStartup < deadline) return null;
                    return End("timed out waiting for " + pendingName + " in phase " + build.CurrentPhase);
                }
                pending = null;
            }
            if (routine == null) routine = script == "creation" ? Creation() : script == "levelUp" ? LevelUp() : null;
            if (routine == null) return "unknown script " + script;
            try { return routine.MoveNext() ? null : End(null); }
            catch (Exception exception) { return End(exception.ToString()); }
        }

        private string End(string fault)
        {
            foreach (var option in options) StolenLandsObserver.Option(option.Key, option.Value);
            options.Clear();
            Record["findings"] = new JArray(findings.Cast<object>().ToArray());
            return string.Join("; ", findings.Concat(new[] { fault }.Where(text => text != null)).ToArray());
        }

        private object Until(string name, double seconds, Func<bool> condition)
        {
            pending = condition;
            pendingName = name;
            deadline = Time.realtimeSinceStartup + seconds;
            Wait(30);
            return null;
        }

        private void Sorting(bool on)
        {
            if (!Provided) return;
            foreach (string name in new[] { "SortClassListAlphabetically", "SortRaceListAlphabetically" })
            {
                bool before = StolenLandsObserver.Option(name, on);
                if (!options.ContainsKey(name)) options[name] = before;
            }
        }

        private IEnumerator<object> Creation()
        {
            string[] first = null;
            foreach (string opening in Provided ? new[] { "opened", "reopened", "off" } : new[] { "opened", "reopened" })
            {
                Sorting(opening != "off");
                if (build.IsShow || build.LevelUpController != null) throw new InvalidOperationException("the character creator is not idle");
                Game.NewGamePreset = BlueprintRoot.Instance.NewGamePreset;
                EventBus.RaiseEvent<IUIStartChargen>(handler => handler.HandleStartChargen(null));
                yield return Until("the character creator", 60, () => build.IsShow && build.LevelUpController != null && build.CurrentPhase.HasValue);

                for (int press = 0; build.CurrentPhase != CharBPhase.Type.Race && press < 4; press++) { Press("m_CompleteButton"); yield return Until("the race screen", 20, () => true); }
                string[] raceList = Races(opening);
                CharBuildSelectorItem race = Items(build.Race, false).Where(item => item.CharacterRace != null && item.Toggle.interactable && !item.Toggle.isOn).Skip(1).First();
                BlueprintRace wantedRace = race.CharacterRace;
                race.Toggle.isOn = true;
                yield return Until("the race to be taken", 20, () => ReferenceEquals(build.LevelUpController.Preview.Progression.Race, wantedRace));
                facts[opening + ".raceTaken"] = wantedRace.name;

                for (int press = 0; build.CurrentPhase != CharBPhase.Type.ClassInChargen && press < 6; press++) { Press("m_CompleteButton"); yield return Until("the class screen", 20, () => true); }
                if (build.CurrentPhase != CharBPhase.Type.ClassInChargen) throw new InvalidOperationException("the class screen was not reached");
                yield return Until("the class list", 20, () => Items(build.ClassInChargen, false).Any(item => item.CharacterClass != null));
                string[] classList = Classes(build.ClassInChargen, opening);
                CharBuildSelectorItem wanted = Items(build.ClassInChargen, false).Single(item => item.CharacterClass != null && item.CharacterClass.AssetGuid == "48ac8db94d5de7645906c7d0ad3bcfbd");
                BlueprintCharacterClass fighter = wanted.CharacterClass;
                wanted.Toggle.isOn = true;
                yield return Until("the class to be taken", 20, () => ReferenceEquals(build.LevelUpController.State.SelectedClass, fighter));
                yield return Until("the archetype list", 20, () => Items(build.ClassInChargen, true).Any(item => item.Archetype != null));
                string[] archetypes = Items(build.ClassInChargen, true).Where(item => item.Archetype != null).Select(item => item.Archetype.name).ToArray();
                facts[opening + ".fighterArchetypes"] = string.Join(", ", archetypes);
                string[] known = fighter.Archetypes.Select(one => one.name).ToArray();
                Check(archetypes.OrderBy(one => one, StringComparer.Ordinal).SequenceEqual(known.OrderBy(one => one, StringComparer.Ordinal)), opening + ": the archetypes shown are not those of the class");
                CharBuildSelectorItem archetype = Items(build.ClassInChargen, true).First(item => item.Archetype != null && item.Toggle.interactable);
                BlueprintArchetype wantedArchetype = archetype.Archetype;
                archetype.Toggle.isOn = true;
                yield return Until("the archetype to be taken", 20, () => build.LevelUpController.Preview.Progression.GetClassData(fighter)?.Archetypes.Contains(wantedArchetype) == true);
                facts[opening + ".archetypeTaken"] = wantedArchetype.name;
                Capture(opening + "-classes");

                Press("m_BackButton");
                yield return Until("the screen before the classes", 20, () => build.CurrentPhase != CharBPhase.Type.ClassInChargen);
                facts[opening + ".back"] = build.CurrentPhase.ToString();
                for (int press = 0; build.CurrentPhase != CharBPhase.Type.ClassInChargen && press < 6; press++) { build.SetPhase((int)CharBPhase.Type.ClassInChargen); yield return Until("the class screen again", 20, () => true); }
                yield return Until("the class list again", 20, () => Items(build.ClassInChargen, false).Any(item => item.CharacterClass != null));
                string[] again = Items(build.ClassInChargen, false).Where(item => item.CharacterClass != null).Select(item => item.CharacterClass.AssetGuid).ToArray();
                Check(again.SequenceEqual(classList), opening + ": the class list changed after Back");
                Check(ReferenceEquals(build.LevelUpController.State.SelectedClass, fighter) && ReferenceEquals(build.LevelUpController.Preview.Progression.Race, wantedRace), opening + ": a choice was lost after Back");
                if (opening == "opened") first = raceList.Concat(classList).ToArray();
                if (opening == "reopened") Check(raceList.Concat(classList).SequenceEqual(first), "the lists differ on the second opening");
                Roots(opening);
                build.Show(false);
                yield return Until("the character creator to close", 30, () => !build.IsShow && build.LevelUpController == null && !build.gameObject.activeSelf);
            }
        }

        private IEnumerator<object> LevelUp()
        {
            UnitEntityData unit = Game.Instance.Player.MainCharacter.Value;
            int level = unit.Descriptor.Progression.CharacterLevel;
            unit.Descriptor.Progression.AdvanceExperienceTo(BlueprintRoot.Instance.Progression.XPTable.GetBonus(level + 1), false);
            string[] first = null;
            foreach (string opening in Provided ? new[] { "levelUp.opened", "levelUp.reopened", "levelUp.off" } : new[] { "levelUp.opened", "levelUp.reopened" })
            {
                Sorting(opening != "levelUp.off");
                build.HandleLevelUpStart(unit.Descriptor);
                yield return Until("the level-up screen", 60, () => build.IsShow && build.CurrentPhase == CharBPhase.Type.Class && Items(build.Class, false).Any(item => item.CharacterClass != null));
                string[] list = Classes(build.Class, opening);
                if (opening == "levelUp.opened") first = list;
                if (opening == "levelUp.reopened") Check(list.SequenceEqual(first), "the level-up list differs on the second opening");
                BlueprintCharacterClass current = unit.Descriptor.Progression.Classes.First().CharacterClass;
                CharBuildSelectorItem wanted = Items(build.Class, false).Single(item => ReferenceEquals(item.CharacterClass, current));
                wanted.Toggle.isOn = true;
                yield return Until("the class of the level", 20, () => ReferenceEquals(build.LevelUpController.State.SelectedClass, current));
                facts[opening + ".classTaken"] = current.name;
                Capture(opening);
                Roots(opening);
                build.Show(false);
                yield return Until("the level-up screen to close", 30, () => !build.IsShow && build.LevelUpController == null && !build.gameObject.activeSelf);
            }
            Check(unit.Descriptor.Progression.CharacterLevel == level, "the level was taken");
        }

        private string[] Races(string opening)
        {
            BlueprintRace[] shown = Items(build.Race, false).Where(item => item.CharacterRace != null).Select(item => item.CharacterRace).ToArray();
            List(opening + ".races", shown, races, shown.OrderBy(one => one.Name, StringComparer.CurrentCultureIgnoreCase).ToArray(), one => one.name);
            return shown.Select(one => one.AssetGuid).ToArray();
        }

        private string[] Classes(CharBPhase phase, string opening)
        {
            BlueprintCharacterClass[] shown = Items(phase, false).Where(item => item.CharacterClass != null).Select(item => item.CharacterClass).ToArray();
            List(opening + ".classes", shown, classes, shown.OrderBy(one => one.PrestigeClass).ThenBy(one => one.Name, StringComparer.CurrentCultureIgnoreCase).ToArray(), one => one.name);
            return shown.Select(one => one.AssetGuid).ToArray();
        }

        private void List<T>(string name, T[] shown, T[] root, T[] sorted, Func<T, string> text) where T : BlueprintScriptableObject
        {
            bool wanted = Provided && !name.Contains("off");
            facts[name] = string.Join(", ", shown.Select(text).ToArray());
            facts[name + ".order"] = shown.SequenceEqual(sorted) ? "by name" : shown.SequenceEqual(root.Where(shown.Contains)) ? "the game's" : "neither";
            Check(shown.Length > 0 && shown.Distinct().Count() == shown.Length, name + ": something is shown twice, or nothing is");
            Check(shown.SequenceEqual(wanted ? sorted : root.Where(shown.Contains).ToArray()), name + ": the order is " + facts[name + ".order"]);
            facts[name + ".notShown"] = string.Join(", ", root.Except(shown).Select(text).ToArray());
        }

        private void Roots(string opening)
        {
            ProgressionRoot root = BlueprintRoot.Instance.Progression;
            bool same = ReferenceEquals(root.CharacterClasses, classes) && ReferenceEquals(root.CharacterRaces, races) && classes.SequenceEqual(classesBefore) && races.SequenceEqual(racesBefore);
            facts[opening + ".gameArraysUnchanged"] = same;
            Check(same, opening + ": the game's own arrays were changed");
        }

        private static CharBuildSelectorItem[] Items(CharBPhase phase, bool second)
        {
            CharBFeatureSelector selector = Field<CharBFeatureSelector>(phase, "m_Selector");
            CharBSelectorLayer layer = second ? selector.SelectorLayerBodySecond : selector.SelectorLayerBody;
            return (layer.SelectorItems ?? new List<CharBuildSelectorItem>()).Where(item => item != null && item.gameObject.activeSelf).OrderBy(item => item.transform.GetSiblingIndex()).ToArray();
        }

        private void Press(string button) => Field<Button>(build, button).onClick.Invoke();
        private void Check(bool condition, string finding) { if (!condition) findings.Add(finding); }
    }
}
