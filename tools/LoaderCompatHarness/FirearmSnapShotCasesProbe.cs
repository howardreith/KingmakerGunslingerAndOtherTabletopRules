using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.View;
using Kingmaker.Visual.FogOfWar;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>Snap Shot reactions that must stay with their trigger, firearm, hand and foe, and what each reload may cost.</summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly SnapCase[] BoundSnapCases =
        {
            // Asked for directly or by force, without a foe in reach and sight: refused before anything is counted.
            new SnapCase { Group = "bound", Name = "direct-in-reach", By = "direct", Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "direct-out-of-reach", By = "direct", Meters = 6 },
            new SnapCase { Group = "bound", Name = "forced-then-gone", By = "forced-moved" },
            new SnapCase { Group = "bound", Name = "behind-a-wall", By = "wall", Meters = 2.6, Improved = true, NoThreat = true },
            // Engaged in the open, then only the view is lost: the game ends the engagement as if the foe had left. A foe that does
            // leave is the control, and the bow shows what the game and the provider do with their own weapons.
            new SnapCase { Group = "bound", Name = "sight-lost", By = "sight-lost", Meters = 1.3 },
            new SnapCase { Group = "bound", Name = "sight-lost-bow", Held = "Longbow", Focus = "Longbow", By = "sight-lost", Meters = 1.3, Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "walks-away", By = "leave", Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "walks-away-bow", Held = "Longbow", Focus = "Longbow", By = "leave", Shots = 1, Spent = 1 },
            // Without the class's grit nobody in the party may fire; Focus and Snap Shot stay. With grit an empty pool is no obstacle.
            new SnapCase { Group = "bound", Name = "authority-lost-before", By = "direct", Stage = "before", Meddle = "authority" },
            new SnapCase { Group = "bound", Name = "authority-lost-ordered", By = "direct", Stage = "ordered", Meddle = "authority", Spent = 1 },
            new SnapCase { Group = "bound", Name = "no-grit-left", By = "direct", NoGrit = true, Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "feat-lost-before", By = "direct", Stage = "before", Meddle = "feat" },
            // Changed after the reaction was given and before its first moment.
            new SnapCase { Group = "bound", Name = "ordered-swap", By = "direct", Stage = "ordered", Meddle = "swap", Spent = 1 },
            new SnapCase { Group = "bound", Name = "ordered-foe-gone", By = "direct", Stage = "ordered", Meddle = "foe", Spent = 1 },
            // The game holds a stunned character's unstarted reaction until it can act again, whatever weapon it holds. The bow shows it.
            new SnapCase { Group = "bound", Name = "ordered-stunned", By = "direct", Stage = "ordered", Meddle = "stun", Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "ordered-stunned-bow", Held = "Longbow", Focus = "Longbow", By = "direct", Stage = "ordered", Meddle = "stun", Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "ordered-feat-lost", By = "direct", Stage = "ordered", Meddle = "feat", Spent = 1 },
            // Changed while the foe answers the reload.
            new SnapCase { Group = "bound", Name = "answer-swap", By = "direct", Stage = "answer", Meddle = "swap", Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "bound", Name = "answer-hand-filled", By = "direct", Stage = "answer", Meddle = "hand", Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "bound", Name = "answer-other-cartridges", By = "direct", Stage = "answer", Meddle = "supply", Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "bound", Name = "answer-automatic-off", By = "direct", Stage = "answer", Meddle = "automatic", Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "bound", Name = "answer-stunned", By = "direct", Stage = "answer", Meddle = "stun", Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "bound", Name = "answer-foe-gone", By = "direct", Stage = "answer", Meddle = "foe", Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1 },
            new SnapCase { Group = "bound", Name = "loaded-foe-gone", By = "direct", Stage = "loaded", Meddle = "foe", Loaded = false, Auto = true, Paper = true, Rapid = true, Reloads = 1, Spent = 1, Answers = 1 },
            // Changed after the round went in: it stays in the firearm it was paid for.
            new SnapCase { Group = "bound", Name = "loaded-swap", By = "direct", Stage = "loaded", Meddle = "swap", Loaded = false, Auto = true, Paper = true, Rapid = true, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "bound", Name = "loaded-stunned", By = "direct", Stage = "loaded", Meddle = "stun", Loaded = false, Auto = true, Paper = true, Rapid = true, Reloads = 1, Spent = 1, Answers = 1 },
            // The free reloads a full attack has: two pistols, and Lightning Reload once a round.
            new SnapCase { Group = "bound", Name = "pair-loaded", Off = "Pistol", Shots = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "pair-hand-blocked", Off = "Pistol", Loaded = false, Auto = true, Paper = true, Rapid = true, NoThreat = true },
            new SnapCase { Group = "bound", Name = "pair-holster-and-draw", Off = "Pistol", Twirl = true, Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 2 },
            new SnapCase { Group = "bound", Name = "lightning-free", Lightning = true, Loaded = false, Auto = true, Rapid = true, Shots = 1, Loose = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "lightning-once-a-round", Lightning = true, Loaded = false, Auto = true, Rapid = true, Reflexes = true, Twice = true, Shots = 1, Loose = 1, Spent = 1 },
            new SnapCase { Group = "bound", Name = "lightning-swift-only", Lightning = true, Loaded = false, Auto = true, NoThreat = true },
            new SnapCase { Group = "bound", Name = "lightning-automatic-off", Lightning = true, Loaded = false, Rapid = true, NoThreat = true },
            // The shot itself.
            new SnapCase { Group = "bound", Name = "miss", Miss = true, Shots = 1, Spent = 1, After = "Normal" },
            new SnapCase { Group = "bound", Name = "misfire", Natural = 1, Shots = 1, Spent = 1, After = "Broken" },
            new SnapCase { Group = "bound", Name = "broken-loaded", State = "broken", Shots = 1, Spent = 1, After = "Broken" },
            new SnapCase { Group = "bound", Name = "dragons-breath", Held = "Blunderbuss", Focus = "Blunderbuss", State = "dragon", NoThreat = true },
            // Last, because the foe dies.
            new SnapCase { Group = "bound", Name = "ordered-foe-dead", By = "direct", Stage = "ordered", Meddle = "death", Spent = 1 },
            // Paper cartridges changed for flares, both in stock and each a free reload by itself: no step that a foe may answer is begun
            // with other cartridges than those chosen when it provoked. What is already under way, or loaded, goes on.
            new SnapCase { Group = "supply", Name = "flare-ordered", By = "direct", Stage = "ordered", Meddle = "flare", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1 },
            new SnapCase { Group = "supply", Name = "flare-pair-ordered", Off = "Pistol", Twirl = true, By = "direct", Stage = "ordered", Meddle = "flare", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1 },
            new SnapCase { Group = "supply", Name = "flare-pair-answer", Off = "Pistol", Twirl = true, By = "direct", Stage = "answer", Meddle = "flare", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "supply", Name = "paper-kept-pair", Off = "Pistol", Twirl = true, By = "direct", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 2 },
            new SnapCase { Group = "supply", Name = "paper-kept", By = "direct", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "supply", Name = "flare-answer", By = "direct", Stage = "answer", Meddle = "flare", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Spent = 1, Answers = 1 },
            new SnapCase { Group = "supply", Name = "flare-after-reload", By = "direct", Stage = "loaded", Meddle = "flare", Flares = 20, Loaded = false, Auto = true, Paper = true, Rapid = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "supply", Name = "flare-already-loaded", By = "direct", Stage = "ordered", Meddle = "flare", Flares = 20, Auto = true, Paper = true, Rapid = true, Shots = 1, Spent = 1 },
            new SnapCase { Group = "supply", Name = "flare-lightning-ordered", Lightning = true, By = "direct", Stage = "ordered", Meddle = "flare", Flares = 20, Loaded = false, Auto = true, Rapid = true, Spent = 1 },
            // A Gun Chemist's reload buys what the player selected, once, and an infused shot is still one a round.
            new SnapCase { Group = "infused", Name = "flare-ordered-infuse", By = "direct", Stage = "ordered", Meddle = "flare", Flares = 20, Infuse = true, Loaded = false, Auto = true, Paper = true, Spent = 1 },
            new SnapCase { Group = "infused", Name = "infuse-reloads", Infuse = true, Loaded = false, Auto = true, Paper = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1, Uses = 1, Discharges = 1 },
            new SnapCase { Group = "infused", Name = "not-selected", Loaded = false, Auto = true, Paper = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "infused", Name = "infuse-every-reload", InfuseFullAttack = true, Loaded = false, Auto = true, Paper = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1, Uses = 1, Discharges = 1 },
            new SnapCase { Group = "infused", Name = "already-bought", Infuse = true, Bought = true, Loaded = false, Auto = true, Paper = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "infused", Name = "infused-shot-already-fired", Infuse = true, UsedRound = true, Loaded = false, Auto = true, Paper = true, NoThreat = true },
            new SnapCase { Group = "infused", Name = "fired-and-not-selected", UsedRound = true, Loaded = false, Auto = true, Paper = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "infused", Name = "no-uses-left", Infuse = true, Pool = 0, Loaded = false, Auto = true, Paper = true, Shots = 1, Reloads = 1, Spent = 1, Answers = 1 },
            new SnapCase { Group = "infused", Name = "infused-round-loaded", Live = true, Paper = true, Shots = 1, Spent = 1, Discharges = 1 },
            new SnapCase { Group = "infused", Name = "infused-round-withheld", Live = true, UsedRound = true, Paper = true, NoThreat = true },
            new SnapCase { Group = "infused", Name = "reload-interrupted", By = "direct", Stage = "answer", Meddle = "hand", Infuse = true, Loaded = false, Auto = true, Paper = true, Spent = 1, Answers = 1 }
        };

        /// <summary>Every weapon attack between the two, with the exact item and the completed roll.</summary>
        private sealed class ReactionLedger : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            internal UnitEntityData Reactor, Foe;
            internal readonly List<RuleAttackWithWeapon> All = new List<RuleAttackWithWeapon>();
            internal JArray Rows = new JArray();
            /// <summary>In a one-sided case only the reactor's attacks are shots; the foe's are its answers.</summary>
            internal List<RuleAttackWithWeapon> Shots = new List<RuleAttackWithWeapon>();
            internal bool Both;
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                bool own = ReferenceEquals(evt.Initiator, Reactor);
                if (!own && !ReferenceEquals(evt.Initiator, Foe)) return;
                Rows.Add(new JObject { ["by"] = own ? "reactor" : "foe", ["weapon"] = evt.Weapon.Blueprint.name,
                    ["item"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(evt.Weapon), ["roll"] = evt.AttackRoll == null ? null : (JToken)(int)evt.AttackRoll.Roll,
                    ["result"] = evt.AttackRoll?.Result.ToString(), ["opportunity"] = evt.IsAttackOfOpportunity, ["seconds"] = Math.Round(Now(), 2) });
                if (own || Both) Shots.Add(evt);
            }
        }

        private void Meddle(SnapCase test, UnitEntityData shooter, UnitEntityData foe, out ItemEntityWeapon replacement)
        {
            replacement = null;
            ItemSlot.IgnoreLock.Retain();
            try
            {
                switch (test.Meddle)
                {
                    case "swap":
                        // The very same kind of pistol, loaded: only the exact item tells them apart.
                        shooter.Body.PrimaryHand.RemoveItem(false);
                        replacement = new ItemEntityWeapon(Firearm("Pistol"));
                        shooter.Body.PrimaryHand.InsertItem(replacement);
                        SetRounds(replacement, true);
                        break;
                    case "hand":
                        shooter.Body.SecondaryHand.InsertItem(new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>(NativeShortswordItem)));
                        break;
                    case "supply": PaperMode(shooter, false); break;
                    case "flare": FlareMode(shooter, true); break;
                    case "automatic": shooter.AutoUseAbility = null; break;
                    case "stun": shooter.Descriptor.State.AddCondition(UnitCondition.CantAct); break;
                    case "foe": foe.IsInGame = false; break;
                    case "authority":
                        foreach (BlueprintUnitFact grit in ClassGrit()) if (shooter.Descriptor.HasFact(grit)) { shooter.Descriptor.RemoveFact(grit); takenGrit.Add(grit); }
                        if (takenGrit.Count == 0) throw new InvalidOperationException("the shooter had no class grit");
                        break;
                    case "death":
                        foe.Descriptor.State.Immortality.Release();
                        foe.Descriptor.State.MarkedForDeath = true;
                        // The game carries the mark out a moment later; the foe is to be dead now.
                        foe.Descriptor.State.LifeState = UnitLifeState.Dead;
                        break;
                    case "feat":
                        foreach (Feature feature in shooter.Descriptor.Progression.Features.Enumerable
                            .Where(value => ReferenceEquals(value.Blueprint, WildFeat("snap_shot"))).ToArray()) shooter.Descriptor.RemoveFact(feature);
                        break;
                    default: throw new InvalidOperationException("unknown change " + test.Meddle);
                }
            }
            finally { ItemSlot.IgnoreLock.Release(); }
        }

        private BlueprintItem FlareItem => (BlueprintItem)Member(Cartridges(), "Flare");

        private void FlareMode(UnitEntityData actor, bool on)
        {
            var blueprint = (BlueprintActivatableAbility)Member(Cartridges(), "UseFlare");
            var toggle = (ActivatableAbility)(actor.Descriptor.ActivatableAbilities.RawFacts.FirstOrDefault(value => value.Blueprint == blueprint) ?? actor.Descriptor.AddFact(blueprint));
            toggle.IsOn = on;
        }

        private static void Stock(BlueprintItem item, int count)
        {
            var inventory = Game.Instance.Player.Inventory;
            int now = inventory.Count(item);
            if (now > count) inventory.Remove(item, now - count);
            else if (now < count) inventory.Add(item, count - now);
        }

        /// <summary>The cartridge choice, and the free reload the mod finds with it at this moment.</summary>
        private JObject ReloadChoice(UnitEntityData shooter, ItemEntityWeapon weapon)
        {
            object found = Product("KingmakerGunslinger.Compatibility.CotwFirearmSnapShot").GetMethod("FindReload", Any).Invoke(null, new object[] { shooter, weapon });
            return new JObject
            {
                ["chosen"] = Product("KingmakerGunslinger.GunChemist.AlchemicalCartridgeRuntime").GetMethod("SelectedSupply", Any).Invoke(null, new object[] { shooter.Descriptor }).ToString(),
                ["free"] = found != null, ["lightning"] = found == null ? null : (JToken)(bool)Member(found, "Lightning"), ["holsters"] = found == null ? null : (JToken)(bool)Member(found, "NeedsHolster")
            };
        }

        private readonly List<BlueprintUnitFact> takenGrit = new List<BlueprintUnitFact>();

        private static BlueprintUnitFact[] ClassGrit() => (BlueprintUnitFact[])Product("KingmakerGunslinger.Grit.GritOwnership").GetMethod("ClassGritFacts", Any).Invoke(null, new[] { ProductStatic(Bootstrap, "GunslingerClass") });

        private void Unmeddle(SnapCase test, UnitEntityData shooter, UnitEntityData foe)
        {
            if (test.Meddle == "stun" && test.Stage != "ordered") shooter.Descriptor.State.RemoveCondition(UnitCondition.CantAct);
            if (test.Meddle == "foe") foe.IsInGame = true;
            if (test.Meddle == "authority")
            {
                Judge(shooter.Descriptor.Progression.Features.Enumerable.Any(value => ReferenceEquals(value.Blueprint, WildFeat("snap_shot"))) &&
                    shooter.Descriptor.Progression.Features.Enumerable.Any(value => ReferenceEquals(value.Blueprint, ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>(WeaponFocusParametrized))),
                    test.Name + ": Snap Shot or the Weapon Focus was lost as well");
                foreach (BlueprintUnitFact grit in takenGrit) shooter.Descriptor.AddFact(grit);
                takenGrit.Clear();
            }
            if (test.Meddle == "feat") shooter.Descriptor.AddFact(WildFeat("snap_shot"));
        }

        /// <summary>Two walkable points a few feet apart that cannot see each other.</summary>
        /// <summary>A wall between two units, put into the game's own sight test; the fixture has none between two near points.</summary>
        private static class SightWall
        {
            private const string HarmonyId = "KmgLoaderCompatHarness.follow-up-sight-wall";
            internal static Vector3? From, To;

            private static MethodInfo Target() => typeof(LineOfSightGeometry).GetMethod("HasObstacle", new[] { typeof(Vector3), typeof(Vector3), typeof(int) });
            internal static void Install() => Harmony12.HarmonyInstance.Create(HarmonyId).Patch(Target(), null, new Harmony12.HarmonyMethod(typeof(SightWall).GetMethod("After", Any)), null);
            internal static void Remove()
            {
                From = To = null;
                Harmony12.HarmonyInstance.Create(HarmonyId).Unpatch(Target(), Harmony12.HarmonyPatchType.Postfix, HarmonyId);
            }

            /// <summary>The game keeps what a standing unit saw until something moves; a new wall makes it look again.</summary>
            internal static void Look(UnitEntityData unit) => typeof(Kingmaker.UnitLogic.UnitSightCache).GetMethod("Clear", Any).Invoke(Member(unit, "SightCache"), null);

            private static void After(Vector3 from, Vector3 to, ref bool __result)
            {
                if (From == null || To == null) return;
                Func<Vector3, Vector3, bool> near = (a, b) => new Vector2(a.x - b.x, a.z - b.z).magnitude < 0.8f;
                if (near(from, From.Value) && near(to, To.Value) || near(from, To.Value) && near(to, From.Value)) __result = true;
            }
        }

        /// <summary>Something that happens at once after the reaction's reload, before the same moment goes on to the shot.</summary>
        private static class AfterReactionReload
        {
            private const string HarmonyId = "KmgLoaderCompatHarness.follow-up-reaction-reload";
            internal static Action Then;

            private static MethodInfo Target() => Product("KingmakerGunslinger.Compatibility.CotwFirearmSnapShot").GetMethod("Load", Any);
            internal static void Install() => Harmony12.HarmonyInstance.Create(HarmonyId).Patch(Target(), null, new Harmony12.HarmonyMethod(typeof(AfterReactionReload).GetMethod("After", Any)), null);
            internal static void Remove()
            {
                Then = null;
                Harmony12.HarmonyInstance.Create(HarmonyId).Unpatch(Target(), Harmony12.HarmonyPatchType.Postfix, HarmonyId);
            }

            private static void After()
            {
                Action then = Then;
                Then = null;
                if (then != null) then();
            }
        }

        /// <summary>Each feat's complete requirements for a pistol user: met together, and refused without any one of them.</summary>
        private void SnapPrerequisites(UnitEntityData shooter, JObject gates)
        {
            var needed = new Dictionary<string, BlueprintFeature>
            {
                ["pointBlankShot"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("0da0c194d6e1d43419eb8d990b28e0ab"),
                ["rapidShot"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("9c928dc570bb9e54a9649b3ebfe47a41")
            };
            int attack = shooter.Stats.BaseAttackBonus.BaseValue, dexterity = shooter.Stats.Dexterity.BaseValue;
            foreach (string feat in HasCallOfTheWild ? new[] { "snap_shot", "improved_snap_shot" } : new[] { "snap_shot" })
            {
                bool improved = feat == "improved_snap_shot";
                var row = new JObject();
                gates[feat + "-complete"] = row;
                foreach (string missing in new[] { "nothing", "pointBlankShot", "rapidShot", "weaponFocus", "attackBonus", "dexterity" }.Concat(improved ? new[] { "snapShot" } : new string[0]))
                {
                    var given = new List<Fact>();
                    foreach (var pair in needed) if (pair.Key != missing) given.Add(shooter.Descriptor.AddFact(pair.Value));
                    if (missing != "weaponFocus") given.Add(Give(shooter, WeaponFocusParametrized, "Pistol"));
                    shooter.Stats.BaseAttackBonus.BaseValue = missing == "attackBonus" ? improved ? 8 : 5 : 9;
                    shooter.Stats.Dexterity.BaseValue = missing == "dexterity" ? improved ? 14 : 12 : 18;
                    Fact snap = null;
                    // A feat that is already owned is never offered again, so Snap Shot itself is asked for without it.
                    if (missing == "snapShot" || !improved)
                    {
                        snap = shooter.Descriptor.Progression.Features.Enumerable.First(value => ReferenceEquals(value.Blueprint, WildFeat("snap_shot")));
                        shooter.Descriptor.RemoveFact(snap);
                    }
                    row["without-" + missing] = WildFeat(feat).MeetsPrerequisites(null, shooter.Descriptor, null);
                    Judge((bool)row["without-" + missing] == (missing == "nothing"), feat + " without " + missing + ": " + row["without-" + missing]);
                    foreach (Fact fact in given) if (fact != null) shooter.Descriptor.RemoveFact(fact);
                    if (snap != null) shooter.Descriptor.AddFact(WildFeat("snap_shot"));
                }
            }
            shooter.Stats.BaseAttackBonus.BaseValue = attack;
            shooter.Stats.Dexterity.BaseValue = dexterity;
        }

        private static long LiveDischarges() => Convert.ToInt64(ProductStatic(GunChemistRuntimeType, "LiveDischarges"));

        private static bool Bought(UnitEntityData unit) =>
            (bool)Product(GunChemistRuntimeType).GetMethod("Purchased", Any).Invoke(null, new object[] { unit.Descriptor });

        private IEnumerable<object> PrepareInfusion(SnapCase test, UnitEntityData chemist, ItemEntityWeapon pistol, AmmunitionScope ammunition, JObject row)
        {
            // An earlier case's purchase and infused shot belong to an earlier round.
            yield return Until("a new round", () => !UsedAllowance(chemist) && !Bought(chemist), 30);
            var set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var pool = (BlueprintAbilityResource)Member(set, "Resource");
            var next = Toggle(chemist);
            var full = FullAttackArm(chemist);
            chemist.Descriptor.Resources.Restore(pool);
            full.IsOn = false;
            next.IsOn = false;
            if (test.Bought || test.Live)
            {
                next.IsOn = true;
                SetState(pistol, EmptyNormal());
                row["preload"] = ProductReload(chemist, ammunition.Powder, ammunition.Ball);
                next.IsOn = false;
                if (test.Bought) SetState(pistol, EmptyNormal());
            }
            if (test.UsedRound) Product(GunChemistRuntimeType).GetMethod("UseAllowance", Any).Invoke(null, new object[] { chemist });
            if (test.Pool >= 0) chemist.Descriptor.Resources.Spend(pool, Uses(chemist) - test.Pool);
            next.IsOn = test.Infuse;
            full.IsOn = test.InfuseFullAttack;
            ammunition.Exactly(test.Powder, test.Powder, test.PaperCount);
            row["infusionBefore"] = new JObject { ["uses"] = Uses(chemist), ["bought"] = Bought(chemist), ["fired"] = UsedAllowance(chemist), ["item"] = ItemProof(pistol) };
            Expect(Bought(chemist) == (test.Bought || test.Live) && UsedAllowance(chemist) == test.UsedRound && (test.Pool < 0 || Uses(chemist) == test.Pool),
                test.Name + ": the infusion state was not prepared");
        }

        private void JudgeInfusion(SnapCase test, UnitEntityData chemist, ItemEntityWeapon pistol, int uses, long discharges, JObject row)
        {
            var after = new JObject { ["usesSpent"] = uses - Uses(chemist), ["discharges"] = LiveDischarges() - discharges, ["bought"] = Bought(chemist), ["fired"] = UsedAllowance(chemist),
                ["item"] = ItemProof(pistol) };
            row["infusionAfter"] = after;
            bool kept = test.Live && test.Discharges == 0;
            Judge((int)after["usesSpent"] == test.Uses && (long)after["discharges"] == test.Discharges && (bool)after["bought"] == (test.Bought || test.Live || test.Uses > 0) &&
                (bool)after["fired"] == (test.UsedRound || test.Discharges > 0) && ((string)after["item"]["layerStatus"] == "Present") == kept,
                test.Name + ": infusion " + after.ToString(Newtonsoft.Json.Formatting.None));
        }
    }
}
