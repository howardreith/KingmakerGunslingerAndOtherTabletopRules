using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Common;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The other Stolen Lands Fixes options. Each script writes named facts; the same facts from a process without Tabletop
    /// Expansion are what the other mod does by itself, so a difference is this mod's. Names with "te." need this mod.
    /// </summary>
    internal sealed partial class StolenLandsDazeProbe
    {
        private const string Stance = "3dccdf27a8209af478ac71cded18a271", StanceFortitude = "727fcc6ef87e568479ab9dc3a8a5dc6c", FortitudeBuff = "21ff8159995fe194b81d89b1c83f33a3",
            RageFortitude = "c6ceaa9bb284fae4c908658a05aa5f4d", Rage = "da8ce41ac3cd74742b80984ccc3c9613", IncreasedReduction = "d10496e92d0799a40bb3930b8f4fda0d",
            ControlledRage = "6359e4bc26d1f311c36c0e8f7aee8f2d", FeintTarget = "24a97d57a4514e0ca559e5cedaa06670", Oread = "7ef60bcda0204429bf4859e2faa3cbf8",
            Nodachi = "35b7082d98ff45ba51dce536a1bc68a1", Pistol = "a303d71d244640959827e9464df5a867", AnimateDead = "4b76d32feb089ad4499c3a1ce8e1ac27",
            ArcaneProtection = "868a0ad22d7fa4d4480deb50a9dca681", HelmetFeature = "32c73d4df6c4f4746a748bc1f140d629", Gunslinger = "abca4797366d4df0831a418eee39069a";

        /// <summary>Every blueprint the other mod edits, apart from the native Daze.</summary>
        private static readonly string[] Edited =
        {
            StanceFortitude, IncreasedReduction, FortitudeBuff, Stance, AnimateDead, "4c1556984f24e5c4282c6fcda832b7b2", "76a11b460be25e44ca85904d6806e5a3", "9b75cb3bd3108a24c81329a3734f2248",
            "43a1ea314c59c4a4eb2c193a1e17b805", ArcaneProtection, HelmetFeature, "9656b1c7214180f4b9a6ab56f83b92fb", "5ef652f325d21414d8565fcfb19d8177", "9d4a139cb5605fa409b1be3ad6e87ba9",
            "a3a5ccc9c670e6f4ca4a686d23b89900", "31acd268039966940872c916782ae018", "cfe8c5683c759f047a56a4b5e77ac93f", "f1c8ec6179505714083ed9bd47599268", "d686790990d66394b937f0a1ad536682",
            "9ab054026b5c90c4097552792a80f7f2", "8df12b4e95fee2846a4c78b1bb2faa50", "3cfeae23012c8b9488b5b36d51ee4a8d", "8e2cc3e249d794b4aa5428437f20556d", "f95f4f3a10917114c82bcbebc4d0fd36",
            "0db9a2b013e8fc6409611c2a16ae56bc", "0e7a0b96f67660c4ca74786c187a02d2", "01d51ff5f3db2164b88aaa662a9b0f2e", "34682af5f1b1a814bb174077dc3b4ee2", "67819271767a9dd4fbfd4ae700befea0"
        };

        private readonly JObject facts = new JObject();
        private bool HasProduct => HasOwn;

        private void Fact(string name, object value) => facts[name] = value == null ? JValue.CreateNull() : JToken.FromObject(value);

        // ---- R5, R7, R8, R10 to R13: what the finished game data and its texts say ----

        private IEnumerator<object> TablesScript()
        {
            Record["facts"] = facts;
            var graphs = new JObject();
            Record["graphs"] = graphs;
            foreach (string guid in Edited)
            {
                BlueprintScriptableObject blueprint = ResourcesLibrary.TryGetBlueprint(guid);
                JObject graph = StolenLandsObserver.Graph(blueprint);
                graphs[guid] = new JObject { ["name"] = blueprint?.name, ["graph"] = graph["graph"] };
                Fact("graph." + guid, graph["sha256"]);
                Expect(blueprint != null, new JObject { ["as"] = "tables", ["pair"] = guid }, "the blueprint is missing");
                var fact = blueprint as BlueprintUnitFact;
                var item = blueprint as BlueprintItem;
                var enchantment = blueprint as BlueprintItemEnchantment;
                if (fact != null) { Fact("name." + guid, fact.Name); Fact("text." + guid, fact.Description); }
                if (item != null) { Fact("name." + guid, item.Name); Fact("text." + guid, item.Description); }
                if (enchantment != null) { Fact("name." + guid, enchantment.Name); Fact("text." + guid, enchantment.Description); }
            }

            foreach (string bracers in new[] { "0e7a0b96f67660c4ca74786c187a02d2", "01d51ff5f3db2164b88aaa662a9b0f2e", "34682af5f1b1a814bb174077dc3b4ee2" })
                Fact("bracersNotes." + bracers, System.Text.RegularExpressions.Regex.Matches((string)facts["text." + bracers] ?? string.Empty, "proficiency with longbows and shortbows").Count);

            // Every action with the range that SLF rewrites, and how its tooltip names the target.
            foreach (BlueprintAbility ability in ResourcesLibrary.GetBlueprints<BlueprintAbility>().Where(one => one != null && one.Range == AbilityRange.DoubleMove).OrderBy(one => one.AssetGuid, StringComparer.Ordinal))
            {
                string text = ability.GetTarget();
                bool own = ability.name.StartsWith("KMG", StringComparison.Ordinal);
                Fact((own ? "te." : string.Empty) + "target." + ability.AssetGuid, ability.name + ": " + text);
                Expect(text == null || text.IndexOf(" 0 ", StringComparison.Ordinal) < 0, new JObject { ["as"] = "tables", ["pair"] = ability.name }, "the tooltip still names zero feet: " + text);
            }

            // The class and race lists as the desktop screens ask for them; the getters use nothing of their screen.
            var progression = Game.Instance.BlueprintRoot.Progression;
            BlueprintCharacterClass[] classes = progression.CharacterClasses;
            BlueprintRace[] races = progression.CharacterRaces;
            foreach (Type screen in new[] { typeof(CharBPhaseClassInChargen), typeof(CharBPhaseClass) })
            {
                var shown = (BlueprintCharacterClass[])screen.GetProperty("m_ClassesCollection", Any).GetValue(FormatterServices.GetUninitializedObject(screen), null);
                Listed(screen.Name, shown, classes, one => one.Name);
                Fact((HasProduct ? "te." : string.Empty) + screen.Name + ".gunslinger", shown.Count(one => one != null && one.AssetGuid == Gunslinger));
                // Base classes first, each part by name.
                string[] order = shown.Select(one => (one.PrestigeClass ? "1" : "0") + one.Name).ToArray();
                Fact(screen.Name + ".sorted", order.SequenceEqual(order.OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)));
            }
            var shownRaces = (BlueprintRace[])typeof(CharBPhaseRace).GetProperty("m_RacesCollection", Any).GetValue(FormatterServices.GetUninitializedObject(typeof(CharBPhaseRace)), null);
            Listed("CharBPhaseRace", shownRaces, races, one => one.Name);
            Fact((HasProduct ? "te." : string.Empty) + "CharBPhaseRace.oread", shownRaces.Count(one => one != null && one.AssetGuid == Oread));
            Expect(ReferenceEquals(progression.CharacterClasses, classes) && ReferenceEquals(progression.CharacterRaces, races), new JObject { ["as"] = "tables", ["pair"] = "lists" }, "asking for a list replaced the game's own");
            yield break;
        }

        private void Listed<T>(string name, T[] shown, T[] source, Func<T, string> text) where T : BlueprintScriptableObject
        {
            Record["list." + name] = new JArray(shown.Select(one => (object)(text(one) + " " + one.AssetGuid)).ToArray());
            Expect(shown.Length == source.Length && shown.Distinct().Count() == source.Distinct().Count() && !shown.Except(source).Any(), new JObject { ["as"] = "tables", ["pair"] = name }, "the shown list has other entries than the game's");
        }

        // ---- R1, R4, R5, R6, R9: the same creature with each option's facts ----

        private IEnumerator<object> MechanicsScript()
        {
            Record["facts"] = facts;
            List<Actor> actors = Casters(out Func<bool> ready);
            yield return Until("the units", ready, 30);
            Bind(actors);
            List<UnitEntityData> foes = Targets(2, 4, true, out ready);
            yield return Until("the targets", ready, 30);
            UnitEntityData unit = actors[0].Unit, ally = actors[1].Unit, foe = foes[0];
            // Each part is judged on its own, so an error in one does not hide the others.
            var parts = new Dictionary<string, IEnumerator<object>>
            {
                { "weapon training", TrainingScript(unit, foe) }, { "stag helmet", HelmetScript(unit, ally, foe) }
            };
            foreach (var part in parts)
                while (true)
                {
                    bool more;
                    try { more = part.Value.MoveNext(); }
                    catch (Exception error)
                    {
                        findings.Add(part.Key + ": " + error);
                        break;
                    }
                    if (!more) break;
                    yield return part.Value.Current;
                }
        }

        private IEnumerator<object> TrainingScript(UnitEntityData unit, UnitEntityData foe)
        {
            // R5: a typed bonus from the bracers beside a stronger one, shown again and again, then really rolled. Nothing may stay behind.
            ModifiableValue attack = unit.Stats.AdditionalAttackBonus;
            int before = attack.Modifiers.Count();
            var weapons = new Dictionary<string, ItemEntityWeapon> { { "bow", Weapon("StandardLongbow") }, { "crossbow", Weapon("StandardHeavyCrossbow") } };
            if (HasProduct)
            {
                weapons["te.pistol"] = new ItemEntityWeapon(Find<BlueprintItemWeapon>(Pistol));
                weapons["te.nodachi"] = new ItemEntityWeapon(Find<BlueprintItemWeapon>(Nodachi));
            }
            foreach (bool on in Provided ? new[] { true, false } : new[] { true })
            {
                Option("FixWeaponGroupAttackBonus", on);
                foreach (string stage in new[] { "bare", "bracers", "bracersAndStronger" })
                {
                    if (stage == "bracers") unit.Body.Wrist.InsertItem(Find<BlueprintItem>("0e7a0b96f67660c4ca74786c187a02d2").CreateEntity());
                    ModifiableValue.Modifier stronger = stage == "bracersAndStronger" ? attack.AddModifier(5, (Kingmaker.Blueprints.GameLogicComponent)null, ModifierDescriptor.Competence) : null;
                    foreach (var weapon in weapons)
                    {
                        string name = (weapon.Key.StartsWith("te.", StringComparison.Ordinal) ? weapon.Key.Replace("te.", "te.training.") : "training." + weapon.Key) + (on ? "." : ".off.") + stage;
                        int held = attack.Modifiers.Count();
                        // The sheet and its tooltip, four times; then the roll they announce, with its log line; then the sheet again.
                        string[] shown = Enumerable.Range(0, 4).Select(one => Sheet(unit, weapon.Value)).ToArray();
                        var bonus = Rulebook.Trigger(new RuleCalculateAttackBonus(unit, foe, weapon.Value, 0));
                        StatModifiersBreakdown.Clear();
                        StatModifiersBreakdown.AddAttackRule(bonus);
                        string logged = Lines();
                        string after = Sheet(unit, weapon.Value);
                        Fact(name + ".shown", shown[0]);
                        Fact(name + ".rolled", bonus.Result + " against the target; log: " + logged);
                        Expect(shown.Concat(new[] { after }).Distinct().Count() == 1, new JObject { ["as"] = "weapon training", ["pair"] = name }, "the sheet changes when it is shown again: " + string.Join(" | ", shown.Concat(new[] { after }).Distinct().ToArray()));
                        Expect(attack.Modifiers.Count() == held, new JObject { ["as"] = "weapon training", ["pair"] = name }, "showing or rolling left " + (attack.Modifiers.Count() - held) + " modifiers");
                    }
                    stronger?.Remove();
                }
                unit.Body.Wrist.RemoveItem();
            }
            Option("FixWeaponGroupAttackBonus", true);
            Fact("training.leftBehind", attack.Modifiers.Count() - before);

            // Two training facts of unequal rank on one weapon that belongs to both groups.
            Fact blades = unit.Descriptor.AddFact(Find<BlueprintUnitFact>("2a0ce0186af38ed419f47fce16f93c2a")), poles = unit.Descriptor.AddFact(Find<BlueprintUnitFact>("c062c6d16aecddc4ab67d9c783b2ad46"));
            foreach (string stage in new[] { "blades1Poles1", "blades1Poles3", "blades4Poles3" })
            {
                while (poles.GetRank() < (stage == "blades1Poles1" ? 1 : 3)) ((Feature)poles).AddRank();
                while (blades.GetRank() < (stage == "blades4Poles3" ? 4 : 1)) ((Feature)blades).AddRank();
                var part = unit.Get<UnitPartWeaponTraining>();
                var ranked = new Dictionary<string, ItemEntityWeapon> { { "training.ranks.greatsword.", Weapon("StandardGreatsword") }, { "training.ranks.glaive.", Weapon("StandardGlaive") } };
                if (HasProduct) ranked["te.training.ranks.nodachi."] = weapons["te.nodachi"];
                foreach (var weapon in ranked) Fact(weapon.Key + stage, "rank " + part.GetWeaponRank(weapon.Value) + ", " + Sheet(unit, weapon.Value));
                if (HasProduct) Expect(part.GetWeaponRank(weapons["te.nodachi"]) == Math.Max(blades.GetRank(), poles.GetRank()), new JObject { ["as"] = "weapon training", ["pair"] = stage }, "the Nodachi does not use the greater rank");
            }
            unit.Descriptor.RemoveFact(blades);
            unit.Descriptor.RemoveFact(poles);
            yield break;
        }

        /// <summary>The character sheet's own numbers for a weapon, and the lines of its attack tooltip.</summary>
        private static string Sheet(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            var shown = UIUtilityItem.GetAttackParametersEntity(weapon, unit.Descriptor, true);
            StatModifiersBreakdown.Clear();
            StatModifiersBreakdown.AddAttackRule(Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(unit, weapon, 0)));
            return string.Join("/", shown.Attacks.Select(one => "+" + one).ToArray()) + ", damage " + shown.Damage + ": " + Lines();
        }

        private static string Lines()
        {
            object data = StatModifiersBreakdown.Build();
            var lines = (System.Collections.IEnumerable)data.GetType().GetField("Bonuses", Any).GetValue(data);
            return string.Join(", ", lines.Cast<object>().Select(one => string.Join(" ", one.GetType().GetFields(Any).Where(field => !field.IsStatic).Select(field => field.GetValue(one)?.ToString()).Where(text => !string.IsNullOrEmpty(text) && text != "None").ToArray())).OrderBy(text => text, StringComparer.Ordinal).ToArray());
        }

        private IEnumerator<object> HelmetScript(UnitEntityData unit, UnitEntityData ally, UnitEntityData foe)
        {
            ModifiableValue attack = unit.Stats.AdditionalAttackBonus;
            int before = attack.Modifiers.Count();
            // R6: the helmet beside a feint. Asking whether the target is flat-footed must not use the feint up.
            Fact helmet = unit.Descriptor.AddFact(Find<BlueprintUnitFact>(HelmetFeature));
            foreach (UnitEntityData attacker in new[] { unit, ally }) yield return Until("the attackers to be seen", () => foe.IsInState, 5);
            // A pistol only fires for a creature that has Grit.
            Fact grit = HasProduct ? unit.Descriptor.AddFact(Find<BlueprintUnitFact>("4c5aa9c4bc2843229b83eb57a80f9f1f")) : null;
            ItemEntityWeapon sword = Weapon("StandardLongsword");
            Fact("helmet.sword", Roll(unit, foe, sword));
            Fact("helmet.withoutHelmet", Roll(ally, foe, sword));
            ModifiableValue.Modifier insight = attack.AddModifier(4, (Kingmaker.Blueprints.GameLogicComponent)null, ModifierDescriptor.Insight);
            Fact("helmet.strongerInsight", Roll(unit, foe, sword));
            // A target that has lost its Dexterity bonus: the case the helmet is for.
            foe.Descriptor.State.AddCondition(UnitCondition.LoseDexterityToAC);
            Fact("helmet.open.strongerInsight", Roll(unit, foe, sword));
            insight.Remove();
            Fact("helmet.open.sword", Roll(unit, foe, sword));
            helmet = Adds(unit, foe, helmet, "helmet.open.", () => sword);
            helmet = Adds(unit, foe, helmet, "helmet.open.bow.", () => Weapon("StandardLongbow"));
            Fact("helmet.open.withoutHelmet", Roll(ally, foe, sword));
            if (HasProduct) helmet = Adds(unit, foe, helmet, "te.helmet.open.pistol.", LoadedPistol);
            foe.Descriptor.State.RemoveCondition(UnitCondition.LoseDexterityToAC);
            Fact("helmet.closedAgain", Roll(unit, foe, sword));
            // Two engaged attackers with orders against the same target flank it. The orders are taken back before they act.
            foreach (UnitEntityData attacker in new[] { unit, ally })
            {
                attacker.CombatState.Engage(foe);
                attacker.Commands.Run(new UnitAttack(foe));
            }
            Fact("helmet.flanked", foe.CombatState.IsFlanked);
            helmet = Adds(unit, foe, helmet, "helmet.flanked.", () => sword);
            if (HasProduct) helmet = Adds(unit, foe, helmet, "te.helmet.flanked.pistol.", LoadedPistol);
            foreach (UnitEntityData attacker in new[] { unit, ally })
            {
                attacker.Commands.InterruptAll(true);
                attacker.CombatState.Disengage(foe);
            }
            Fact("helmet.flankedAfter", foe.CombatState.IsFlanked);
            if (HasProduct)
            {
                // Whole attacks, in the order that matters: another wearer, the performer's shot without Ranged Feint, then the sword.
                BlueprintBuff feint = Find<BlueprintBuff>(FeintTarget);
                Func<int> feints = () => foe.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(buff => ReferenceEquals(buff.Blueprint, feint));
                Func<UnitEntityData, ItemEntityWeapon, string> strike = (attacker, weapon) =>
                {
                    var made = Rulebook.Trigger(new RuleAttackWithWeapon(attacker, foe, weapon, 0));
                    return "bonus " + made.AttackRoll.AttackBonus + ", flat-footed " + made.AttackRoll.IsTargetFlatFooted + ", feints left " + feints();
                };
                var ranged = feint.ComponentsArray.Select(one => one.GetType().GetField("RangedFeintFact", Any)?.GetValue(one)).OfType<BlueprintUnitFact>().FirstOrDefault();
                Fact("te.helmet.rangedFeint", ranged == null ? "no such feat in this game" : ranged.name);
                Fact otherHelmet = ally.Descriptor.AddFact(Find<BlueprintUnitFact>(HelmetFeature));
                Fact("te.helmet.beforeFeint", strike(unit, sword));
                Fact("te.helmet.otherBeforeFeint", strike(ally, sword));
                foe.Descriptor.AddBuff(feint, unit, TimeSpan.FromSeconds(12));
                for (int ask = 0; ask < 3; ask++) Rulebook.Trigger(new RuleCheckTargetFlatFooted(unit, foe));
                Fact("te.helmet.feintedOther", strike(ally, sword));
                Fact("te.helmet.feintedShot", strike(unit, LoadedPistol()));
                Expect(feints() == 1, new JObject { ["as"] = "helmet", ["pair"] = "feint" }, "another attacker or a shot without Ranged Feint used the feint up");
                Fact("te.helmet.feintedSword", strike(unit, sword));
                Expect(feints() == 0, new JObject { ["as"] = "helmet", ["pair"] = "feint" }, "the performer's blow left the feint");
                Fact("te.helmet.afterFeint", strike(unit, sword));
                if (ranged != null)
                {
                    Fact owned = unit.Descriptor.AddFact(ranged);
                    foe.Descriptor.AddBuff(feint, unit, TimeSpan.FromSeconds(12));
                    Fact("te.helmet.feintedShotWithFeat", strike(unit, LoadedPistol()));
                    Expect(feints() == 0, new JObject { ["as"] = "helmet", ["pair"] = "feint" }, "a shot with Ranged Feint left the feint");
                    unit.Descriptor.RemoveFact(owned);
                }
                // The same blow without the helmet on a feint of its own shows what the helmet adds.
                unit.Descriptor.RemoveFact(helmet);
                foe.Descriptor.AddBuff(feint, unit, TimeSpan.FromSeconds(12));
                Fact("te.helmet.feintedSwordWithoutHelmet", strike(unit, sword));
                helmet = unit.Descriptor.AddFact(Find<BlueprintUnitFact>(HelmetFeature));
                ally.Descriptor.RemoveFact(otherHelmet);
            }
            Fact("helmet.leftBehind", attack.Modifiers.Count() - before);
            unit.Descriptor.RemoveFact(helmet);
            if (grit != null) unit.Descriptor.RemoveFact(grit);
        }

        /// <summary>What twenty points of slashing damage do, and what the sheet lists.</summary>
        private static string Reduced(UnitEntityData unit, UnitEntityData from)
        {
            int before = unit.Descriptor.Damage;
            var damage = new PhysicalDamage(new DiceFormula(0, DiceType.Zero), PhysicalDamageForm.Slashing);
            damage.AddBonus(20);
            Rulebook.Trigger(new RuleDealDamage(from, unit, damage));
            int dealt = unit.Descriptor.Damage - before;
            unit.Descriptor.Damage = before;
            var listed = (Array)typeof(UnitDescriptionHelper).GetMethod("ExtractDamageReductions", Any).Invoke(null, new object[] { unit });
            return "dealt " + dealt + ", listed " + listed.Length;
        }

        private static string Roll(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon)
        {
            var roll = Rulebook.Trigger(new RuleAttackRoll(attacker, target, weapon, 0));
            return "bonus " + roll.AttackBonus + ", flat-footed " + roll.IsTargetFlatFooted;
        }

        /// <summary>The same roll with and without the helmet, in one frame, so that distance and bystanders are the same.</summary>
        private Fact Adds(UnitEntityData unit, UnitEntityData foe, Fact helmet, string name, Func<ItemEntityWeapon> weapon)
        {
            var with = Rulebook.Trigger(new RuleAttackRoll(unit, foe, weapon(), 0));
            unit.Descriptor.RemoveFact(helmet);
            var without = Rulebook.Trigger(new RuleAttackRoll(unit, foe, weapon(), 0));
            Fact(name + "adds", (with.ACRule == null || without.ACRule == null ? "not rolled, " : string.Empty) + (with.AttackBonus - without.AttackBonus) + ", flat-footed " + with.IsTargetFlatFooted);
            return unit.Descriptor.AddFact(Find<BlueprintUnitFact>(HelmetFeature));
        }

        private static ItemEntityWeapon LoadedPistol()
        {
            var pistol = new ItemEntityWeapon(Find<BlueprintItemWeapon>(Pistol));
            DeedLifecycleProbe.LoadRound(pistol);
            return pistol;
        }

        private static BlueprintItemArmor Armour(ArmorProficiencyGroup group)
        {
            return ResourcesLibrary.GetBlueprints<BlueprintItemArmor>().Where(one => one != null && one.Type != null && one.Type.ProficiencyGroup == group && one.name.EndsWith("Standard", StringComparison.Ordinal))
                .OrderBy(one => one.AssetGuid, StringComparer.Ordinal).First();
        }

        private static ItemEntityWeapon Weapon(string name)
        {
            return new ItemEntityWeapon(ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(one => one != null && one.name == name).OrderBy(one => one.AssetGuid, StringComparer.Ordinal).First());
        }
    }
}
