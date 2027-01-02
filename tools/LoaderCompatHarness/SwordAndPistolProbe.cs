using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// GS09: one Snap Shot, and Sword and Pistol. A shooter with a melee weapon in the other hand stands beside one foe, within a
    /// second foe's longer reach, and shoots at a third that cannot answer. Every answer is counted from the game's own attacks.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string OwnSnapShot = "c474ce3922af422788cf6648601b0690", SwordAndPistolFeat = "22b340a5c3f840ce96bafcffad5e6c6a",
            ProviderSnapShot = "cd0f3d027f524388816392715ff65488", RapidShotFeat = "9c928dc570bb9e54a9649b3ebfe47a41";

        private static bool HasCallOfTheWild => AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "CallOfTheWild");

        private static BlueprintFeature Feat(string guid) => ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);

        private static BlueprintFeature OneSnapShot => Feat(HasCallOfTheWild ? ProviderSnapShot : OwnSnapShot);

        private static int Owned(UnitEntityData unit, string guid) =>
            unit.Descriptor.Progression.Features.Enumerable.Count(fact => fact.Blueprint.AssetGuid == guid);

        private static void Drop(UnitEntityData unit, string guid)
        {
            foreach (Feature fact in unit.Descriptor.Progression.Features.Enumerable.Where(fact => fact.Blueprint.AssetGuid == guid).ToArray()) unit.Descriptor.RemoveFact(fact);
        }

        // ---- who can take the feats ----

        private IEnumerator<object> SwordFeats()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass fighter = Fighter, slinger = Blueprint<BlueprintCharacterClass>("class");
            BlueprintFeature sword = Feat(SwordAndPistolFeat), snap = OneSnapShot;
            bool wild = HasCallOfTheWild;
            Record["callOfTheWild"] = wild;
            foreach (string type in new[] { "KingmakerGunslinger.Feats.SnapShotFeat", "KingmakerGunslinger.Compatibility.CotwFirearmSnapShot", "KingmakerGunslinger.Feats.SwordAndPistol" })
                Record[type.Substring(type.LastIndexOf('.') + 1)] = (string)Product(type).GetProperty("Status", Any).GetValue(null, null);

            // One Snap Shot and one Sword and Pistol in every list, each with a name, a text and a picture.
            JObject lists = Row2(Record, "lists");
            foreach (string guid in new[] { BasicFeatSelection, CombatFeatSelection })
            {
                var selection = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(guid);
                foreach (var list in new[] { new { Name = "Features", Entries = selection.Features }, new { Name = "AllFeatures", Entries = selection.AllFeatures } })
                {
                    string title = selection.name + "." + list.Name;
                    JObject row = Row2(lists, title);
                    row["snapShots"] = new JArray(list.Entries.Where(value => value != null && value.Name == snap.Name).Select(value => value.AssetGuid).ToArray());
                    row["swordAndPistols"] = list.Entries.Count(value => ReferenceEquals(value, sword));
                    // The game offers what AllFeatures has. Where else Call of the Wild puts its own feat is not judged.
                    if (list.Name == "AllFeatures" || !wild)
                        Expect(List(row["snapShots"]) == snap.AssetGuid, title + " has the Snap Shots " + List(row["snapShots"]));
                    Expect((int)row["swordAndPistols"] == 1, title + " has Sword and Pistol " + row["swordAndPistols"] + " times");
                }
            }
            foreach (BlueprintFeature feat in new[] { Feat(OwnSnapShot), snap, sword })
            {
                lists[feat.name] = new JObject { ["name"] = feat.Name, ["text"] = feat.Description, ["icon"] = feat.Icon == null ? null : feat.Icon.name };
                Expect(!string.IsNullOrEmpty(feat.Name) && !string.IsNullOrEmpty(feat.Description) && feat.Icon != null, feat.name + " has no name, text or icon");
            }

            // Each requirement left out alone. The attack bonus is the game's own: fighter 5 has +5, fighter 6 and 7 have enough.
            JObject rules = Row2(Record, "requirements");
            foreach (BlueprintFeature feat in new[] { snap, sword })
            {
                bool basic = ReferenceEquals(feat, snap);
                foreach (string missing in new[] { "nothing", "dexterity", "pointBlankShot", "rapidShot", basic ? "weaponFocus" : "snapShot", basic ? null : "twoWeaponFighting", "attackBonus" })
                {
                    if (missing == null) continue;
                    UnitEntityData unit = SpawnFriendly("SwordWho", Near(3f, 3f));
                    unit.Descriptor.Stats.Dexterity.BaseValue = missing == "dexterity" ? 12 : 13;
                    Level(unit, fighter, null, missing == "attackBonus" ? 4 : 6);
                    if (missing != "pointBlankShot") unit.Descriptor.AddFact(Feat(PointBlankShotFeat));
                    if (missing != "rapidShot") unit.Descriptor.AddFact(Feat(RapidShotFeat));
                    if (basic && missing != "weaponFocus") Give(unit, WeaponFocusParametrized, "Pistol");
                    if (!basic && missing != "snapShot") unit.Descriptor.AddFact(snap);
                    if (!basic && missing != "twoWeaponFighting") unit.Descriptor.AddFact(Feat(TwoWeaponFightingFeat));
                    string title = feat.name + " without " + missing;
                    SignatureVisit(unit, fighter, controller =>
                    {
                        rules[title] = new JObject { ["offer"] = FeatOffer(controller, BasicFeatSelection, feat), ["attackBonus"] = controller.Preview.Stats.BaseAttackBonus.BaseValue,
                            ["dexterity"] = controller.Preview.Stats.Dexterity.PermanentValue };
                    });
                    Expect((string)rules[title]["offer"] == (missing == "nothing" ? "offered" : "refused"), title + " is " + rules[title]["offer"]);
                    yield return null;
                }
            }

            // Both taken at their own levels, by a fighter from the ordinary and the bonus feats, then never again.
            {
                JObject row = Row2(Record, "taken");
                UnitEntityData unit = SpawnFriendly("SwordTaken", Near(3f, 3f));
                foreach (object wait in BuildSwordsman(unit, fighter, row)) yield return wait;
                JudgeOwner(unit, fighter, row, "the fighter");
            }

            // A gunslinger's own bonus feat offers both, too.
            {
                JObject row = Row2(Record, "gunslinger 8");
                UnitEntityData unit = SpawnFriendly("SwordSlinger", Near(3f, 3f));
                unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(unit, slinger, null, 7);
                foreach (string guid in new[] { PointBlankShotFeat, RapidShotFeat, TwoWeaponFightingFeat }) unit.Descriptor.AddFact(Feat(guid));
                Give(unit, WeaponFocusParametrized, "Pistol");
                SignatureVisit(unit, slinger, controller => row["snapShot"] = FeatOffer(controller, CombatFeatSelection, snap));
                unit.Descriptor.AddFact(snap);
                SignatureVisit(unit, slinger, controller => row["swordAndPistol"] = FeatOffer(controller, CombatFeatSelection, sword));
                Expect((string)row["snapShot"] == "offered" && (string)row["swordAndPistol"] == "offered", "a gunslinger's bonus feat at level 8 offers " + row.ToString(Newtonsoft.Json.Formatting.None));
            }

            // With Call of the Wild, a character from before it was installed still has this mod's feat. It counts as the provider's.
            if (wild)
            {
                JObject row = Row2(Record, "older character");
                UnitEntityData unit = SpawnFriendly("SwordOlder", Near(3f, 3f));
                unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                Level(unit, fighter, null, 6);
                foreach (string guid in new[] { PointBlankShotFeat, RapidShotFeat, TwoWeaponFightingFeat, OwnSnapShot }) unit.Descriptor.AddFact(Feat(guid));
                Give(unit, WeaponFocusParametrized, "Pistol");
                row["hasProviders"] = unit.Descriptor.HasFact(snap);
                SignatureVisit(unit, fighter, controller =>
                {
                    row["snapShot"] = FeatOffer(controller, BasicFeatSelection, snap);
                    row["swordAndPistol"] = FeatOffer(controller, BasicFeatSelection, sword);
                });
                Drop(unit, OwnSnapShot);
                row["hasProvidersWithoutIt"] = unit.Descriptor.HasFact(snap);
                Expect((bool)row["hasProviders"] && (string)row["snapShot"] == "refused" && (string)row["swordAndPistol"] == "offered" && !(bool)row["hasProvidersWithoutIt"],
                    "this mod's Snap Shot beside Call of the Wild: " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        private static BlueprintCharacterClass Fighter => ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);

        /// <summary>Fighter 7 through the game's level-up, with Snap Shot as the bonus feat of level 6 and Sword and Pistol as the feat of level 7.</summary>
        private IEnumerable<object> BuildSwordsman(UnitEntityData unit, BlueprintCharacterClass fighter, JObject row, int first = 1)
        {
            for (int level = first; level <= 7; level++)
            {
                Pick[] picks = level == 1 ? new[] { new Pick(BasicFeatSelection, PointBlankShotFeat), new Pick(CombatFeatSelection, RapidShotFeat) } :
                    level == 2 ? new[] { new Pick(CombatFeatSelection, TwoWeaponFightingFeat) } :
                    level == 3 ? new[] { new Pick(BasicFeatSelection, ToughnessFeat) } :
                    level == 4 ? new[] { new Pick(CombatFeatSelection, ImprovedInitiativeFeat) } :
                    level == 6 ? new[] { new Pick(CombatFeatSelection, OneSnapShot.AssetGuid) } :
                    level == 7 ? new[] { new Pick(BasicFeatSelection, SwordAndPistolFeat) } : new Pick[0];
                JObject step = Row2(row, "level " + level);
                LevelWith(unit, fighter, level, picks, step);
                if (level == 1) unit.Descriptor.Stats.Dexterity.BaseValue = 18;
                if (level == 5) Give(unit, WeaponFocusParametrized, "Pistol");
                if (level >= 6) Expect(step["picks"].All(pick => (bool)pick["selected"]), "level " + level + " did not take its feat: " + step["picks"].ToString(Newtonsoft.Json.Formatting.None));
                yield return null;
            }
        }

        private void JudgeOwner(UnitEntityData unit, BlueprintCharacterClass next, JObject row, string title)
        {
            row["snapShots"] = Owned(unit, OneSnapShot.AssetGuid);
            row["swordAndPistols"] = Owned(unit, SwordAndPistolFeat);
            SignatureVisit(unit, next, controller =>
            {
                row["snapShotAgain"] = FeatOffer(controller, CombatFeatSelection, OneSnapShot);
                row["swordAndPistolAgain"] = FeatOffer(controller, CombatFeatSelection, Feat(SwordAndPistolFeat));
            });
            Expect((int)row["snapShots"] == 1 && (int)row["swordAndPistols"] == 1, title + " has Snap Shot " + row["snapShots"] + " and Sword and Pistol " + row["swordAndPistols"] + " times");
            Expect((string)row["snapShotAgain"] == "refused" && (string)row["swordAndPistolAgain"] == "refused", title + " can take a feat again: " + row["snapShotAgain"] + ", " + row["swordAndPistolAgain"]);
        }

        /// <summary>Retraining gives both feats back, lets the new build take them again, and leaves nothing behind.</summary>
        private IEnumerator<object> SwordRespec()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass fighter = Fighter;
            var rows = new JObject();
            Record["respecs"] = rows;
            Func<UnitEntityData> main = () => Game.Instance.Player.MainCharacter.Value;
            for (int round = 1; round <= 2; round++)
            {
                foreach (object wait in RespecInto(rows, "retraining " + round, new[] { new Pick(BasicFeatSelection, PointBlankShotFeat), new Pick(CombatFeatSelection, RapidShotFeat) }, null, fighter)) yield return wait;
                JObject row = Row2(rows, "build " + round);
                row["left"] = new JArray(Owned(main(), OneSnapShot.AssetGuid), Owned(main(), SwordAndPistolFeat));
                Expect(List(row["left"]) == "0,0", "retraining " + round + " left the feats " + List(row["left"]));
                foreach (object wait in BuildSwordsman(main(), fighter, row, 2)) yield return wait;
                JudgeOwner(main(), fighter, row, "build " + round);
            }
            foreach (object wait in RespecInto(rows, "last retraining", new Pick[0], null, fighter)) yield return wait;
            rows["left"] = new JArray(Owned(main(), OneSnapShot.AssetGuid), Owned(main(), SwordAndPistolFeat));
            Expect(List(rows["left"]) == "0,0", "the last retraining left the feats " + List(rows["left"]));
        }

        private const string SavedSwordsman = "KMG Sword And Pistol";

        /// <summary>A gunslinger who takes Snap Shot as the feat of level 7 and Sword and Pistol as the bonus feat of level 8.</summary>
        private IEnumerator<object> SwordSaveSetup()
        {
            Game.Instance.IsPaused = true;
            BlueprintCharacterClass slinger = Blueprint<BlueprintCharacterClass>("class");
            UnitEntityData unit = StarterCompanion(Near(2f, 0f));
            unit.IsBrainActive = false;
            unit.Descriptor.CustomName = SavedSwordsman;
            unit.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(unit, slinger, null, 6);
            foreach (string guid in new[] { PointBlankShotFeat, RapidShotFeat, TwoWeaponFightingFeat }) unit.Descriptor.AddFact(Feat(guid));
            Give(unit, WeaponFocusParametrized, "Pistol");
            LevelWith(unit, slinger, 7, new[] { new Pick(BasicFeatSelection, OneSnapShot.AssetGuid) }, Row2(Record, "level 7"));
            LevelWith(unit, slinger, 8, new[] { new Pick(CombatFeatSelection, SwordAndPistolFeat) }, Row2(Record, "level 8"));
            yield return GameSeconds(0.2);
            JudgeOwner(unit, Fighter, Row2(Record, "saved"), "the character to save");
        }

        /// <summary>After a load both feats are there once, cannot be taken again, and work.</summary>
        private IEnumerator<object> SwordSaveLoaded()
        {
            UnitEntityData unit = Named(SavedSwordsman);
            unit.IsBrainActive = false;
            JudgeOwner(unit, Fighter, Row2(Record, "loaded"), "the loaded character");
            foreach (object wait in SwordField(unit, new[]
            {
                new SwordCase { Name = "loaded, pistol and sword" },
                new SwordCase { Name = "loaded, Snap Shot without a sword", Off = null, NearEngaged = true, Near = 1 }
            })) yield return wait;
        }

        // ---- which foes answer a shot ----

        private sealed class SwordCase
        {
            internal string Name, Main = "Pistol", Off = "Sword", Target = "far", Like;
            internal bool Feat = true, Single, Reflexes, Hidden, Master, Quiet, Both, Automatic, TurnBased, Snap, Improved, NearEngaged, ReachEngaged;
            /// <summary>The fewest shots, and how often the adjacent foe and the foe with the longer reach must answer.</summary>
            internal int Shots = 1, Near, Reach = 1;
        }

        private static SwordCase[] SwordCases()
        {
            var cases = new List<SwordCase>
            {
                // Both arrangements of the hands, each with its control. With the sword in the main hand the third foe stands beside the shooter.
                new SwordCase { Name = "pistol and sword, no feat", Feat = false, Near = 1 },
                new SwordCase { Name = "pistol and sword", Like = "pistol and sword, no feat" },
                new SwordCase { Name = "sword and pistol, no feat", Main = "Sword", Off = "Pistol", Target = "beside", Feat = false, Near = 1 },
                new SwordCase { Name = "sword and pistol", Main = "Sword", Off = "Pistol", Target = "beside", Like = "sword and pistol, no feat" },
                new SwordCase { Name = "at the adjacent foe, no feat", Target = "near", Feat = false, Near = 1 },
                new SwordCase { Name = "at the adjacent foe", Target = "near", Like = "at the adjacent foe, no feat" },
                // Two rounds in one full attack are two provocations for a foe with Combat Reflexes.
                new SwordCase { Name = "double pistol and sword, no feat", Main = "DoubleBarreledPistol", Feat = false, Reflexes = true, Shots = 2, Near = 2, Reach = 2 },
                new SwordCase { Name = "double pistol and sword", Main = "DoubleBarreledPistol", Reflexes = true, Shots = 2, Reach = 2, Like = "double pistol and sword, no feat" },
                // The sword does not threaten a foe its wielder cannot see.
                new SwordCase { Name = "unseen adjacent foe", Hidden = true, Near = 1 },
                // Not two-weapon fighting with a melee weapon: every foe answers as if without the feat.
                new SwordCase { Name = "sword put away", Off = null, Near = 1 },
                new SwordCase { Name = "single shot", Single = true, Near = 1 },
                new SwordCase { Name = "two pistols", Off = "Pistol", Near = 1 },
                new SwordCase { Name = "both barrels at once", Main = "DoubleBarreledPistol", Both = true, Shots = 2, Near = 1 },
                new SwordCase { Name = "longbow", Main = "Longbow", Off = null, Near = 1 },
                // Only Snap Shot threatens the adjacent foe here.
                new SwordCase { Name = "Snap Shot without a sword", Off = null, Main = "DoubleBarreledPistol", Snap = true, NearEngaged = true, Near = 1 },
                // A shot that provokes nobody stays that way, whatever makes it so.
                new SwordCase { Name = "Point Blank Master", Master = true, Reach = 0 },
                new SwordCase { Name = "another effect", Quiet = true, Reach = 0 },
                // The sword hand loads nothing: one round is one shot, with every help a free reload could have.
                new SwordCase { Name = "no free hand to reload", Automatic = true },
            };
            // With Improved Snap Shot the pistol itself threatens the farther foe. That is not the sword's threat.
            if (HasCallOfTheWild) cases.Add(new SwordCase { Name = "Improved Snap Shot threatens the farther foe", Main = "DoubleBarreledPistol", Snap = true, Improved = true, NearEngaged = true, ReachEngaged = true });
            cases.Add(new SwordCase { Name = "turn-based, no feat", TurnBased = true, Feat = false, Near = 1 });
            cases.Add(new SwordCase { Name = "turn-based", TurnBased = true, Like = "turn-based, no feat" });
            return cases.ToArray();
        }

        /// <summary>The foes' attacks of opportunity against the shooter, and the shooter's own shots, from the game's rules.</summary>
        private sealed class SwordLedger : IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleAttackRoll>
        {
            internal UnitEntityData Shooter;
            internal bool Quiet;
            internal readonly List<UnitEntityData> Answers = new List<UnitEntityData>();
            internal readonly List<JObject> Shots = new List<JObject>();
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (ReferenceEquals(evt.Target, Shooter) && evt.IsAttackOfOpportunity) Answers.Add(evt.Initiator);
            }
            public void OnEventAboutToTrigger(RuleAttackRoll evt)
            {
                if (Quiet && ReferenceEquals(evt.Initiator, Shooter)) evt.DoNotProvokeAttacksOfOpportunity = true;
            }
            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (!ReferenceEquals(evt.Initiator, Shooter) || evt.Weapon == null || !evt.Weapon.Blueprint.IsRanged) return;
                Shots.Add(new JObject { ["weapon"] = evt.Weapon.Blueprint.name, ["target"] = evt.Target.Blueprint.name, ["bonus"] = evt.AttackBonus, ["ac"] = evt.TargetAC,
                    ["full"] = evt.RuleAttackWithWeapon != null && evt.RuleAttackWithWeapon.IsFullAttack, ["seconds"] = Math.Round(Now(), 2) });
            }
            internal void Clear() { Answers.Clear(); Shots.Clear(); }
        }

        private static BlueprintItemWeapon SwordItem(string name) => name == "Sword" ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem) :
            name == "Longbow" ? PlainWeapon(WeaponCategory.Longbow) : name == "Crossbow" ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeLightCrossbowGuid) :
            name.StartsWith("#", StringComparison.Ordinal) ? ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(name.Substring(1)) : AnyGun(name);

        private static void Arm(HandSlot hand, string name)
        {
            if (hand.HasItem) hand.RemoveItem(false);
            if (name == null) return;
            var item = new ItemEntityWeapon(SwordItem(name));
            hand.InsertItem(item);
            if (!ReferenceEquals(hand.MaybeItem, item)) throw new InvalidOperationException(name + " did not stay in its hand");
            if (name == "Pistol" || name == "DoubleBarreledPistol") FillGun(item, name);
        }

        private IEnumerator<object> SwordShots()
        {
            FindProjectileLane(out Vector3 from, out _);
            UnitEntityData shooter = Gunslinger("SwordShooter", from, 6, 14);
            foreach (string guid in new[] { TwoWeaponFightingFeat, PointBlankShotFeat, RapidShotFeat }) shooter.Descriptor.AddFact(Feat(guid));
            shooter.Descriptor.Proficiencies.Add(WeaponCategory.Longbow);

            // Which crossbows the game lets a character hold beside a melee weapon at all.
            BlueprintItemWeapon[] crossbows = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(value => value.Type != null && !value.IsNatural &&
                new[] { WeaponCategory.LightCrossbow, WeaponCategory.HeavyCrossbow, WeaponCategory.HandCrossbow, WeaponCategory.LightRepeatingCrossbow, WeaponCategory.HeavyRepeatingCrossbow }.Contains(value.Category) &&
                !FirearmKindNames.Any(kind => ReferenceEquals(Firearm(kind), value))).ToArray();
            BlueprintItemWeapon oneHanded = crossbows.Where(value => !value.IsTwoHanded && value.Type.AssetGuid != Firearm("Pistol").Type.AssetGuid && !IsGun(value))
                .OrderBy(value => value.Enchantments.Count).ThenBy(value => value.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            Record["crossbows"] = new JObject { ["items"] = crossbows.Length, ["inOneHand"] = crossbows.Count(value => !value.IsTwoHanded && !IsGun(value)), ["used"] = oneHanded == null ? null : oneHanded.name };
            var cases = SwordCases().ToList();
            if (oneHanded != null)
            {
                shooter.Descriptor.Proficiencies.Add(oneHanded.Category);
                cases.Insert(6, new SwordCase { Name = "crossbow and sword, no feat", Main = "#" + oneHanded.AssetGuid, Feat = false, Near = 1 });
                cases.Insert(7, new SwordCase { Name = "crossbow and sword", Main = "#" + oneHanded.AssetGuid, Like = "crossbow and sword, no feat" });
            }
            foreach (object wait in SwordField(shooter, cases.ToArray(), true)) yield return wait;
        }

        private static bool IsGun(BlueprintItemWeapon weapon) => FirearmKindNames.Any(kind => ReferenceEquals(Firearm(kind).Type, weapon.Type)) ||
            new[] { "DoubleBarreledPistol", "DoubleBarreledMusket" }.Any(kind => ReferenceEquals(DoubleGun(kind).Type, weapon.Type)) ||
            weapon.name.StartsWith("KMG_", StringComparison.Ordinal);

        /// <summary>The shooter and its three foes, the cases one after another, and then the other things that provoke.</summary>
        private IEnumerable<object> SwordField(UnitEntityData shooter, SwordCase[] cases, bool others = false)
        {
            Game game = Game.Instance;
            game.IsPaused = true;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            controller.Activate();
            CloseTurnTutorial();
            var silenced = SilenceOthers();
            FindProjectileLane(out Vector3 from, out Vector3 to);
            Vector3 along = (to - from).normalized;
            shooter.Translocate(from, null);
            UnitEntityData near = SpawnHostile(shooter, from + along * 12f), reach = SpawnHostile(shooter, from + along * 13f), third = SpawnHostile(shooter, from + along * 14f);
            UnitEntityData[] foes = { near, reach, third }, all = { shooter, near, reach, third };
            UnitEntityData main = game.Player.MainCharacter.Value;
            foreach (UnitEntityData unit in all)
            {
                unit.IsBrainActive = false;
                unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            }
            shooter.Descriptor.Stats.AdditionalAttackBonus.BaseValue = 60;
            observer.Shooters.Add(shooter);
            BlueprintItemWeapon longer = PlainWeapon(WeaponCategory.Glaive);
            Record["longerReach"] = new JObject { ["weapon"] = longer.name, ["feet"] = longer.Type.AttackRange.Value };
            near.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(SwordItem("Sword")));
            reach.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(longer));
            foreach (UnitEntityData foe in new[] { near, reach }) { foe.View.HandsEquipment.UpdateAll(); foe.Descriptor.Stats.Dexterity.BaseValue = 18; }
            var ledger = new SwordLedger { Shooter = shooter };
            repairReleases.Add(EventBus.Subscribe(ledger).Dispose);
            var ammunition = new AmmunitionScope();
            repairReleases.Add(ammunition.Dispose);
            var rows = new JObject();
            Record["cases"] = rows;
            yield return Until("the field's units", () => { game.IsPaused = false; return all.All(unit => unit.IsInState); }, 15);
            try
            {
                FightAll(shooter, foes);
                yield return GameSeconds(1);
                foreach (SwordCase test in cases)
                {
                    if (test.TurnBased && !SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue)
                    {
                        main.JoinCombat();
                        foreach (UnitEntityData foe in foes) if (!foe.Memory.Contains(main)) foe.Memory.Add(main);
                        game.Player.UpdateIsInCombat();
                        yield return GameSeconds(0.3);
                        SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                        controller.Activate();
                        CloseTurnTutorial();
                        yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 15);
                    }
                    foreach (object wait in SwordShot(test, shooter, foes, from, along, ammunition, ledger, rows)) yield return wait;
                }
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                yield return GameSeconds(0.5);
                if (others)
                    foreach (string action in new[] { "reload", "move", "stow" })
                        foreach (bool feat in new[] { false, true })
                            foreach (object wait in SwordOther(action, feat, shooter, foes, from, to, ammunition, ledger, rows)) yield return wait;
            }
            finally
            {
                foreach (UnitEntityData unit in all.Concat(new[] { main })) unit.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                CancelNatural();
                observer.Naturals.Clear();
                Restore(silenced);
            }
            yield return GameSeconds(0.4);
            game.IsPaused = true;
        }

        private void FightAll(UnitEntityData shooter, UnitEntityData[] foes)
        {
            foreach (UnitEntityData foe in foes)
            {
                Fight(shooter, foe);
                shooter.Memory.Add(foe).Visible = true;
                foe.Memory.Add(shooter).Visible = true;
            }
        }

        private static Vector3 Around(Vector3 along, float degrees, float meters) => Quaternion.AngleAxis(degrees, Vector3.up) * along * meters;

        /// <summary>Foes far off and every order ended, so that nothing provokes while the hands change.</summary>
        private IEnumerable<object> ClearField(UnitEntityData shooter, UnitEntityData[] foes, Vector3 at, Vector3 from, Vector3 along, bool realTime)
        {
            HoldReactions(shooter, foes);
            foreach (UnitEntityData unit in foes.Concat(new[] { shooter })) unit.Commands.InterruptAll(true);
            for (int i = 0; i < foes.Length; i++) foes[i].Translocate(from + along * (12f + i), null);
            shooter.Translocate(at, null);
            if (realTime) yield return GameSeconds(0.5); else yield return ReachRealSeconds(0.5f);
            foreach (UnitEntityData unit in foes.Concat(new[] { shooter })) unit.Commands.InterruptAll(true);
        }

        private static void HoldReactions(UnitEntityData shooter, IEnumerable<UnitEntityData> foes)
        {
            foreach (UnitEntityData unit in foes.Concat(new[] { shooter })) { unit.CombatState.AttackOfOpportunityCount = 0; unit.CombatState.Cooldown.AttackOfOpportunity = 1000f; }
        }

        private static void AllowReactions(IEnumerable<UnitEntityData> foes)
        {
            foreach (UnitEntityData foe in foes)
            {
                foe.CombatState.Cooldown.Initiative = 0f;
                foe.CombatState.Cooldown.AttackOfOpportunity = 0f;
                foe.CombatState.AttackOfOpportunityCount = foe.CombatState.AttackOfOpportunityPerRound;
            }
        }

        private IEnumerable<object> SwordShot(SwordCase test, UnitEntityData shooter, UnitEntityData[] foes, Vector3 from, Vector3 along,
            AmmunitionScope ammunition, SwordLedger ledger, JObject rows)
        {
            UnitEntityData near = foes[0], reach = foes[1], third = foes[2];
            JObject row = Row2(rows, test.Name);
            var added = new List<Fact>();
            Func<double, object> wait = seconds => test.TurnBased ? ReachRealSeconds((float)seconds) : GameSeconds(seconds);
            foreach (object step in ClearField(shooter, foes, from, from, along, !test.TurnBased)) yield return step;
            ammunition.Exactly(20, 20, 20);
            ItemSlot.IgnoreLock.Retain();
            try { Arm(shooter.Body.SecondaryHand, null); Arm(shooter.Body.PrimaryHand, test.Main); if (test.Off != null) Arm(shooter.Body.SecondaryHand, test.Off); }
            finally { ItemSlot.IgnoreLock.Release(); }
            shooter.View.HandsEquipment.UpdateAll();
            shooter.View.HandsEquipment.ForceSwitch(true);
            bool had = Owned(shooter, SwordAndPistolFeat) > 0, hadSnap = Owned(shooter, OneSnapShot.AssetGuid) > 0;
            if (test.Feat && !had) added.Add(shooter.Descriptor.AddFact(Feat(SwordAndPistolFeat)));
            if (test.Snap && !hadSnap) { added.Add(shooter.Descriptor.AddFact(OneSnapShot)); added.Add(Give(shooter, WeaponFocusParametrized, "Pistol")); }
            if (test.Improved) added.Add(shooter.Descriptor.AddFact(WildFeat("improved_snap_shot")));
            if (test.Master) added.Add(Give(shooter, PointBlankMasterGuid, "Pistol"));
            if (test.Reflexes) foreach (UnitEntityData foe in new[] { near, reach }) foe.Descriptor.AddFact(Feat(CombatReflexesFeat));
            if (test.Automatic) { added.Add(AddFeat(shooter, RapidReloadPistolChoice)); PaperMode(shooter, true); AutoUseReload(shooter); } else shooter.AutoUseAbility = null;
            if (test.Hidden) near.Descriptor.State.AddCondition(UnitCondition.Invisible);
            ledger.Quiet = test.Quiet;
            try
            {
                near.Translocate(from + Around(along, 40f, 1.3f), null);
                reach.Translocate(from + Around(along, -40f, 3.2f), null);
                third.Translocate(test.Target == "beside" ? from + Around(along, 130f, 1.3f) : from + along * 5f, null);
                UnitEntityData target = test.Target == "near" ? near : third;
                yield return wait(0.8);
                if (test.TurnBased)
                {
                    CombatController controller = Game.Instance.TurnBasedCombatController;
                    TurnController current = controller.CurrentTurn;
                    foreach (object step in WaitWitnessTurn(shooter, controller, row, "turn", current != null && current.Unit == shooter ? current : null)) yield return step;
                }
                else yield return Until(test.Name + " initiative", () => { foreach (UnitEntityData unit in foes.Concat(new[] { shooter })) unit.CombatState.Cooldown.Initiative = 0f;
                    return shooter.CombatState.CanActInCombat && near.CombatState.CanActInCombat && reach.CombatState.CanActInCombat; }, 15);
                // The stage itself: both foes threaten the shooter, the third does not, and the sword reaches only the adjacent one.
                WeaponSlot blade = test.Main == "Sword" ? shooter.Body.PrimaryHand : test.Off == "Sword" ? shooter.Body.SecondaryHand : null;
                row["stage"] = new JObject
                {
                    ["nearThreatens"] = near.IsEngage(shooter), ["reachThreatens"] = reach.IsEngage(shooter), ["thirdThreatens"] = third.IsEngage(shooter),
                    ["engagedBy"] = shooter.CombatState.EngagedBy.Count(), ["swordReachesNear"] = blade != null && shooter.IsReach(near, blade), ["swordReachesReach"] = blade != null && shooter.IsReach(reach, blade),
                    ["shooterThreatensNear"] = shooter.IsEngage(near), ["shooterThreatensReach"] = shooter.IsEngage(reach)
                };
                JToken stage = row["stage"];
                Expect((bool)stage["nearThreatens"] && (bool)stage["reachThreatens"] && !(bool)stage["thirdThreatens"] && (int)stage["engagedBy"] == 2 &&
                    (bool)stage["swordReachesNear"] == (blade != null) && !(bool)stage["swordReachesReach"] && (!test.NearEngaged || (bool)stage["shooterThreatensNear"]) &&
                    (!test.ReachEngaged || (bool)stage["shooterThreatensReach"]), test.Name + ": the units do not stand as the case needs: " + stage.ToString(Newtonsoft.Json.Formatting.None));
                JObject counts = ammunition.Counts();
                shooter.CombatState.Cooldown.StandardAction = shooter.CombatState.Cooldown.MoveAction = 0f;
                AllowReactions(new[] { near, reach });
                ledger.Clear();
                observer.Naturals.Clear();
                for (int i = 0; i < 8; i++) observer.Naturals.Enqueue(15);
                if (test.Automatic)
                {
                    // The same answer from the reload button while the sword is held: no free hand, no reload.
                    ItemEntityWeapon gun = shooter.Body.PrimaryHand.MaybeWeapon;
                    SetRounds(gun, false);
                    Ability reload = shooter.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                    row["reloadOffered"] = new AbilityData(reload).IsAvailable;
                    Expect(!(bool)row["reloadOffered"], test.Name + ": the pistol can be reloaded with a sword in the other hand");
                    SetRounds(gun, true);
                }
                double began = Now();
                if (test.Both)
                {
                    UnitUseAbility both = Use(shooter, FireBoth(), target, row);
                    yield return Until(test.Name, () => both.IsFinished && (both.ExecutionProcess == null || both.ExecutionProcess.IsEnded) || Now() > began + 12, 40);
                    row["result"] = both.Result.ToString();
                }
                else
                {
                    var attack = new UnitAttack(target) { IsSingleAttack = test.Single };
                    attack.IgnoreCooldown(null);
                    shooter.Commands.Run(attack);
                    float real = Time.realtimeSinceStartup;
                    yield return Until(test.Name, () => attack.IsFinished || Now() > began + 15 || Time.realtimeSinceStartup > real + 30f, 45);
                    row["result"] = attack.Result.ToString();
                }
                yield return wait(0.6);
                float ending = Time.realtimeSinceStartup;
                yield return Until(test.Name + " answers", () => !foes.Any(foe => foe.Commands.Raw.Any(value => value is UnitAttackOfOpportunity && !value.IsFinished)) || Time.realtimeSinceStartup > ending + 15f, 25);
                yield return wait(0.4);
                observer.Naturals.Clear();
                CancelNatural();
                row["shots"] = new JArray(ledger.Shots.ToArray());
                row["near"] = ledger.Answers.Count(value => ReferenceEquals(value, near));
                row["reach"] = ledger.Answers.Count(value => ReferenceEquals(value, reach));
                row["others"] = ledger.Answers.Count - (int)row["near"] - (int)row["reach"];
                row["paperUsed"] = (int)counts["paperCartridges"] - (int)ammunition.Counts()["paperCartridges"];
                Expect(ledger.Shots.Count >= test.Shots && ledger.Shots.All(shot => (string)shot["target"] == target.Blueprint.name), test.Name + ": " + ledger.Shots.Count + " shots at the target");
                Expect((int)row["near"] == test.Near && (int)row["reach"] == test.Reach && (int)row["others"] == 0,
                    test.Name + ": the adjacent foe answered " + row["near"] + "/" + test.Near + ", the farther one " + row["reach"] + "/" + test.Reach + ", others " + row["others"]);
                if (test.Automatic) Expect(ledger.Shots.Count == 1 && (int)row["paperUsed"] == 0, test.Name + ": " + ledger.Shots.Count + " shots and " + row["paperUsed"] + " cartridges with one round and no free hand");
                if (test.Like != null)
                {
                    // The feat changes who answers. It changes neither the number of shots nor what they roll with.
                    JToken control = rows[test.Like]?["shots"];
                    Expect(control != null && control.Count() == ledger.Shots.Count && Enumerable.Range(0, ledger.Shots.Count).All(i => (int)control[i]["bonus"] == (int)ledger.Shots[i]["bonus"] && (bool)control[i]["full"] == (bool)ledger.Shots[i]["full"]),
                        test.Name + ": the shots are not those of the control");
                }
            }
            finally
            {
                ledger.Quiet = false;
                HoldReactions(shooter, foes);
                if (test.Hidden) near.Descriptor.State.RemoveCondition(UnitCondition.Invisible);
                if (test.Reflexes) foreach (UnitEntityData foe in new[] { near, reach }) Drop(foe, CombatReflexesFeat);
                if (test.Automatic) { PaperMode(shooter, false); shooter.AutoUseAbility = null; }
                foreach (Fact fact in added) if (fact != null) shooter.Descriptor.RemoveFact(fact);
            }
        }

        /// <summary>Reloading, leaving and putting weapons away provoke as they always did, with the feat and without it.</summary>
        private IEnumerable<object> SwordOther(string action, bool feat, UnitEntityData shooter, UnitEntityData[] foes, Vector3 from, Vector3 to,
            AmmunitionScope ammunition, SwordLedger ledger, JObject rows)
        {
            UnitEntityData near = foes[0], reach = foes[1];
            Vector3 along = (to - from).normalized;
            JObject row = Row2(rows, action + (feat ? "" : ", no feat"));
            foreach (object step in ClearField(shooter, foes, to, from, along, true)) yield return step;
            ammunition.Exactly(20, 20, 20);
            ItemSlot.IgnoreLock.Retain();
            try
            {
                Arm(shooter.Body.SecondaryHand, null);
                Arm(shooter.Body.PrimaryHand, "Pistol");
                if (action != "reload") Arm(shooter.Body.SecondaryHand, "Sword");
            }
            finally { ItemSlot.IgnoreLock.Release(); }
            shooter.AutoUseAbility = null;
            shooter.View.HandsEquipment.UpdateAll();
            shooter.View.HandsEquipment.ForceSwitch(true);
            Fact added = feat ? shooter.Descriptor.AddFact(Feat(SwordAndPistolFeat)) : null;
            int set = shooter.Body.CurrentHandEquipmentSetIndex;
            try
            {
                near.Translocate(to + Around(along, 40f, 1.3f), null);
                reach.Translocate(to + Around(along, -40f, 3.2f), null);
                yield return GameSeconds(0.8);
                yield return Until(action + " initiative", () => { foreach (UnitEntityData unit in foes.Concat(new[] { shooter })) unit.CombatState.Cooldown.Initiative = 0f;
                    return shooter.CombatState.CanActInCombat && near.CombatState.CanActInCombat && reach.CombatState.CanActInCombat; }, 15);
                row["engagedBy"] = shooter.CombatState.EngagedBy.Count();
                Expect((int)row["engagedBy"] == 2, action + ": " + row["engagedBy"] + " foes threaten the shooter");
                shooter.CombatState.Cooldown.StandardAction = shooter.CombatState.Cooldown.MoveAction = 0f;
                AllowReactions(new[] { near, reach });
                ledger.Clear();
                double began = Now();
                if (action == "reload")
                {
                    SetRounds(shooter.Body.PrimaryHand.MaybeWeapon, false);
                    UnitUseAbility use = Use(shooter, (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"), shooter, row);
                    yield return Until(action, () => use.IsFinished || Now() > began + 12, 40);
                    row["rounds"] = RoundsIn(shooter.Body.PrimaryHand.MaybeWeapon);
                    Expect((int)row["rounds"] == 1, "the reload did not load the pistol");
                }
                else if (action == "move")
                {
                    var move = new UnitMoveTo(from, 0.3f);
                    shooter.Commands.Run(move);
                    yield return Until(action, () => move.IsFinished || Now() > began + 12, 40);
                    row["moved"] = Math.Round((shooter.Position - to).magnitude, 2);
                    Expect((double)row["moved"] > 3d, "the shooter did not leave");
                }
                else
                {
                    int next = (set + 1) % shooter.Body.HandsEquipmentSets.Count;
                    ItemSlot.IgnoreLock.Retain();
                    try { Arm(shooter.Body.HandsEquipmentSets[next].SecondaryHand, null); Arm(shooter.Body.HandsEquipmentSets[next].PrimaryHand, null); }
                    finally { ItemSlot.IgnoreLock.Release(); }
                    shooter.Body.CurrentHandEquipmentSetIndex = next;
                }
                yield return GameSeconds(4);
                row["near"] = ledger.Answers.Count(value => ReferenceEquals(value, near));
                row["reach"] = ledger.Answers.Count(value => ReferenceEquals(value, reach));
                Expect((int)row["near"] == 1 && (int)row["reach"] == 1, action + (feat ? " with" : " without") + " the feat: the adjacent foe answered " + row["near"] + ", the farther one " + row["reach"]);
            }
            finally
            {
                HoldReactions(shooter, foes);
                if (added != null) shooter.Descriptor.RemoveFact(added);
            }
            shooter.Body.CurrentHandEquipmentSetIndex = set;
            yield return GameSeconds(1);
        }
    }
}
