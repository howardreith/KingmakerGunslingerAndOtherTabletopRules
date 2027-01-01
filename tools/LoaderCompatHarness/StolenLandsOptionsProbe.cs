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
                { "stalwart defender", StanceScript(unit, foe) }, { "movement", SpeedScript(unit) }, { "weapon training", TrainingScript(unit) },
                { "stag helmet", HelmetScript(unit, ally, foe) }, { "protection", ProtectionScript(actors, ally, foe) }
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

        private IEnumerator<object> StanceScript(UnitEntityData unit, UnitEntityData foe)
        {
            // R1: one shared immunity from two sources, left in both orders.
            foreach (string rage in HasProduct ? new[] { Rage, ControlledRage } : new[] { Rage })
                foreach (bool stanceLast in new[] { false, true })
                {
                    string name = (rage == ControlledRage ? "te." : string.Empty) + "fortitude." + (stanceLast ? "rageEndsFirst." : "stanceEndsFirst.");
                    Fact first = unit.Descriptor.AddFact(Find<BlueprintUnitFact>(StanceFortitude)), second = unit.Descriptor.AddFact(Find<BlueprintUnitFact>(RageFortitude));
                    yield return GameSeconds(0.2);
                    Fact(name + "powersOnly", Sick(unit));
                    Buff stance = unit.Descriptor.AddBuff(Find<BlueprintBuff>(Stance), unit, null);
                    yield return GameSeconds(0.2);
                    Fact(name + "stance", Sick(unit));
                    Buff raging = unit.Descriptor.AddBuff(Find<BlueprintBuff>(rage), unit, null);
                    yield return GameSeconds(0.2);
                    Fact(name + "both", Sick(unit));
                    (stanceLast ? raging : stance).Remove();
                    yield return GameSeconds(0.2);
                    Fact(name + "afterFirstEnd", Sick(unit));
                    yield return GameSeconds(6.5);
                    Fact(name + "nextRound", Sick(unit));
                    (stanceLast ? stance : raging).Remove();
                    yield return GameSeconds(0.2);
                    Fact(name + "afterBothEnd", Sick(unit));
                    foreach (Buff left in unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => buff.Blueprint.AssetGuid == FortitudeBuff || buff.Blueprint.AssetGuid == "4b1f3dd0f61946249a654941fc417a89").ToArray()) left.Remove();
                    unit.Descriptor.RemoveFact(first);
                    unit.Descriptor.RemoveFact(second);
                }

            Fact reduction = unit.Descriptor.AddFact(Find<BlueprintUnitFact>(IncreasedReduction));
            Fact("reduction.noStance", Reduced(unit, foe));
            Buff again = unit.Descriptor.AddBuff(Find<BlueprintBuff>(Stance), unit, null);
            yield return GameSeconds(0.2);
            Fact("reduction.stance", Reduced(unit, foe));
            again.Remove();
            yield return GameSeconds(0.2);
            Fact("reduction.stanceEnded", Reduced(unit, foe));
            unit.Descriptor.RemoveFact(reduction);
        }

        private IEnumerator<object> SpeedScript(UnitEntityData unit)
        {
            // R9: movement in each armour, with the powers gained before and after it is put on. The fixture's own unit has no race.
            BlueprintRace race = unit.Descriptor.Progression.Race ?? Find<BlueprintRace>("0a5d473ead98b0646b94495af250fdc4");
            foreach (BlueprintRace worn in HasProduct ? new[] { race, Find<BlueprintRace>(Oread) } : new[] { race })
            {
                string name = worn.AssetGuid == Oread ? "te.speed.oread." : "speed.";
                unit.Descriptor.Progression.SetRace(worn);
                Fact(name + "noArmour", unit.Stats.Speed.ModifiedValue);
                foreach (ArmorProficiencyGroup group in new[] { ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy })
                    foreach (bool powersFirst in new[] { false, true })
                    {
                        string row = name + group + (powersFirst ? ".powersFirst." : ".armourFirst.");
                        var suit = new ItemEntityArmor(Armour(group));
                        Fact swift = null, swifter = null;
                        if (powersFirst) { swift = unit.Descriptor.AddFact(Find<BlueprintUnitFact>("f95f4f3a10917114c82bcbebc4d0fd36")); swifter = unit.Descriptor.AddFact(Find<BlueprintUnitFact>("0db9a2b013e8fc6409611c2a16ae56bc")); }
                        unit.Body.Armor.InsertItem(suit);
                        yield return GameSeconds(0.2);
                        Fact(row + "worn", unit.Stats.Speed.ModifiedValue);
                        if (!powersFirst)
                        {
                            swift = unit.Descriptor.AddFact(Find<BlueprintUnitFact>("f95f4f3a10917114c82bcbebc4d0fd36"));
                            Fact(row + "swiftness", unit.Stats.Speed.ModifiedValue);
                            swifter = unit.Descriptor.AddFact(Find<BlueprintUnitFact>("0db9a2b013e8fc6409611c2a16ae56bc"));
                            Fact(row + "improved", unit.Stats.Speed.ModifiedValue);
                        }
                        unit.Body.Armor.RemoveItem();
                        yield return GameSeconds(0.2);
                        Fact(row + "takenOff", unit.Stats.Speed.ModifiedValue);
                        unit.Descriptor.RemoveFact(swifter);
                        unit.Descriptor.RemoveFact(swift);
                        Fact(row + "powersGone", unit.Stats.Speed.ModifiedValue);
                    }
            }
            unit.Descriptor.Progression.SetRace(race);
        }

        private IEnumerator<object> TrainingScript(UnitEntityData unit)
        {
            // R5: a typed bonus from the bracers beside a stronger one, and nothing left on the statistic.
            ModifiableValue attack = unit.Stats.AdditionalAttackBonus;
            int before = attack.Modifiers.Count();
            var weapons = new Dictionary<string, ItemEntityWeapon> { { "bow", Weapon("StandardLongbow") }, { "crossbow", Weapon("StandardHeavyCrossbow") } };
            if (HasProduct)
            {
                weapons["te.pistol"] = new ItemEntityWeapon(Find<BlueprintItemWeapon>(Pistol));
                weapons["te.nodachi"] = new ItemEntityWeapon(Find<BlueprintItemWeapon>(Nodachi));
            }
            foreach (string stage in new[] { "bare", "bracers", "bracersAndStronger" })
            {
                if (stage == "bracers") unit.Body.Wrist.InsertItem(Find<BlueprintItem>("0e7a0b96f67660c4ca74786c187a02d2").CreateEntity());
                ModifiableValue.Modifier stronger = stage == "bracersAndStronger" ? attack.AddModifier(5, (Kingmaker.Blueprints.GameLogicComponent)null, ModifierDescriptor.Competence) : null;
                foreach (var weapon in weapons)
                    Fact((weapon.Key.StartsWith("te.", StringComparison.Ordinal) ? weapon.Key.Replace("te.", "te.training.") : "training." + weapon.Key) + "." + stage,
                        string.Join(",", Enumerable.Range(0, 3).Select(one => Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(unit, weapon.Value, 0)).Result.ToString()).ToArray()));
                stronger?.Remove();
            }
            unit.Body.Wrist.RemoveItem();
            Fact("training.leftBehind", attack.Modifiers.Count() - before);
            yield break;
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
                BlueprintBuff feint = Find<BlueprintBuff>(FeintTarget);
                Fact("te.helmet.beforeFeint", Roll(unit, foe, sword));
                foe.Descriptor.AddBuff(feint, unit, TimeSpan.FromSeconds(12));
                for (int ask = 0; ask < 3; ask++) Rulebook.Trigger(new RuleCheckTargetFlatFooted(unit, foe));
                Fact("te.helmet.feintedSword", Roll(unit, foe, sword));
                helmet = Adds(unit, foe, helmet, "te.helmet.feintedSword.", () => sword);
                helmet = Adds(unit, foe, helmet, "te.helmet.feintedPistol.", LoadedPistol);
                Fact("te.helmet.feintedOther", Roll(ally, foe, sword));
                Fact("te.helmet.feintsLeftAfterRolls", foe.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(buff => ReferenceEquals(buff.Blueprint, feint)));
                Fact("te.helmet.feintedAttack", Rulebook.Trigger(new RuleAttackWithWeapon(unit, foe, sword, 0)).AttackRoll.AttackBonus.ToString());
                Fact("te.helmet.feintsLeftAfterAttack", foe.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(buff => ReferenceEquals(buff.Blueprint, feint)));
                Fact("te.helmet.afterFeint", Roll(unit, foe, sword));
                Expect((int)facts["te.helmet.feintsLeftAfterRolls"] == 1, new JObject { ["as"] = "helmet", ["pair"] = "feint" }, "an attack roll alone used the feint up");
            }
            Fact("helmet.leftBehind", attack.Modifiers.Count() - before);
            unit.Descriptor.RemoveFact(helmet);
            if (grit != null) unit.Descriptor.RemoveFact(grit);
        }

        private IEnumerator<object> ProtectionScript(List<Actor> actors, UnitEntityData ally, UnitEntityData foe)
        {
            // R4: kingdom protection against compulsions, asked for by a friend and by an enemy.
            foreach (Actor caster in HasProduct ? new[] { actors[0], actors[2] } : new[] { actors[0] })
                foreach (UnitEntityData target in new[] { ally, foe })
                {
                    string name = (caster.Own ? "te.protection.lillend." : "protection.wizard.") + (target == ally ? "friend." : "enemy.");
                    Buff protection = target.Descriptor.AddBuff(Find<BlueprintBuff>(ArcaneProtection), target, null);
                    var resistance = target.Descriptor.Get<UnitPartSpellResistance>();
                    Fact(name + "immune", resistance != null && resistance.IsImmune(caster.Spell.CreateExecutionContext(new TargetWrapper(target))));
                    BlueprintBuff daze = caster.Own ? ownEffect : nativeEffect;
                    Buff applied = target.Descriptor.AddBuff(daze, caster.Unit, TimeSpan.FromSeconds(6));
                    Fact(name + "effect", applied != null && On(target, daze) != null);
                    foreach (Buff one in target.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(buff => ReferenceEquals(buff.Blueprint, daze) || ReferenceEquals(buff.Blueprint, ownMarker)).ToArray()) one.Remove();
                    protection?.Remove();
                }
            yield break;
        }

        private static string Sick(UnitEntityData unit)
        {
            return "sickened " + unit.Descriptor.State.HasConditionImmunity(UnitCondition.Sickened) + ", nauseated " + unit.Descriptor.State.HasConditionImmunity(UnitCondition.Nauseated) + ", buffs " +
                unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(buff => buff.Blueprint.AssetGuid == FortitudeBuff);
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

        // ---- R2: Animate Dead cast on a turn, now that it is a summoning spell ----

        private IEnumerator<object> AnimateScript()
        {
            Record["facts"] = facts;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData wizard = Game.Instance.EntityCreator.SpawnUnit(BlueprintRoot.Instance.DefaultPlayerCharacter, main.Position + new Vector3(-2f, 0f, -2f), Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            spawned.Add(wizard);
            wizard.Descriptor.State.Immortality.Retain();
            if (!wizard.Descriptor.IsTurnedOn) wizard.Descriptor.TurnOn();
            wizard.Descriptor.Stats.Intelligence.BaseValue = 20;
            var wizardClass = Find<BlueprintCharacterClass>(WizardGuid);
            Level(wizard, wizardClass, 7);
            List<UnitEntityData> foes = Targets(1, 4, true, out Func<bool> ready);
            yield return Until("the units", () => ready() && wizard.IsInState && wizard.View != null, 30);
            wizard.IsBrainActive = false;
            var spell = Find<BlueprintAbility>(AnimateDead);
            Spellbook book = wizard.Descriptor.DemandSpellbook(wizardClass);
            int raised = 0;
            while (book.CasterLevel < 7 && raised++ < 7) book.AddCasterLevel();
            if (!book.IsKnown(spell)) book.AddKnown(4, spell, true);
            book.Rest();
            book.Memorize(new AbilityData(spell, book));
            book.Rest();
            SpellSlot slot = book.GetMemorizedSpells(4).FirstOrDefault(one => one.Spell != null && ReferenceEquals(one.Spell.Blueprint, spell) && one.Available);
            if (slot == null) throw new InvalidOperationException("the wizard has no prepared Animate Dead");
            Fact("descriptor.summoning", (spell.SpellDescriptor & SpellDescriptor.Summoning) != 0);
            Fact("school", spell.School.ToString());
            Fact("fullRound", slot.Spell.RequireFullRoundAction);
            Fact("action", slot.Spell.ActionType.ToString());
            Fact("materialComponent", spell.MaterialComponent?.Item == null ? "none" : spell.MaterialComponent.Item.name);

            var mode = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
            turnBasedBefore = mode.CurrentValue;
            mode.CurrentValue = true;
            foreach (UnitEntityData unit in new[] { wizard, foes[0] })
            {
                unit.CombatState.JoinCombat();
                UnitEntityData other = unit == wizard ? foes[0] : wizard;
                if (!unit.Memory.Contains(other)) unit.Memory.Add(other);
            }
            CombatController controller = Game.Instance.TurnBasedCombatController;
            yield return Until("turn-based combat", () => CombatController.IsInTurnBasedCombat() && controller.CurrentTurn != null, 30);
            var turns = new JArray();
            Record["turns"] = turns;
            TurnController seen = null;
            UnitUseAbility command = null;
            int castRound = -1;
            double castAt = 0;
            Func<List<UnitEntityData>> raisedUnits = () => Game.Instance.State.Units.All.Where(one => one.Get<UnitPartSummonedMonster>() != null && one.Get<UnitPartSummonedMonster>().Summoner == wizard).ToList();
            double deadline = Time.realtimeSinceStartup + 300;
            while (Time.realtimeSinceStartup < deadline && (castRound < 0 || controller.RoundNumber <= castRound + 2))
            {
                TurnController turn = controller.CurrentTurn;
                if (turn != null && !ReferenceEquals(turn, seen))
                {
                    seen = turn;
                    turns.Add(new JObject { ["round"] = controller.RoundNumber, ["unit"] = turn.Unit == wizard ? "wizard" : turn.Unit == foes[0] ? "foe" : raisedUnits().Contains(turn.Unit) ? "raised " + turn.Unit.UniqueId : "other " + turn.Unit.Blueprint.name });
                    if (turn.Unit == wizard && command == null)
                    {
                        yield return Until("the wizard's turn", () => turn.Status == TurnController.TurnStatus.Acting || turn.Status == TurnController.TurnStatus.Preparing, 20);
                        castRound = controller.RoundNumber;
                        castAt = Now();
                        TargetWrapper place = spell.CanTargetPoint ? new TargetWrapper(wizard.Position + new Vector3(0f, 0f, 1.5f)) : new TargetWrapper(wizard);
                        command = new UnitUseAbility(slot.Spell, place);
                        wizard.Commands.Run(command);
                        yield return Until("the spell", () => Done(command), 30);
                        Fact("cast", command.Result.ToString());
                        double until = Time.realtimeSinceStartup + 4;
                        yield return Until("the raised creatures", () => Time.realtimeSinceStartup >= until, 10);
                        foreach (UnitEntityData one in raisedUnits()) { one.IsBrainActive = false; spawned.Add(one); }
                    }
                }
                yield return Until("the next turn", () => TurnEnds(seen), 40);
            }
            List<UnitEntityData> units = raisedUnits();
            Record["raised"] = units.Count;
            Fact("raisedSome", units.Count > 0);
            for (int offset = 0; offset <= 2; offset++)
                Fact("turnsEach.round+" + offset, string.Join(",", units.Select(one => turns.Count(turn => (int)turn["round"] == castRound + offset && (string)turn["unit"] == "raised " + one.UniqueId)).Distinct().OrderBy(count => count).Select(count => count.ToString()).ToArray()));
            BlueprintBuff life = BlueprintRoot.Instance.SystemMechanics.SummonedUnitBuff;
            Fact("lifetimeRounds", string.Join(",", units.Select(one => Math.Round((On(one, life).EndTime.TotalSeconds - castAt) / 6).ToString()).Distinct().ToArray()));
            Fact("wizardTired", wizard.Descriptor.State.HasCondition(UnitCondition.Fatigued) || wizard.Descriptor.State.HasCondition(UnitCondition.Exhausted));
            Expect(units.Count > 0 && units.All(one => Enumerable.Range(0, 3).All(offset => turns.Count(turn => (int)turn["round"] == castRound + offset && (string)turn["unit"] == "raised " + one.UniqueId) <= 1)),
                new JObject { ["as"] = "turn-based", ["pair"] = "Animate Dead" }, "a skeleton is missing or took two turns in one round");
        }
    }
}
