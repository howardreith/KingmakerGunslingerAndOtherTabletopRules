using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Persistence and native respec of grit builds (R1-F9) and of a migrated Quick Draw holder (R1-F15).
    ///
    /// R1-F9, session dual-pistols-respec-trade (three launches, each a fresh process):
    ///   setup   - the fixture main character is rebuilt by the native respec (Player.RespecCompanion, driven through the
    ///             product's FcbRespecHandler and FavoredClassLevelUpHarness, as TurnUndeadFinalPersistence does) into
    ///             Fighter 1 with Amateur Gunslinger (Quick Clear); native level-ups add Fighter 2, Fighter 3 (Extra Grit)
    ///             and Gunslinger 1 taking the standard Amateur exchange for Extra Grit; the build is read and the game is
    ///             saved (label dprt1).
    ///   load    - dprt1 is loaded in a fresh process and the same build is read back; the main character is then
    ///             respecced into Fighter 1 without any grit feat and the final build is read.
    ///   rebuild - dprt1 is loaded in another fresh process; the main character is respecced into the trade build again,
    ///             this time taking Gunslinger 1 as a Mysterious Stranger; the final build is read.
    /// No pool restoration or rest notification is invoked anywhere; pools are read as the engine leaves them.
    ///
    /// R1-F15: session dual-pistols-quickdraw-build-a (no provider) respecs the fixture main character into Fighter 1 taking
    /// the fallback Quick Draw through the native selection and saves (dpqb1); session dual-pistols-quickdraw-respec
    /// (provider installed; its fixture is that save copied as DUALPISTOLS_QUICKDRAW_BUILD_A.zks) makes two fresh launches, each respeccing the holder natively, one
    /// taking Quick Draw from the native basic feat selection and one taking Toughness instead; afterwards the Quick Draw
    /// facts, effective Quick Draw, the provider's own Quick Draw prerequisite and real in-combat draws (a pistol into the
    /// empty off hand, a weapon-set switch onto a pistol) with the native charge are read.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ToughnessFeat = "d09b20029e9abfe4480b356c92095623";
        private const string ImprovedInitiativeFeat = "797f25d709f559546b29e7bcb181cc74";
        private const string PointBlankShotFeat = "0da0c194d6e1d43419eb8d990b28e0ab";

        private static readonly Regex GritBuildNames = new Regex(
            "Amateur|Grit|Deed|QuickClear|Gunslinger|Stranger|Lightning|Stunning|Deadeye|Dodge|Twirl|QuickDraw",
            RegexOptions.IgnoreCase);

        // ---- R1-F9 ----

        private IEnumerator<object> DualPistolRespecTradeSetup()
        {
            var rows = new JObject();
            Record["respecTradeSetup"] = rows;
            rows["fixture"] = "the fixture main character is rebuilt by the native respec (RespecCompanion; the product's " +
                "FcbRespecHandler drives the native controller) into Fighter 1 + Amateur Gunslinger (Quick Clear); Fighter 2-3 " +
                "and Gunslinger 1 are native level-ups (LevelUpController in LevelUp mode, the route probe's LevelWith); no pool " +
                "is restored and no rest is taken";
            rows["beforeRespec"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            foreach (object w in RespecInto(rows, "respecIntoAmateur", AmateurFighterPicks(), null)) yield return w;
            if (!RespecCommitted(rows, "respecIntoAmateur")) yield break;
            rows["afterRespec"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            foreach (object w in TradeLevels(rows, "standard", null)) yield return w;
            rows["beforeSave"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
        }

        private IEnumerator<object> DualPistolRespecTradeLoad()
        {
            var rows = new JObject();
            Record["respecTradeLoad"] = rows;
            yield return GameSeconds(0.5);
            rows["afterLoad"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            rows["fixture"] = "the setup save loaded in a fresh process; then a native respec into Fighter 1 with Toughness and " +
                "Improved Initiative (no Amateur Gunslinger, no Extra Grit)";
            foreach (object w in RespecInto(rows, "respecWithoutGrit", new[]
            {
                new Pick(BasicFeatSelection, ToughnessFeat), new Pick(BasicFeatSelection, PointBlankShotFeat),
                new Pick(CombatFeatSelection, ImprovedInitiativeFeat)
            }, null)) yield return w;
            if (!RespecCommitted(rows, "respecWithoutGrit")) yield break;
            yield return GameSeconds(0.3);
            rows["finalBuild"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
        }

        private IEnumerator<object> DualPistolRespecTradeRebuild()
        {
            var rows = new JObject();
            Record["respecTradeRebuild"] = rows;
            yield return GameSeconds(0.5);
            rows["afterLoad"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            rows["fixture"] = "the setup save loaded in a fresh process; the character who completed the standard exchange is " +
                "respecced natively into the same Fighter route again and takes Gunslinger 1 as a Mysterious Stranger, " +
                "exchanging Amateur Gunslinger for Extra Grit";
            foreach (object w in RespecInto(rows, "respecIntoAmateur", AmateurFighterPicks(), null)) yield return w;
            if (!RespecCommitted(rows, "respecIntoAmateur")) yield break;
            rows["afterRespec"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            var stranger = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(MysteriousStrangerArchetype);
            foreach (object w in TradeLevels(rows, "mysterious-stranger", stranger)) yield return w;
            rows["finalBuild"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
        }

        private Pick[] AmateurFighterPicks()
        {
            var deed = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(AmateurGunslingerFeat).AllFeatures
                .FirstOrDefault(f => f.name.IndexOf(QuickClearDeedFeatureSymbolHint, StringComparison.OrdinalIgnoreCase) >= 0);
            // Amateur Gunslinger and its deed; a second basic feat (a human's bonus feat, if the race has one) and the
            // fighter bonus feat are named explicitly so the deterministic filler never takes a grit feat.
            return new[]
            {
                new Pick(BasicFeatSelection, AmateurGunslingerFeat), new Pick(AmateurGunslingerFeat, deed == null ? "" : deed.AssetGuid),
                new Pick(BasicFeatSelection, ToughnessFeat), new Pick(CombatFeatSelection, ImprovedInitiativeFeat)
            };
        }

        /// <summary>Fighter 2 (Point Blank Shot), Fighter 3 (Extra Grit), Gunslinger 1 taking the exchange for Extra Grit.</summary>
        private IEnumerable<object> TradeLevels(JObject rows, string variant, BlueprintArchetype archetype)
        {
            var fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            var levels = new JObject();
            rows["tradeLevels"] = levels;
            levels["variant"] = variant;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            try
            {
                var f2 = new JObject(); levels["fighter2"] = f2;
                LevelWith(main, fighter, 2, new[] { new Pick(CombatFeatSelection, PointBlankShotFeat) }, f2);
                var f3 = new JObject(); levels["fighter3"] = f3;
                LevelWith(main, fighter, 3, new[] { new Pick(BasicFeatSelection, ExtraGritFeat) }, f3);
                levels["beforeExchange"] = GritBuild(main);
                var g1 = new JObject(); levels["gunslinger1"] = g1;
                LevelWith(main, gunslinger, 1, new[] { new Pick(AmateurExchange, AmateurExchangeForExtraGrit) }, g1,
                    multiclass: true, archetype: archetype);
            }
            catch (Exception exception)
            {
                levels["error"] = exception.GetType().Name + ": " + exception.Message;
                findings.Add("trade levels (" + variant + ") failed: " + exception.Message);
            }
            yield return GameSeconds(0.3);
        }

        /// <summary>The grit build as the engine holds it: classes, deed sources, Extra Grit ranks and the pool.</summary>
        private JObject GritBuild(UnitEntityData unit)
        {
            UnitDescriptor d = unit.Descriptor;
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            var extra = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ExtraGritFeat);
            var amateur = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(AmateurGunslingerFeat);
            return new JObject
            {
                ["unitId"] = unit.UniqueId,
                ["characterName"] = unit.CharacterName,
                ["characterLevel"] = d.Progression.CharacterLevel,
                ["experience"] = d.Progression.Experience,
                ["classes"] = new JArray(d.Progression.Classes.Select(c => c.CharacterClass.name + ":" + c.Level +
                    (c.Archetypes != null && c.Archetypes.Count > 0 ? "[" + string.Join(",", c.Archetypes.Select(a => a.name).ToArray()) + "]" : ""))),
                ["amateur"] = amateur != null && d.HasFact(amateur),
                ["extraGritRanks"] = extra == null ? -1 : d.Progression.Features.GetRank(extra),
                ["gritResourcePresent"] = d.Resources.ContainsResource(grit),
                ["gritMax"] = grit.GetMaxAmount(d),
                ["gritCurrent"] = d.Resources.GetResourceAmount(grit),
                ["features"] = new JArray(d.Progression.Features.Enumerable.Where(f => GritBuildNames.IsMatch(f.Blueprint.name))
                    .Select(f => f.Blueprint.name + "#rank" + f.Rank + "@" + (f.Source == null ? "none" : Convert.ToString(f.Source)))),
                ["abilities"] = new JArray(d.Abilities.RawFacts.OfType<Ability>().Where(a => GritBuildNames.IsMatch(a.Blueprint.name))
                    .GroupBy(a => a.Blueprint.name).Select(g => g.Key + "x" + g.Count())),
                ["activatables"] = new JArray(d.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>()
                    .Where(a => GritBuildNames.IsMatch(a.Blueprint.name)).GroupBy(a => a.Blueprint.name).Select(g => g.Key + "x" + g.Count()))
            };
        }

        // ---- the native respec ----

        private static bool RespecCommitted(JObject rows, string key)
        {
            var row = rows[key] as JObject;
            return row != null && row.Value<bool?>("committed") == true && row.Value<int?>("callbacks") == 1 &&
                row.Value<bool?>("sameCharacter") == true;
        }

        /// <summary>
        /// The native respec of the main character, or of the given one (Player.RespecCompanion), driven by the product's existing respec
        /// handler exactly as TurnUndeadFinalPersistence.FinalRespec drives it: the fixture presenter is detached while
        /// the handler drives the native controller (race kept unless one is given, the given class at level 1, the named picks, every other
        /// open choice filled deterministically), then commits through the native success callback.
        /// </summary>
        private IEnumerable<object> RespecInto(JObject rows, string key, Pick[] picks, BlueprintArchetype archetype,
            BlueprintCharacterClass characterClass = null, Func<LevelUpController, JObject, bool> extra = null, BlueprintRace newRace = null, UnitEntityData who = null)
        {
            var row = new JObject();
            rows[key] = row;
            Game game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            UnitEntityData main = who ?? game.Player.MainCharacter.Value;
            row["preconditions"] = new JObject
            {
                ["inCombat"] = game.Player.IsInCombat, ["screenPresent"] = screen != null,
                ["screenShown"] = screen != null && screen.IsShow, ["controllerOpen"] = screen != null && screen.LevelUpController != null,
                ["raceKnown"] = main.Descriptor.Progression.Race != null
            };
            if (game.Player.IsInCombat || screen == null || screen.IsShow || screen.LevelUpController != null ||
                main.Descriptor.Progression.Race == null)
            {
                findings.Add(key + ": the native respec needs an idle main character and build screen");
                yield break;
            }
            bool pausedBefore = game.IsPaused;
            game.IsPaused = true;
            characterClass = characterClass ?? ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            BlueprintRace race = newRace ?? main.Descriptor.Progression.Race;
            string name = main.CharacterName;
            int previousLevel = main.Descriptor.Progression.CharacterLevel;
            int previousExperience = main.Descriptor.Progression.Experience;
            int needed = game.BlueprintRoot.Progression.XPTable.GetBonus(previousLevel);
            // As FinalRespec: the respec keeps the experience the character's level requires.
            if (previousExperience < needed)
                typeof(UnitProgressionData).GetProperty("Experience").SetValue(main.Descriptor.Progression, needed, null);
            row["levelBefore"] = previousLevel;
            row["experienceBefore"] = previousExperience;
            row["experienceRaisedTo"] = previousExperience < needed ? needed : (int?)null;
            Type runner = Product("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner");
            Type handlerType = runner.GetNestedType("FcbRespecHandler", Any);
            object handler = Activator.CreateInstance(handlerType, true);
            Type fixture = Product("KingmakerGunslinger.RuntimeTesting.FavoredClassLevelUpHarness");
            var configure = fixture.GetMethod("Configure", Any, null,
                new[] { typeof(LevelUpController), typeof(UnitDescriptor), typeof(BlueprintRace), typeof(BlueprintCharacterClass),
                    typeof(string), typeof(BlueprintArchetype) }, null);
            var preparation = new JObject();
            row["preparation"] = preparation;
            Func<LevelUpController, JObject, bool> drive = (controller, evidence) =>
            {
                preparation["mode"] = controller.State.Mode.ToString();
                if (controller.State.Mode != LevelUpState.CharBuildMode.Respec || controller.Unit.Unit == main ||
                    controller.Unit.Unit.UniqueId != main.UniqueId)
                    return false;
                configure.Invoke(null, new object[] { controller, controller.Unit, race, characterClass, name, archetype });
                fixture.GetMethod("ChooseFavoredClass", Any).Invoke(null, new object[] { controller, characterClass, preparation });
                preparation["picks"] = ApplyPicks(controller, picks);
                if (extra != null && !extra(controller, preparation)) return false;
                preparation["filled"] = (JObject)fixture.GetMethod("FillOthers", Any).Invoke(null, new object[] { controller, new string[0] });
                preparation["complete"] = controller.State.IsComplete();
                return (bool)preparation["complete"];
            };
            handlerType.GetField("Drive", Any).SetValue(handler, drive);
            int callbacks = 0;
            EventBus.Unsubscribe(screen);
            try
            {
                EventBus.Subscribe(handler);
                game.Player.RespecCompanion(main, () => callbacks++);
            }
            finally
            {
                EventBus.Unsubscribe(handler);
                EventBus.Subscribe(screen);
            }
            for (int frame = 0; frame < 60 && callbacks == 0 && (bool)Member(handler, "Committed"); frame++)
                yield return null;
            UnitEntityData current = who == null ? game.Player.MainCharacter.Value : game.Player.AllCharacters.Single(unit => unit.UniqueId == main.UniqueId);
            row["nativeDrive"] = (JObject)Member(handler, "Evidence");
            row["invoked"] = (bool)Member(handler, "Invoked");
            row["committed"] = (bool)Member(handler, "Committed");
            row["callbacks"] = callbacks;
            row["sameCharacter"] = current.UniqueId == main.UniqueId;
            row["replacedUnitObject"] = !ReferenceEquals(current, main);
            row["classLevelAfter"] = current.Descriptor.Progression.GetClassLevel(characterClass);
            row["characterLevelAfter"] = current.Descriptor.Progression.CharacterLevel;
            if (Member(handler, "Failure") is Exception error)
            {
                row["failure"] = error.GetType().Name + ": " + error.Message;
                findings.Add(key + ": the native respec driver failed: " + error.Message);
            }
            if (!RespecCommitted(rows, key)) findings.Add(key + ": the native respec did not commit exactly once for the same character");
            game.IsPaused = pausedBefore;
            yield return null;
        }

        /// <summary>The named picks through the native controller, each recording whether it was offered and taken.</summary>
        private static JArray ApplyPicks(LevelUpController controller, IEnumerable<Pick> picks)
        {
            var taken = new JArray();
            foreach (Pick pick in picks)
            {
                var state = controller.State.Selections.FirstOrDefault(s => !s.Selected &&
                    (s.Selection as BlueprintScriptableObject)?.AssetGuid == pick.Selection);
                var item = state == null ? null : state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                    .FirstOrDefault(i => i.Feature != null && i.Feature.AssetGuid == pick.Feature &&
                        (pick.Param == null || (i.Param != null && i.Param.Blueprint != null && i.Param.Blueprint.AssetGuid == pick.Param)));
                bool offered = item != null && state.Selection.CanSelect(controller.Preview, controller.State, state, item);
                bool selected = offered && controller.SelectFeature(state, item);
                taken.Add(new JObject { ["selection"] = pick.Selection, ["feature"] = pick.Feature, ["param"] = pick.Param,
                    ["selectionPresent"] = state != null, ["offered"] = offered, ["selected"] = selected });
            }
            return taken;
        }

        // ---- R1-F15 ----

        /// <summary>
        /// Part A (no provider installed): the fixture main character takes the published fallback Quick Draw through the
        /// native basic feat selection of a native respec (a build-owned feat, sourced to its class level; a feat added
        /// without a source would be carried over by every later respec, see RespecCompanion's restore step), then the
        /// session saves (dpqb1) for the provider session to load.
        /// </summary>
        private IEnumerator<object> DualPistolQuickDrawBuildSetup()
        {
            var rows = new JObject();
            Record["quickDrawBuildSetup"] = rows;
            rows["fixture"] = "no provider installed; the fixture main character is rebuilt by the native respec into Fighter 1 " +
                "taking the fallback Quick Draw from the native basic feat selection, Toughness as any second basic feat and " +
                "Improved Initiative as the fighter bonus feat";
            rows["beforeRespec"] = QuickDrawOwnership(Game.Instance.Player.MainCharacter.Value);
            foreach (object w in RespecInto(rows, "respec", new[]
            {
                new Pick(BasicFeatSelection, FallbackQuickDraw), new Pick(BasicFeatSelection, ToughnessFeat),
                new Pick(CombatFeatSelection, ImprovedInitiativeFeat)
            }, null)) yield return w;
            if (!RespecCommitted(rows, "respec")) yield break;
            yield return GameSeconds(0.3);
            rows["afterRespec"] = QuickDrawOwnership(Game.Instance.Player.MainCharacter.Value);
        }

        private IEnumerator<object> DualPistolQuickDrawRespecKeep() { return QuickDrawRespec(true); }

        private IEnumerator<object> DualPistolQuickDrawRespecDrop() { return QuickDrawRespec(false); }

        private IEnumerator<object> QuickDrawRespec(bool takeQuickDraw)
        {
            var rows = new JObject();
            Record["quickDrawRespec"] = rows;
            rows["variant"] = takeQuickDraw ? "respec-taking-quick-draw" : "respec-without-quick-draw";
            rows["fixture"] = "the quick-draw-build-A save (its main character took the fallback Quick Draw through a native " +
                "respec pick with no provider installed), loaded in a fresh process with Call of the Wild and Proper Flanking 2; the " +
                "holder is rebuilt by the native respec into Fighter 1 " + (takeQuickDraw
                    ? "taking Quick Draw from the native basic feat selection (whichever Quick Draw it offers)"
                    : "taking Toughness instead of Quick Draw") + "; the draws are real hand-slot and weapon-set changes in " +
                "real-time combat against a disposable hostile, with no action cost bypassed after the change";
            yield return GameSeconds(0.5);
            rows["beforeRespec"] = QuickDrawOwnership(Game.Instance.Player.MainCharacter.Value);
            var quickDrawPick = new JArray();
            Func<LevelUpController, JObject, bool> chooseQuickDraw = (controller, evidence) =>
            {
                evidence["quickDrawPick"] = quickDrawPick;
                if (!takeQuickDraw) return true;
                // The first Quick Draw the native basic feat selection offers: the provider's canonical one, else the fallback.
                foreach (string guid in new[] { ProviderQuickDraw, FallbackQuickDraw })
                {
                    JArray attempt = ApplyPicks(controller, new[] { new Pick(BasicFeatSelection, guid) });
                    quickDrawPick.Add(attempt[0]);
                    if ((bool)attempt[0]["selected"]) return true;
                }
                return false;
            };
            Pick[] picks = takeQuickDraw
                ? new[] { new Pick(CombatFeatSelection, ImprovedInitiativeFeat) }
                : new[] { new Pick(BasicFeatSelection, ToughnessFeat), new Pick(BasicFeatSelection, PointBlankShotFeat),
                    new Pick(CombatFeatSelection, ImprovedInitiativeFeat) };
            // With Quick Draw taken first, a remaining basic feat state (a human's bonus feat) takes Toughness.
            Func<LevelUpController, JObject, bool> drive = (controller, evidence) =>
            {
                if (!chooseQuickDraw(controller, evidence)) return false;
                if (takeQuickDraw) evidence["secondBasicFeat"] = ApplyPicks(controller, new[] { new Pick(BasicFeatSelection, ToughnessFeat) });
                return true;
            };
            foreach (object w in RespecInto(rows, "respec", picks, null, null, drive)) yield return w;
            if (!RespecCommitted(rows, "respec")) yield break;
            yield return GameSeconds(0.3);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            rows["afterRespec"] = QuickDrawOwnership(main);
            var draws = new JObject();
            rows["draws"] = draws;
            foreach (object w in RealDraws(main, draws)) yield return w;
        }

        private JObject QuickDrawOwnership(UnitEntityData unit)
        {
            var fallback = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw);
            var provider = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            Type runtime = Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime");
            var aldori = ResourcesLibrary.GetBlueprints<BlueprintFeature>()
                .FirstOrDefault(f => f != null && f.name == "AldoriSwordLordQuickDrawDuelingMasteryFeature");
            PrerequisiteFeature prerequisite = aldori == null || provider == null ? null : aldori.GetComponents<PrerequisiteFeature>()
                .FirstOrDefault(p => p.Feature == provider);
            return new JObject
            {
                ["unitId"] = unit.UniqueId,
                ["classes"] = new JArray(unit.Descriptor.Progression.Classes.Select(c => c.CharacterClass.name + ":" + c.Level)),
                ["providerInstalled"] = provider != null,
                ["mode"] = Convert.ToString(runtime.GetProperty("Mode", Any)?.GetValue(null, null)),
                ["holdsFallback"] = fallback != null && unit.Descriptor.HasFact(fallback),
                ["holdsProviderFact"] = provider != null && unit.Descriptor.HasFact(provider),
                ["quickDrawFacts"] = new JArray(unit.Descriptor.Progression.Features.Enumerable
                    .Where(f => f.Blueprint == fallback || f.Blueprint == provider)
                    .Select(f => f.Blueprint.name + "#rank" + f.Rank + "@" + (f.Source == null ? "none" : Convert.ToString(f.Source)))),
                ["effectiveQuickDraw"] = (bool)runtime.GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { unit.Descriptor }),
                ["providerPrerequisiteFound"] = prerequisite != null,
                ["providerPrerequisitePasses"] = prerequisite != null && prerequisite.Check(null, unit.Descriptor, null)
            };
        }

        /// <summary>
        /// Real in-combat draws by the respecced holder: a pistol drawn into the empty off hand, then a weapon-set switch
        /// from an empty set onto a set holding a pistol. Each records whether the native charged equipment-change path
        /// started and the move/standard cooldown the engine set (ObserveChange, as the round-3 Quick Draw probes did).
        /// </summary>
        private IEnumerable<object> RealDraws(UnitEntityData main, JObject rows)
        {
            Game.Instance.IsPaused = true;
            var silenced = SilenceOthers();
            UnitEntityData target = null;
            try
            {
                main.IsBrainActive = false;
                main.Commands.InterruptAll(true);
                // Out of combat: set 0 holds one pistol in the main hand and an empty off hand; set 1 is empty; set 2
                // holds a pistol. The character's own items in those sets go to the shared inventory.
                var sets = main.Body.HandsEquipmentSets;
                main.Body.CurrentHandEquipmentSetIndex = 0;
                foreach (int index in new[] { 0, 1, 2 })
                {
                    if (sets[index].PrimaryHand.HasItem) sets[index].PrimaryHand.RemoveItem();
                    if (sets[index].SecondaryHand.HasItem) sets[index].SecondaryHand.RemoveItem();
                }
                var mainPistol = new ItemEntityWeapon(Firearm("Pistol"));
                sets[0].PrimaryHand.InsertItem(mainPistol);
                var offPistol = new ItemEntityWeapon(Firearm("Pistol"));
                var setPistol = new ItemEntityWeapon(Firearm("Pistol"));
                sets[2].PrimaryHand.InsertItem(setPistol);
                main.View.HandsEquipment.UpdateAll();
                rows["equipment"] = new JObject
                {
                    ["set0Primary"] = ItemName(sets[0].PrimaryHand.MaybeItem), ["set0Secondary"] = ItemName(sets[0].SecondaryHand.MaybeItem),
                    ["set1Primary"] = ItemName(sets[1].PrimaryHand.MaybeItem), ["set2Primary"] = ItemName(sets[2].PrimaryHand.MaybeItem)
                };
                target = SpawnHostile(main, Near(3f, 0f));
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
                using (new ChargeReader())
                {
                    Fight(main, target);
                    // The unit-level join is what puts the hands view into combat (UnitEntityData.JoinCombat notifies the view; the
                    // combat-state join alone leaves equipment changes on the uncharged out-of-combat branch).
                    main.JoinCombat();
                    float joined = Time.realtimeSinceStartup;
                    yield return Until("the hands view in combat", () => main.View.HandsEquipment.InCombat || Time.realtimeSinceStartup > joined + 5f, 10);
                    yield return GameSeconds(0.6);
                    rows["inCombat"] = main.IsInCombat;
                    rows["handsViewInCombat"] = main.View.HandsEquipment.InCombat;
                    rows["effectiveQuickDrawInCombat"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime")
                        .GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { main.Descriptor });
                    foreach (object w in ObserveChange(main, () => main.Body.SecondaryHand.InsertItem(offPistol), rows, "drawPistolIntoOffHand")) yield return w;
                    rows["offHandAfterDraw"] = ItemName(main.Body.SecondaryHand.MaybeItem);
                    // Reach the empty set without observing it (a stow), then wait out that charge before the drawing switch.
                    main.Body.CurrentHandEquipmentSetIndex = 1;
                    yield return GameSeconds(3.2);
                    foreach (object w in ObserveChange(main, () => main.Body.CurrentHandEquipmentSetIndex = 2, rows, "setSwitchDrawPistol")) yield return w;
                    rows["activeSetAfterSwitch"] = main.Body.CurrentHandEquipmentSetIndex;
                    rows["primaryAfterSwitch"] = ItemName(main.Body.PrimaryHand.MaybeItem);
                }
            }
            finally
            {
                if (target != null)
                {
                    observer.Units.Remove(target);
                    RemoveWitness(target);
                    spawned.Remove(target);
                }
                Restore(silenced);
            }
        }
    }
}
