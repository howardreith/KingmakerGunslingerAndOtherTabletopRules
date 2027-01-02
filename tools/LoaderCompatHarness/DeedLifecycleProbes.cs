using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// What a buff blueprint finally holds once every builder and later publication step has run: its two effect links,
    /// its visibility, stacking, components and icon. A link is "absent" (null), "empty" (an object that loads nothing)
    /// or an asset id.
    /// </summary>
    internal static class BuffCensus
    {
        public static JObject Describe(BlueprintBuff blueprint)
        {
            return new JObject
            {
                ["guid"] = blueprint.AssetGuid, ["blueprint"] = blueprint.name, ["name"] = blueprint.Name,
                ["fxOnStart"] = Link(blueprint.FxOnStart), ["fxOnRemove"] = Link(blueprint.FxOnRemove),
                ["resourceAssetIds"] = blueprint.ResourceAssetIds == null ? null : (JToken)blueprint.ResourceAssetIds.Length,
                ["hiddenInUi"] = blueprint.IsHiddenInUI, ["stacking"] = blueprint.Stacking.ToString(), ["isClassFeature"] = blueprint.IsClassFeature,
                ["icon"] = blueprint.Icon == null ? null : blueprint.Icon.name,
                ["components"] = new JArray(blueprint.ComponentsArray.Select(component => (object)(component == null ? "<null>" : component.GetType().Name)).ToArray())
            };
        }

        public static string Link(Kingmaker.ResourceLinks.PrefabLink link)
        {
            if (link == null) return "absent";
            return string.IsNullOrEmpty(link.AssetId) ? "empty" : link.AssetId;
        }

        /// <summary>
        /// "required" must resolve; "optional" may be absent from this stack. With "linked", a resolved buff whose link
        /// is absent is a failure. Returns the failures.
        /// </summary>
        public static List<string> Run(IEnumerable<string> required, IEnumerable<string> optional, bool linked, JObject result)
        {
            var failures = new List<string>();
            var rows = new JArray();
            foreach (var entry in required.Select(guid => new { guid, must = true }).Concat(optional.Select(guid => new { guid, must = false })))
            {
                BlueprintBuff blueprint = ResourcesLibrary.TryGetBlueprint(entry.guid) as BlueprintBuff;
                if (blueprint == null)
                {
                    rows.Add(new JObject { ["guid"] = entry.guid, ["resolved"] = false });
                    if (entry.must) failures.Add("buff " + entry.guid + " does not resolve");
                    continue;
                }

                JObject row = Describe(blueprint);
                row["resolved"] = true;
                rows.Add(row);
                if (linked && (blueprint.FxOnStart == null || blueprint.FxOnRemove == null))
                    failures.Add(blueprint.name + " has an absent effect link (start=" + Link(blueprint.FxOnStart) + ", remove=" + Link(blueprint.FxOnRemove) + ")");
            }

            result["buffs"] = rows;
            return failures;
        }
    }

    /// <summary>
    /// Drives a deed or named-weapon effect through its real trigger in a loaded save with time running, and records the
    /// buff's whole life: the game's own "buff added" notice, the mechanical effect, consumption or cure, the end that
    /// comes by itself, and the stats afterwards. The actors are disposable units spawned beside the party and levelled
    /// through Kingmaker's level-up controller. Abilities are used with the game's own ability command; weapon attacks
    /// are the game's own RuleAttackWithWeapon with the equipped weapon. Nothing is saved.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe : ScreenProbe, IOwnedProbe
    {
        private const string Bootstrap = "KingmakerGunslinger.Bootstrap.BlueprintBootstrap";
        private const string DodgeDiagnostics = "KingmakerGunslinger.Deeds.GunslingerDodgeRuntimeDiagnostics";
        private const string DodgeGuard = "KingmakerGunslinger.Deeds.GunslingerDodgeExpirationPatch";
        private const string DodgeBonus = "KingmakerGunslinger.Deeds.GunslingerDodgeArmorClassBonus";
        private const string EasternDiagnostics = "KingmakerGunslinger.EasternWeapons.EasternNamedWeaponEffectDiagnostics";
        private const string RangeContext = "KingmakerGunslinger.Rules.EffectiveFirearmRangeRuntime";
        private const string ArmorClassLog = "KingmakerGunslinger.Rules.FirearmArmorClassCombatLog";
        private const string Misfires = "KingmakerGunslinger.Misfires.FirearmMisfireRuntime";
        private const string DeadeyeDiagnostics = "KingmakerGunslinger.Deeds.DeadeyeRuntimeDiagnostics";

        private sealed class Observer : IUnitBuffHandler, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>,
            IGlobalRulebookHandler<RuleDealStatDamage>
        {
            public readonly HashSet<string> Buffs = new HashSet<string>();
            public readonly HashSet<UnitEntityData> Units = new HashSet<UnitEntityData>();
            public readonly JArray BuffEvents = new JArray();
            public readonly JArray AttackRolls = new JArray();
            public readonly JArray Damage = new JArray();

            /// <summary>Units whose own attack rolls are recorded in full: the range and armor class each roll used.</summary>
            public readonly HashSet<UnitEntityData> Shooters = new HashSet<UnitEntityData>();
            public readonly List<KeyValuePair<RuleAttackRoll, JObject>> Shots = new List<KeyValuePair<RuleAttackRoll, JObject>>();
            public BlueprintBuff ArmedState;
            public BlueprintBuff SecondaryArmedState;
            public CombinedBuffWitness SteadyAimWitness;
            public CombinedBuffWitness DeadeyeWitness;
            /// <summary>Order of everything recorded below: rolls, damage events and the watched instance's removal.</summary>
            public int Sequence;
            /// <summary>The exact armed instance under observation, and what became of it.</summary>
            public Buff WatchedInstance;
            public int? WatchedRemovalSequence;
            public double? WatchedRemovalGameSeconds;
            public long? WatchedRemovalGameTicks;
            public int OtherInstanceRemovals;
            private bool exactWatchedInstancePresentAtStart;
            /// <summary>A native generator seed for the next roll by a shooter, set as that roll starts so nothing else draws from it first.</summary>
            public int? NextSeed;
            /// <summary>Natural rolls for the next attack rolls of a shooter, one for each, when one action makes several in one frame.</summary>
            public readonly Queue<int> Naturals = new Queue<int>();
            private bool armedAtStart;
            private bool secondaryArmedAtStart;
            private long messagesAtStart;

            private static double Now() => Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2);

            private static bool Armed(UnitEntityData unit, BlueprintBuff state)
            {
                return state != null && unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(buff => ReferenceEquals(buff.Blueprint, state));
            }

            private void Shot(RuleAttackRoll evt)
            {
                UnitEntityData target = evt.Target;
                var armorClass = target.Stats.AC;
                bool flatFooted = evt.IsTargetFlatFooted;
                int ordinary = flatFooted ? armorClass.FlatFooted : armorClass.ModifiedValue;
                int touch = flatFooted ? armorClass.FlatFootedTouch : armorClass.Touch;
                double meters = evt.Initiator.DistanceTo(target);
                long messages = Counter(ArmorClassLog, "Attempts");
                var row = new JObject
                {
                    ["initiator"] = evt.Initiator.Blueprint.name, ["target"] = target.Blueprint.name, ["weapon"] = evt.Weapon == null ? null : evt.Weapon.Blueprint.name,
                    ["weaponRangeFeet"] = evt.Weapon == null ? null : (JToken)evt.Weapon.Blueprint.Type.AttackRange.Value,
                    ["fromWeaponAttackRule"] = evt.RuleAttackWithWeapon != null,
                    ["distanceMeters"] = Math.Round(meters, 3), ["distanceFeet"] = Math.Round(meters / 0.3048, 2),
                    ["rangeGeometry"] = ShotGeometry.Measure(evt.Initiator, target, meters),
                    ["rangeBonusFeet"] = Convert.ToInt32(Product(RangeContext).GetMethod("GetBonusFeet", Any).Invoke(null, new object[] { evt }), CultureInfo.InvariantCulture),
                    ["natural"] = (int)evt.Roll, ["attackBonus"] = evt.AttackBonus, ["attackBonusPenalty"] = evt.AttackBonusPenalty,
                    ["shootingIntoMeleePenalty"] = evt.AttackBonusRule == null ? null : (JToken)evt.AttackBonusRule.ShootIntoCombatBonus, ["result"] = evt.Result.ToString(), ["hit"] = evt.IsHit,
                    ["targetHitPointsLeft"] = target.HPLeft,
                    ["centerDistanceMetersUnrounded"] = meters,
                    ["selectedArmorClass"] = evt.TargetAC, ["targetFlatFooted"] = flatFooted, ["targetOrdinaryArmorClass"] = ordinary, ["targetTouchArmorClass"] = touch,
                    ["selected"] = evt.TargetAC == touch && touch != ordinary ? "touch" : evt.TargetAC == ordinary && touch != ordinary ? "ordinary" : "undetermined",
                    ["productArmorClassMessage"] = messages > messagesAtStart ? (string)ProductStatic(ArmorClassLog, "LastMessage") : null,
                    ["completedWithoutMisfire"] = (bool)Product(Misfires).GetMethod("WasCompletedNonMisfire", Any).Invoke(null, new object[] { evt }),
                    ["autoHit"] = evt.AutoHit, ["criticalRoll"] = evt.IsCriticalRoll, ["criticalConfirmed"] = evt.IsCriticalConfirmed,
                    ["precisionImmune"] = evt.ImmuneToSneakAttack, ["initiatorInCombat"] = evt.Initiator.IsInCombat, ["targetInCombat"] = target.IsInCombat,
                    ["armedWhenRollStarted"] = armedAtStart, ["armedWhenRollEnded"] = Armed(evt.Initiator, ArmedState), ["gameSeconds"] = Now(),
                    ["secondaryArmedWhenRollStarted"] = secondaryArmedAtStart,
                    ["secondaryArmedWhenRollEnded"] = Armed(evt.Initiator, SecondaryArmedState),
                    ["sequence"] = ++Sequence,
                    ["initiatorCharacterLevel"] = evt.Initiator.Descriptor.Progression.CharacterLevel,
                    ["targetCharacterLevel"] = target.Descriptor.Progression.CharacterLevel,
                    ["targetHelpless"] = target.Descriptor.State.IsHelpless,
                    ["exactWatchedInstanceAtRollStart"] = exactWatchedInstancePresentAtStart,
                    ["exactWatchedInstanceAtRollEnd"] = HasWatchedInstance(evt.Initiator)
                };
                SteadyAimWitness?.CaptureEnd(evt, row, "exactSteadyAim");
                DeadeyeWitness?.CaptureEnd(evt, row, "exactDeadeye");
                Shots.Add(new KeyValuePair<RuleAttackRoll, JObject>(evt, row));
            }

            private bool HasWatchedInstance(UnitEntityData unit)
            {
                return WatchedInstance != null && unit.Descriptor.Buffs.RawFacts.Any(fact => ReferenceEquals(fact, WatchedInstance));
            }

            private void Buff(string kind, Buff buff)
            {
                if (buff == null || buff.Blueprint == null || !Buffs.Contains(buff.Blueprint.AssetGuid)) return;
                BuffEvents.Add(new JObject
                {
                    ["event"] = kind, ["blueprint"] = buff.Blueprint.name, ["guid"] = buff.Blueprint.AssetGuid,
                    ["unit"] = buff.Owner == null || buff.Owner.Unit == null ? null : buff.Owner.Unit.Blueprint.name,
                    ["gameSeconds"] = Now(), ["gameTicks"] = Game.Instance.TimeController.GameTime.Ticks
                });
            }

            public void HandleBuffDidAdded(Buff buff) => Buff("added", buff);
            public void HandleBuffDidRemoved(Buff buff)
            {
                Buff("removed", buff);
                if (SteadyAimWitness != null && ReferenceEquals(buff, SteadyAimWitness.Fact)) SteadyAimWitness.MarkRemoved(++Sequence);
                if (DeadeyeWitness != null && ReferenceEquals(buff, DeadeyeWitness.Fact)) DeadeyeWitness.MarkRemoved(++Sequence);
                if (buff == null || WatchedInstance == null) return;
                if (ReferenceEquals(buff, WatchedInstance))
                {
                    WatchedRemovalSequence = ++Sequence;
                    WatchedRemovalGameSeconds = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 3);
                    WatchedRemovalGameTicks = Game.Instance.TimeController.GameTime.Ticks;
                }
                else if (ReferenceEquals(buff.Blueprint, WatchedInstance.Blueprint) && buff.Owner != null &&
                    buff.Owner.Unit != null && Shooters.Contains(buff.Owner.Unit))
                    OtherInstanceRemovals++;
            }
            public void OnEventAboutToTrigger(RuleAttackRoll evt)
            {
                if (evt.Initiator == null || !Shooters.Contains(evt.Initiator)) return;
                SteadyAimWitness?.CaptureStart(evt);
                DeadeyeWitness?.CaptureStart(evt);
                armedAtStart = Armed(evt.Initiator, ArmedState);
                secondaryArmedAtStart = Armed(evt.Initiator, SecondaryArmedState);
                messagesAtStart = Counter(ArmorClassLog, "Attempts");
                exactWatchedInstancePresentAtStart = HasWatchedInstance(evt.Initiator);
                if (Naturals.Count > 0)
                {
                    int natural = Naturals.Dequeue();
                    Product(Misfires).GetMethod("QueueForcedNaturalRoll", Any).Invoke(null, new object[] { natural });
                    NextSeed = Seed(natural);
                }
                if (!NextSeed.HasValue) return;
                UnityEngine.Random.InitState(NextSeed.Value);
                NextSeed = null;
            }

            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (evt.Initiator != null && evt.Target != null && Shooters.Contains(evt.Initiator)) Shot(evt);
                if (evt.Target == null || !Units.Contains(evt.Target)) return;
                AttackRolls.Add(new JObject
                {
                    ["initiator"] = evt.Initiator == null ? null : evt.Initiator.Blueprint.name, ["target"] = evt.Target.Blueprint.name,
                    ["targetArmorClass"] = evt.TargetAC, ["targetFlatFooted"] = evt.IsTargetFlatFooted, ["hit"] = evt.IsHit, ["gameSeconds"] = Now()
                });
            }

            public void OnEventAboutToTrigger(RuleDealDamage evt) { }

            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (evt.Target == null || !Units.Contains(evt.Target)) return;
                var row = new JObject
                {
                    ["targetId"] = evt.Target.UniqueId, ["sourceId"] = evt.Initiator?.UniqueId,
                    ["kind"] = "hitPoints", ["source"] = evt.Initiator == null ? null : evt.Initiator.Blueprint.name, ["target"] = evt.Target.Blueprint.name,
                    ["amount"] = evt.Damage, ["gameSeconds"] = Now(),
                    ["fromShooter"] = evt.Initiator != null && Shooters.Contains(evt.Initiator),
                    ["hasAttackRoll"] = evt.AttackRoll != null, ["precisionDisabled"] = evt.DisablePrecisionDamage,
                    ["applied"] = evt.Damage, ["beforeDifficulty"] = evt.DamageBeforeDifficulty, ["targetHitPointsLeft"] = evt.Target.HPLeft,
                    ["sequence"] = ++Sequence,
                    ["watchedInstanceOnUnitAtThisEvent"] = WatchedInstance != null && evt.Initiator != null &&
                        evt.Initiator.Descriptor.Buffs.RawFacts.Contains(WatchedInstance)
                };
                var values = evt.ResultDamage;
                if (values != null && values.Count > 0)
                {
                    BaseDamage source = values[0].Source;
                    string packet = source is PhysicalDamage ? "physical" : source is DirectDamage ? "direct" : "other";
                    row["packets"] = values.Count;
                    row["packetKind"] = packet;
                    row["diceRolls"] = source.Dice.Rolls;
                    row["diceSides"] = (int)source.Dice.Dice;
                    row["bonus"] = source.Bonus;
                    row["criticalModifier"] = source.CriticalModifier.HasValue ? (JToken)source.CriticalModifier.Value : JValue.CreateNull();
                    row["rolled"] = values[0].RolledValue;
                    row["final"] = values[0].FinalValue;
                    row["deedShape"] = evt.AttackRoll == null && (evt.DisablePrecisionDamage || evt.Reason != null) && values.Count == 1 &&
                        ((packet == "physical" && source.Dice.Dice == DiceType.D6) || (packet == "direct" && (source.Dice.Rolls == 0 || source.Dice.Dice == DiceType.D6)));
                }
                else row["deedShape"] = false;
                Damage.Add(row);
            }

            public void OnEventAboutToTrigger(RuleDealStatDamage evt) { }

            public void OnEventDidTrigger(RuleDealStatDamage evt)
            {
                if (evt.Target == null || !Units.Contains(evt.Target)) return;
                Damage.Add(new JObject
                {
                    ["kind"] = evt.Stat == null ? "stat" : evt.Stat.Type.ToString(), ["source"] = evt.Initiator == null ? null : evt.Initiator.Blueprint.name,
                    ["target"] = evt.Target.Blueprint.name, ["gameSeconds"] = Now()
                });
            }
        }

        private readonly string script;
        private readonly Dictionary<string, string> ids;
        private readonly List<string> findings = new List<string>();
        private readonly List<UnitEntityData> spawned = new List<UnitEntityData>();
        private readonly List<BlueprintUnit> clones = new List<BlueprintUnit>();
        private readonly Observer observer = new Observer();
        private IEnumerator<object> routine;
        private Func<bool> pending;
        private string pendingName;
        private double pendingDeadline;
        private bool subscribed;
        private int pausesLifted;
        // Set by a script that is about the pause itself. Otherwise a pause is lifted, since scripts wait for game time.
        private bool staysPaused;
        private int unitIndex;

        private readonly string evidenceDirectory;

        public DeedLifecycleProbe(string directory, string label, string script, Dictionary<string, string> ids) : base(directory, label)
        {
            evidenceDirectory = directory;
            this.script = script;
            this.ids = ids ?? new Dictionary<string, string>();
        }

        protected override string Step()
        {
            if (pending != null)
            {
                if (Game.Instance.IsPaused && !staysPaused)
                {
                    Game.Instance.IsPaused = false;
                    pausesLifted++;
                }

                bool done;
                try { done = pending(); }
                catch (Exception exception) { return Verdict(exception.ToString()); }
                if (!done && Time.realtimeSinceStartup < pendingDeadline) return null;
                if (!done) findings.Add("timed out waiting for " + pendingName);
                pending = null;
            }

            if (routine == null)
            {
                if (Game.Instance.Player.MainCharacter.Value == null) return "no main character; this probe needs a loaded save";
                Record["script"] = script;
                Record["gameMode"] = Game.Instance.CurrentMode.ToString();
                var turnBased = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode;
                Record["turnBasedSetting"] = turnBased.CurrentValue;
                // These scripts wait for real time. The machine's own setting decides otherwise. A script about turns sets it
                // again itself, and the session puts the player's settings back.
                if (script.StartsWith("gunChemist", StringComparison.Ordinal) && turnBased.CurrentValue) turnBased.CurrentValue = false;
                if ((script.StartsWith("brokenFirearm", StringComparison.Ordinal) || script.StartsWith("doubleBarrel", StringComparison.Ordinal) || script.StartsWith("fireBoth", StringComparison.Ordinal) || script == "rangeSweep" || script.StartsWith("deadeyePrices", StringComparison.Ordinal) || script.StartsWith("deadeyeSave", StringComparison.Ordinal) || script.StartsWith("signature", StringComparison.Ordinal) || script.StartsWith("sword", StringComparison.Ordinal) || script.StartsWith("grave", StringComparison.Ordinal) && script != "graveSurprise" || script.StartsWith("journey", StringComparison.Ordinal) || script.StartsWith("older", StringComparison.Ordinal) || script == "optionalLists" || script.StartsWith("doubleShop", StringComparison.Ordinal)) && turnBased.CurrentValue) turnBased.CurrentValue = false;
                finishCallOfTheWildCreation = (script.StartsWith("gunChemist", StringComparison.Ordinal) || script.StartsWith("sword", StringComparison.Ordinal) || script.StartsWith("grave", StringComparison.Ordinal) || script.StartsWith("journey", StringComparison.Ordinal) || script.StartsWith("older", StringComparison.Ordinal) || script == "optionalLists") &&
                    AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "CallOfTheWild");
                EventBus.Subscribe(observer);
                subscribed = true;
                switch (script)
                {
                    case "dodge": routine = Dodge(); break;
                    case "armed": routine = Armed(); break;
                    case "combinedFirearmDeeds": routine = CombinedFirearmDeeds(); break;
                    case "firearmProjectileOrigin": routine = FirearmProjectileOrigin(); break;
                    case "dualPistolProjectileBaseline": routine = DualPistolProjectileBaseline(); break;
                    case "dualPistolStyleSurvey": routine = DualPistolStyleSurvey(); break;
                    case "dualPistolProduction": routine = DualPistolProduction(); break;
                    case "dualPistolQuickDraw": routine = DualPistolQuickDraw(); break;
                    case "dualPistolGritFeats": routine = DualPistolGritFeats(); break;
                    case "dualPistolLevelUpRoute": routine = DualPistolLevelUpRoute(); break;
                    case "dualPistolTurnBased": routine = DualPistolTurnBased(); break;
                    case "dualPistolFootage": routine = DualPistolFootage(); break;
                    case "dualPistolOpportunity": routine = DualPistolOpportunity(); break;
                    case "dualPistolPersistSetup": routine = DualPistolPersistSetup(); break;
                    case "dualPistolPersistCheck": routine = DualPistolPersistCheck(); break;
                    case "gunChemistProofSetup": routine = GunChemistProofSetup(); break;
                    case "gunChemistProofCheck": routine = GunChemistProofCheck(); break;
                    case "gunChemistSuppliesSetup": routine = GunChemistSuppliesSetup(); break;
                    case "gunChemistSuppliesCheck": routine = GunChemistSuppliesCheck(); break;
                    case "gunChemistCartridgeResolution": routine = GunChemistCartridgeResolution(); break;
                    case "gunChemistClassFeatures": routine = GunChemistClassFeatures(); break;
                    case "gunChemistConversions": routine = GunChemistConversions(); break;
                    case "gunChemistFastOrdnance": routine = GunChemistFastOrdnance(); break;
                    case "gunChemistBarProducer24": routine=GunChemistBars24(true,false); break;
                    case "gunChemistNewBars24": routine=GunChemistBars24(false,false); break;
                    case "gunChemistPreWalletBars": routine=GunChemistBars24(false,false,true); break;
                    case "gunChemistLegacyBars24": routine=GunChemistBars24(false,true); break;
                    case "gunChemistContacts24": routine=GunChemistFastOrdnance(false,true); break;
                    // Both old fixture names now use the same in-game handlers. No desktop input is required.
                    case "gunChemistPlayerMechanics24":
                    case "gunChemistPlayerFollowUps": routine = GunChemistFastOrdnance(true); break;
                    case "gunChemistHandMechanics24":
                    case "gunChemistPaidHands": routine = GunChemistOrderControls(false); break;
                    case "gunChemistIcons": routine = GunChemistIcons(); break;
                    case "gunChemistFastOrdnanceBoundaries": routine = GunChemistFastOrdnanceBoundaries(); break;
                    case "gunChemistControllerHands": routine = GunChemistItemRestriction("controller"); break;
                    case "gunChemistRepeatSetup": routine = GunChemistRepeatFire("setup"); break;
                    case "gunChemistRepeatOn": routine = GunChemistRepeatFire("on"); break;
                    case "gunChemistRepeatOff": routine = GunChemistRepeatFire("off"); break;
                    case "gunChemistRepeatRestored": routine = GunChemistRepeatFire("restored"); break;
                    case "gunChemistSelectedAutomatic": routine = GunChemistOrderControls(true,true); break;
                    case "gunChemistMixedChoices": routine = GunChemistOrderControls(true,false,true); break;
                    case "gunChemistMixedBrain": routine = GunChemistOrderControls(true); break;
                    case "gunChemistDelivery23": routine = GunChemistDelivery23(); break;
                    case "gunChemistQuote23": routine = GunChemistQuote23(); break;
                    case "gunChemistSingleBrain": routine = GunChemistItemRestriction("single"); break;
                    case "gunChemistBlockedBrain": routine = GunChemistItemRestriction("blocked"); break;
                    case "gunChemistCombinedAttacks": routine = GunChemistCombinedAttacks(); break;
                    case "gunChemistShotBoundaries": routine = GunChemistShotBoundaries(); break;
                    case "gunChemistPublication": routine = GunChemistPublication(); break;
                    case "localizedCompatibility": routine = LocalizedCompatibility(); break;
                    case "localizedProviderStart": routine = LocalizedProviderStart(); break;
                    case "localizedLiveDefects": routine = LocalizedLiveDefects(); break;
                    case "localizedRagePowers": routine = LocalizedRagePowers(); break;
                    case "localizedRewardSetup": routine = LocalizedRewardSetup(); break;
                    case "localizedRewardCheck": routine = LocalizedRewardCheck(); break;
                    case "gunChemistStackPublication": routine = GunChemistStackPublication(); break;
                    case "gunChemistStackRoster": routine = GunChemistStackRoster(); break;
                    case "gunChemistStackLevels": routine = GunChemistStackLevels(); break;
                    case "gunChemistStackPoison": routine = GunChemistStackPoison(); break;
                    case "gunChemistStackPersistSetup": routine = GunChemistStackPersistSetup(); break;
                    case "gunChemistStackPersistCheck": routine = GunChemistStackPersistCheck(); break;
                    case "gunChemistStackPersistModuleOff": routine = GunChemistStackPersistModuleOff(); break;
                    case "gunChemistClockSwarm": routine = GunChemistAcceptanceDelivery(true); break;
                    case "gunChemistBrainHands": routine = GunChemistItemRestriction("brain"); break;
                    case "gunChemistStability": routine = GunChemistStability(); break;
                    case "gunChemistCorrelation": routine = GunChemistCorrelation(); break;
                    case "gunChemistAreaCarry": routine = GunChemistAreaCarry(); break;
                    case "gunChemistPlaythroughSetup": routine = GunChemistPlaythroughSetup(); break;
                    case "gunChemistPlaythroughCheck": routine = GunChemistPlaythroughCheck(); break;
                    case "gunChemistLegacyStarter": routine = GunChemistLegacyStarter(); break;
                    case "gunChemistLegacyLoose": routine = GunChemistLegacyLoads(false); break;
                    case "gunChemistLegacyPaper": routine = GunChemistLegacyLoads(true); break;
                    case "gunChemistRiderBoundaries": routine = GunChemistRiderBoundaries(); break;
                    case "gunChemistSequenceReloads": routine = GunChemistSequenceReloads(); break;
                    case "gunChemistRangedTurn": routine = GunChemistFastOrdnanceTurnBased(true,true); break;
                    case "gunChemistCounterWindows": routine = GunChemistFastOrdnance(true,false,true); break;
                    case "gunChemistPurchaseTurns": routine = GunChemistFastOrdnanceTurnBased(true); break;
                    case "gunChemistQuietLimit": routine = QuietLimit(); break;
                    case "gunChemistReplacementPreload": routine = ReplacementSeries(false,false,true); break;
                    case "gunChemistReplacementEdges": routine = ReplacementSeries(false,true); break;
                    case "gunChemistReviewSingle": routine = Review296("single"); break;
                    case "gunChemistReviewDelay": routine = Review296("delay"); break;
                    case "gunChemistReviewEntry": routine = Review296("entry"); break;
                    case "gunChemistManualPairs": routine = ReplacementSeries(true,manualOnly:true); break;
                    case "gunChemistReplacementPilot": routine = ReplacementSeries(true); break;
                    case "gunChemistReplacementSeries": routine = ReplacementSeries(false); break;
                    case "gunChemistOrderPacing": routine = GunChemistNextOrder(true); break;
                    case "gunChemistNextOrder": routine = GunChemistNextOrder(); break;
                    case "gunChemistIteratives": routine = GunChemistIteratives(); break;
                    case "gunChemistShop": routine = GunChemistShop(); break;
                    case "gunChemistFastOrdnanceTurnBased": routine = GunChemistFastOrdnanceTurnBased(); break;
                    case "gunChemistAcceptanceLifecycle": routine = GunChemistAcceptanceLifecycle(); break;
                    case "gunChemistAcceptanceCraftingSetup": routine = GunChemistAcceptanceCraftingSetup(); break;
                    case "gunChemistAcceptanceCraftingCheck": routine = GunChemistAcceptanceCraftingCheck(); break;
                    case "gunChemistAcceptancePersistSetup": routine = GunChemistAcceptancePersistSetup(); break;
                    case "gunChemistAcceptancePersistCheck": routine = GunChemistAcceptancePersistCheck(); break;
                    case "gunChemistRestoredChoices": routine = GunChemistRestoredChoices(); break;
                    case "gunChemistAcceptancePersistModuleOff": routine = GunChemistAcceptancePersistModuleOff(); break;
                    case "gunChemistAcceptanceReloads": routine = GunChemistAcceptanceReloads(); break;
                    case "gunChemistAcceptanceDelivery": routine = GunChemistAcceptanceDelivery(); break;
                    case "gunChemistCurses": routine = GunChemistAcceptanceRiders(true); break;
                    case "gunChemistAcceptanceRiders": routine = GunChemistAcceptanceRiders(); break;
                    case "gunChemistDiscoveryGraph": routine = GunChemistDiscoveryGraph(); break;
                    case "gunChemistDiscoveryGraphStacking": routine = GunChemistDiscoveryGraph(true); break;
                    case "gunChemistAcceptanceCartridgeEdges": routine = GunChemistAcceptanceCartridgeEdges(); break;
                    case "gunChemistRulesUi": routine = GunChemistRulesUi(); break;
                    case "gunChemistTooltips26": routine = GunChemistTooltips26(); break;
                    case "gunChemistPresentation": routine = GunChemistPresentation(); break;
                    case "gunChemistReviewStarter": routine = GunChemistReviewStarter(); break;
                    case "gunChemistReviewOrders": routine = GunChemistReviewOrders(); break;
                    case "gunChemistItemRestriction": routine = GunChemistItemRestriction(); break;
                    case "gunChemistDragonsBreathTurnBased": routine = GunChemistDragonsBreathTurnBased(); break;
                    case "dualPistolLifecycle": routine = DualPistolLifecycle(); break;
                    case "dualPistolRegression": routine = DualPistolRegression(); break;
                    case "dualPistolRound2": routine = DualPistolRound2(); break;
                    case "dualPistolRound4": routine = DualPistolRound4(); break;
                    case "dualPistolIcons": routine = DualPistolIcons(); break;
                    case "dualPistolDeedArm": routine = DualPistolDeedArm(); break;
                    case "dualPistolCancel": routine = DualPistolCancel(); break;
                    case "dualPistolRound5": routine = DualPistolRound5(); break;
                    case "dualPistolRound6Evidence": routine = DualPistolRound6Evidence(); break;
                    case "dualPistolRound6TurnMove": routine = DualPistolRound6TurnMove(); break;
                    case "dualPistolRound6Feint": routine = DualPistolRound6Feint(); break;
                    case "dualPistolDefects": routine = DualPistolDefects(); break;
                    case "dualPistolDefects2": routine = DualPistolDefects2(); break;
                    case "dualPistolDefects5": routine = DualPistolDefects5(); break;
                    case "dualPistolDefects6": routine = DualPistolDefects6(); break;
                    case "dualPistolDefects7": routine = DualPistolDefects7(); break;
                    case "dualPistolDefects8": routine = DualPistolDefects8(); break;
                    case "dualPistolDefects9": routine = DualPistolDefects9(); break;
                    case "pistoleroLegacySetupAmateur": routine = PistoleroLegacySetup("amateur-only"); break;
                    case "pistoleroLegacySetupKeep": routine = PistoleroLegacySetup("keep"); break;
                    case "pistoleroLegacySetupTrade": routine = PistoleroLegacySetup("trade"); break;
                    case "pistoleroLegacySetupStrangerKeep": routine = PistoleroLegacySetup("stranger-keep"); break;
                    case "pistoleroLegacyCheck": routine = PistoleroLegacyCheck(); break;
                    case "pistoleroLegacyRespec": routine = PistoleroLegacyRespec(); break;
                    case "pistoleroFiringGate": routine = PistoleroFiringGate(); break;
                    case "pistoleroNewCharacter": routine = PistoleroNewCharacter(); break;
                    case "pistoleroUpCloseLethal": routine = PistoleroUpCloseLethal(); break;
                    case "pistoleroPoseSurvey": routine = PistoleroPoseSurvey(); break;
                    case "pistoleroFiringPose": routine = PistoleroFiringPose(); break;
                    case "pistoleroControllerRoutes": routine = PistoleroControllerRoutes(); break;
                    case "pistoleroReloadMatrix": routine = PistoleroReloadMatrix(); break;
                    case "dualPistolMusketSwitch": routine = DualPistolMusketSwitch(); break;
                    case "dualPistolDeadShotTurnBased": routine = DualPistolDeadShotTurnBased(); break;
                    case "dualPistolHolsterReplaced": routine = DualPistolHolsterReplaced(); break;
                    case "dualPistolExpiredReservation": routine = DualPistolExpiredReservation(); break;
                    case "dualPistolLoadOrder": routine = DualPistolLoadOrder(); break;
                    case "dualPistolGreaterFeintAlly": routine = DualPistolGreaterFeintAlly(); break;
                    case "dualPistolFootageRigs": routine = DualPistolFootageRigs(); break;
                    case "dualPistolCotwLateDazzling": routine = DualPistolCotwLateDazzling(); break;
                    case "dualPistolAmateurNative": routine = DualPistolAmateurNative(); break;
                    case "dualPistolShieldCosts": routine = DualPistolShieldCosts(); break;
                    case "dualPistolFeintTurnBased": routine = DualPistolFeintTurnBased(); break;
                    case "dualPistolQuickDrawRespecScope": routine = DualPistolQuickDrawRespecScope(); break;
                    case "dualPistolDefectsMain": routine = DualPistolDefectsMain(); break;
                    case "dualPistolBudgetTurnBased": routine = DualPistolBudgetTurnBased(); break;
                    case "dualPistolOverhaulAlias": routine = DualPistolOverhaulAlias(); break;
                    case "dualPistolScarce": routine = DualPistolScarce(); break;
                    case "dualPistolTradeVariants": routine = DualPistolTradeVariants(); break;
                    case "dualPistolSelectedRepair": routine = DualPistolSelectedRepair(); break;
                    case "dualPistolDeedPersistSetup": routine = DualPistolDeedPersistSetup(); break;
                    case "dualPistolDeedPersistCheck": routine = DualPistolDeedPersistCheck(); break;
                    case "dualPistolFeint": routine = DualPistolFeint(); break;
                    case "dualPistolRound3": routine = DualPistolRound3(); break;
                    case "dualPistolPerItem": routine = DualPistolPerItem(); break;
                    case "dualPistolArithmetic": routine = DualPistolArithmetic(); break;
                    case "dualPistolTransitionSetup": routine = DualPistolTransitionSetup(); break;
                    case "dualPistolTransitionCheck": routine = DualPistolTransitionCheck(); break;
                    case "dualPistolModeSwitch": routine = DualPistolModeSwitch(); break;
                    case "dualPistolAreaLeave": routine = DualPistolAreaLeave(); break;
                    case "dualPistolAreaArrive": routine = DualPistolAreaArrive(); break;
                    case "dualPistolRespecTradeSetup": routine = DualPistolRespecTradeSetup(); break;
                    case "dualPistolRespecTradeLoad": routine = DualPistolRespecTradeLoad(); break;
                    case "dualPistolRespecTradeRebuild": routine = DualPistolRespecTradeRebuild(); break;
                    case "dualPistolQuickDrawBuildSetup": routine = DualPistolQuickDrawBuildSetup(); break;
                    case "dualPistolQuickDrawRespecKeep": routine = DualPistolQuickDrawRespecKeep(); break;
                    case "dualPistolQuickDrawRespecDrop": routine = DualPistolQuickDrawRespecDrop(); break;
                    case "firearmProjectileCameraInterrupt": routine = FirearmProjectileCameraInterrupt(); break;
                    case "firearmProjectileCameraRestoreRetry": routine = FirearmProjectileCameraRestoreRetry(); break;
                    case "bleeds": routine = Bleeds(); break;
                    case "condition": routine = Condition(); break;
                    case "fallingPetal": routine = FallingPetal(); break;
                    case "mountainSunder": routine = MountainSunder(); break;
                    case "steadyAim": routine = SteadyAim(); break;
                    case "steadyAimFirearmRoutes": routine = SteadyAimFirearmRoutes(); break;
                    case "upCloseDamage": routine = UpCloseDamage(); break;
                    case "deadeyeCost": routine = DeadeyeCost(); break;
                    case "reporterSpellstrike": routine = ReporterSpellstrike(); break;
                    case "reporterReach": routine = ReporterSpellstrike(true); break;
                    case "reporterModifiers": routine = ReporterModifiers(); break;
                    case "fighterFirearmLevels": routine = FighterFirearmLevels(); break;
                    case "fighterFirearmBonuses": routine = FighterFirearmBonuses(); break;
                    case "fighterFirearmShots": routine = FighterFirearmShots(); break;
                    case "fighterFirearmOrdnance": routine = FighterFirearmOrdnance(); break;
                    case "fighterFirearmGloves": routine = FighterFirearmGloves(); break;
                    case "fighterFirearmSaveSetup": routine = FighterFirearmSaveSetup(); break;
                    case "fighterFirearmSaveCheck": routine = FighterFirearmSaveCheck(); break;
                    case "fighterFirearmModuleSetup": routine = FighterFirearmModuleSetup(); break;
                    case "fighterFirearmModuleLevel": routine = FighterFirearmModuleLevel(); break;
                    case "fighterFirearmModuleReturn": routine = FighterFirearmModuleReturn(); break;
                    case "reporterPresentation": routine = ReporterPresentation(); break;
                    case "reporterOrdnance": routine = ReporterOrdnance(); break;
                    case "reporterSaveSetup": routine = ReporterSaveSetup(); break;
                    case "reporterSaveCheck": routine = ReporterSaveCheck(); break;
                    case "reporterProficiency": routine = ReporterProficiency(); break;
                    case "followUpPointBlankMaster": routine = FollowUpPointBlankMaster(); break;
                    case "followUpRangedStudy": routine = FollowUpRangedStudy(); break;
                    case "followUpExtraDiscovery": routine = FollowUpExtraDiscovery(); break;
                    case "followUpExtraDiscoveryLoaded": routine = FollowUpExtraDiscoveryLoaded(); break;
                    case "followUpExtraDiscoveryPairLoaded": routine = FollowUpExtraDiscoveryPairLoaded(); break;
                    case "followUpDamageLines": routine = FollowUpDamageLines(); break;
                    case "followUpLabels": routine = FollowUpLabels(); break;
                    case "followUpInventoryPistol": routine = FollowUpInventoryPistol(); break;
                    case "followUpDashedLine": routine = FollowUpDashedLine(); break;
                    case "followUpStoredSets": routine = FollowUpStoredSets(); break;
                    case "followUpLineStates": routine = FollowUpLineStates(); break;
                    case "followUpContracts": routine = FollowUpContracts(); break;
                    case "followUpMasterSaved": routine = FollowUpMasterSaved(); break;
                    case "followUpMasterLoaded": routine = FollowUpMasterLoaded(); break;
                    case "followUpSnapShot": routine = FollowUpSnapShot(); break;
                    case "followUpBelt": routine = FollowUpBelt(); break;
                    case "followUpRing": routine = FollowUpRing(); break;
                    case "workCost": routine = WorkCost(); break;
                    case "longWalk": routine = LongWalk(); break;
                    case "firearmIdentity": routine = FirearmIdentity(); break;
                    case "visualOwnership": routine = VisualOwnership(); break;
                    case "deadeyeRearming": routine = DeadeyeRearming(); break;
                    case "deadeyeArmedRange": routine = DeadeyeArmedRange(); break;
                    case "brokenFirearmItems": routine = BrokenFirearmItems(); break;
                    case "brokenFirearmShots": routine = BrokenFirearmShots(); break;
                    case "brokenFirearmLife": routine = BrokenFirearmLife(); break;
                    case "brokenStarterSave": routine = BrokenStarterSave(); break;
                    case "brokenStarterLoad": routine = BrokenStarterLoad(); break;
                    case "starterChoiceCreation": routine = StarterChoiceCreation(); break;
                    case "starterChoiceChanges": routine = StarterChoiceChanges(); break;
                    case "starterChoiceOrders": routine = StarterChoiceOrders(); break;
                    case "starterChoiceRespec": routine = StarterChoiceRespec(); break;
                    case "starterChoiceLoaded": routine = StarterChoiceLoaded(); break;
                    case "doubleBarrelFamilies": routine = DoubleBarrelFamilies(); break;
                    case "doubleBarrelRounds": routine = DoubleBarrelRounds(); break;
                    case "doubleBarrelProgression": routine = DoubleBarrelProgression(); break;
                    case "doubleBarrelMakeUp": routine = DoubleBarrelMakeUp(); break;
                    case "doubleBarrelFeats": routine = DoubleBarrelFeats(); break;
                    case "doubleBarrelModels": routine = DoubleBarrelModels(); break;
                    case "doubleBarrelSave": routine = DoubleBarrelSave(); break;
                    case "doubleBarrelLoad": routine = DoubleBarrelLoad(); break;
                    case "rangeSweep": routine = RangeSweep(); break;
                    case "deadeyePrices": routine = DeadeyePrices(); break;
                    case "deadeyeSaveArmed": routine = DeadeyeSaveArmed(); break;
                    case "deadeyeSaveLoaded": routine = DeadeyeSaveLoaded(); break;
                    case "deadeyeSaveSpent": routine = DeadeyeSaveSpent(); break;
                    case "journeyPlay": routine = JourneyPlay(); break;
                    case "journeyLoaded": routine = JourneyLoaded(); break;
                    case "olderPlay": routine = OlderPlay(); break;
                    case "olderLoaded": routine = OlderLoaded(); break;
                    case "optionalLists": routine = OptionalLists(); break;
                    case "gravePrepare": routine = GravePrepare(); break;
                    case "graveBesideOrdnance": routine = GraveBesideOrdnance(); break;
                    case "graveTargets": routine = GraveTargets(); break;
                    case "graveFeatures": routine = GraveFeaturesInCombat(); break;
                    case "graveSurprise": routine = GraveSurprise(); break;
                    case "graveProgress": routine = GraveProgress(); break;
                    case "graveRespec": routine = GraveRespec(); break;
                    case "graveSaveSetup": routine = GraveSaveSetup(); break;
                    case "graveSaveLoaded": routine = GraveSaveLoaded(); break;
                    case "swordFeats": routine = SwordFeats(); break;
                    case "swordShots": routine = SwordShots(); break;
                    case "swordRespec": routine = SwordRespec(); break;
                    case "swordSaveSetup": routine = SwordSaveSetup(); break;
                    case "swordSaveLoaded": routine = SwordSaveLoaded(); break;
                    case "signatureChoices": routine = SignatureChoices(); break;
                    case "signatureRespec": routine = SignatureRespec(); break;
                    case "signaturePrices": routine = SignaturePrices(); break;
                    case "signatureRounds": routine = SignatureRounds(); break;
                    case "signatureSaveUsed": routine = SignatureSaveUsed(); break;
                    case "signatureSaveLoaded": routine = SignatureSaveLoaded(); break;
                    case "signatureSaveSpent": routine = SignatureSaveSpent(); break;
                    case "fireBothRules": routine = FireBothRules(); break;
                    case "fireBothMisfires": routine = FireBothMisfires(); break;
                    case "fireBothRiders": routine = FireBothRiders(); break;
                    case "doubleShopOlder": routine = DoubleShopOlder(); break;
                    case "doubleShopVisit": routine = DoubleShopVisit(); break;
                    case "doubleShopLoaded": routine = DoubleShopLoaded(); break;
                    case "doubleShopProvider": routine = DoubleShopProvider(); break;
                    case "blackTentaclesFirstProof": routine = BlackTentaclesFirstProof(); break;
                    case "blackTentaclesCombat": routine = BlackTentaclesCombat(); break;
                    case "blackTentaclesResidue": routine = BlackTentaclesResidue(); break;
                    case "magicCircleScroll": routine = MagicCircleScroll(); break;
                    case "magicCircleScrollResidue": routine = MagicCircleScrollResidue(); break;
                    case "heirloomMechanics": routine = HeirloomMechanics(); break;
                    case "heirloomCreation": routine = HeirloomCreation(); break;
                    case "heirloomPersistCheck": routine = HeirloomPersistCheck(); break;
                    case "weaponBonusPolymorph": routine = WeaponBonusPolymorph(); break;
                    case "weaponBonusNamedInForm": routine = WeaponBonusNamedInForm(); break;
                    case "weaponBonusSavedFormSetup": routine = WeaponBonusSavedFormSetup(); break;
                    case "weaponBonusSavedFormKeepPlaying": routine = WeaponBonusSavedFormCheck("1 saved, in the form"); break;
                    case "summonPortraits": routine = SummonPortraits(); break;
                    case "weaponBonusSavedFormCheck": routine = WeaponBonusSavedFormCheck("1 loaded, in the form"); break;
                    default: return Verdict("unknown deed lifecycle script " + script);
                }
            }

            bool more;
            try { more = routine.MoveNext(); }
            catch (Exception exception) { return Verdict(exception.ToString()); }
            return more ? null : Verdict(null);
        }

        object IOwnedProbe.Result
        {
            get { return Record; }
        }

        /// <summary>The probe's own verdict: every finding so far, then the fault that stopped it, if one did. Releases nothing.</summary>
        private string Verdict(string fault)
        {
            var parts = new List<string>(findings);
            if (!string.IsNullOrEmpty(fault)) parts.Add(fault);
            return string.Join("; ", parts.ToArray());
        }

        /// <summary>
        /// Gives back everything this probe put into the game: its event subscription, a queued forced roll, the pause
        /// it lifted, each spawned unit and each blueprint clone. Each is attempted on its own and each failure is
        /// reported; the slot calls this once, whether the probe finished, timed out or threw.
        /// </summary>
        public CleanupReport Release(string testFailure)
        {
            // What was observed is recorded first, so that no release below can lose it.
            Record["buffEvents"] = observer.BuffEvents;
            Record["attackRollsOnWatchedUnits"] = observer.AttackRolls;
            if (observer.Shots.Count != 0) Record["attackRollsByShooters"] = new JArray(observer.Shots.Select(shot => (object)shot.Value).ToArray());
            Record["damageOnWatchedUnits"] = observer.Damage;
            Record["pausesLifted"] = pausesLifted;
            Record["gameModeAtEnd"] = Game.Instance.CurrentMode.ToString();
            Record["findings"] = new JArray(findings.Cast<object>().ToArray());
            Record["endedBecause"] = testFailure;
            try { Record["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(); }
            catch (Exception exception) { Record["turnBasedCombat"] = "not readable: " + exception.Message; }

            var releases = new List<KeyValuePair<string, Action>>
            {
                // First, since the script may still use what is released below.
                new KeyValuePair<string, Action>("suspended script", () => ProbeCleanup.EndScript(ref routine)),
                new KeyValuePair<string, Action>("what the script owns", tentacles.ReleaseAll),
                new KeyValuePair<string, Action>("magic circle scroll state", ReleaseMagicCircleScroll),
                new KeyValuePair<string, Action>("reporter repairs state", ReleaseReporterRepairs),
                new KeyValuePair<string, Action>("native projectile reader", ReleaseProjectileReader),
                new KeyValuePair<string, Action>("projectile camera", RestoreProjectileCamera),
                new KeyValuePair<string, Action>("event subscription", () =>
                {
                    if (!subscribed) return;
                    EventBus.Unsubscribe(observer);
                    subscribed = false;
                }),
                new KeyValuePair<string, Action>("forced natural roll", () =>
                {
                    Type misfire = Product("KingmakerGunslinger.Misfires.FirearmMisfireRuntime");
                    misfire.GetMethod("CancelForcedNaturalRoll", Any).Invoke(null, null);
                    object stillPending = ProductStatic("KingmakerGunslinger.Misfires.FirearmMisfireRuntime", "PendingForcedNaturalRoll");
                    if (stillPending != null) throw new InvalidOperationException("a forced natural roll of " + stillPending + " is still queued");
                }),
                new KeyValuePair<string, Action>("pause", () => Game.Instance.IsPaused = true)
            };
            // The list is made before the first release runs. What the script and its owner have removed by then is not disposed once more.
            releases.AddRange(ProbeCleanup.Each("unit", spawned, unit =>
            {
                observer.Units.Remove(unit);
                unit.Commands.InterruptAll(true);
                // One still waiting for the engine to add it would block every unit after it.
                Unqueue(unit);
                unit.Dispose();
            }));

            for (int index = 0; index < clones.Count; index++)
            {
                BlueprintUnit clone = clones[index];
                releases.Add(new KeyValuePair<string, Action>("blueprint clone " + (index + 1) + " of " + clones.Count, () =>
                {
                    UnityEngine.Object.DestroyImmediate(clone);
                    if (clone != null) throw new InvalidOperationException("the clone still exists after it was destroyed");
                }));
            }

            CleanupReport report = ProbeCleanup.RunAll(releases);
            spawned.Clear();
            clones.Clear();
            pending = null;
            return report;
        }

        // ---- waiting ----

        private static double Now() => Game.Instance.TimeController.GameTime.TotalSeconds;

        private object Until(string name, Func<bool> condition, double realSeconds)
        {
            pending = condition;
            pendingName = name;
            pendingDeadline = Time.realtimeSinceStartup + realSeconds;
            return null;
        }

        private object GameSeconds(double seconds)
        {
            double end = Now() + seconds;
            return Until(seconds.ToString(CultureInfo.InvariantCulture) + " s of game time", () => Now() >= end, seconds * 4 + 30);
        }

        private object Finished(UnitUseAbility command)
        {
            return Until("the ability command and its delivery", () => command.IsFinished && (command.ExecutionProcess == null || command.ExecutionProcess.IsEnded), 30);
        }

        // ---- identities ----

        private string Id(string key)
        {
            string value;
            if (!ids.TryGetValue(key, out value) || string.IsNullOrEmpty(value)) throw new InvalidOperationException("the step names no '" + key + "'");
            return value;
        }

        private T Blueprint<T>(string key) where T : BlueprintScriptableObject
        {
            T blueprint = ResourcesLibrary.TryGetBlueprint(Id(key)) as T;
            if (blueprint == null) throw new InvalidOperationException(key + " " + Id(key) + " does not resolve to a " + typeof(T).Name);
            return blueprint;
        }

        private T[] Blueprints<T>(string key) where T : BlueprintScriptableObject
        {
            return Id(key).Split(',').Select(guid =>
            {
                T blueprint = ResourcesLibrary.TryGetBlueprint(guid.Trim()) as T;
                if (blueprint == null) throw new InvalidOperationException(key + " " + guid + " does not resolve to a " + typeof(T).Name);
                return blueprint;
            }).ToArray();
        }

        private static Type Product(string fullName)
        {
            return ProductProbes.Entry().Assembly.GetType(fullName, true);
        }

        private static object ProductStatic(string type, string member)
        {
            Type owner = Product(type);
            FieldInfo field = owner.GetField(member, Any);
            if (field != null) return field.GetValue(null);
            PropertyInfo property = owner.GetProperty(member, Any);
            if (property != null) return property.GetValue(null, null);
            throw new MissingMemberException(type, member);
        }

        private static object Member(object instance, string member)
        {
            for (Type type = instance.GetType(); type != null; type = type.BaseType)
            {
                PropertyInfo property = type.GetProperty(member, Any | BindingFlags.DeclaredOnly);
                if (property != null) return property.GetValue(instance, null);
                FieldInfo field = type.GetField(member, Any | BindingFlags.DeclaredOnly);
                if (field != null) return field.GetValue(instance);
            }

            throw new MissingMemberException(instance.GetType().FullName, member);
        }

        private static long Counter(string type, string member) => Convert.ToInt64(ProductStatic(type, member), CultureInfo.InvariantCulture);

        // ---- units ----

        private Vector3 Near(float x, float z)
        {
            return Game.Instance.Player.MainCharacter.Value.Position + new Vector3(x, 0f, z);
        }

        private UnitEntityData SpawnFriendly(string label, Vector3 position)
        {
            BlueprintUnit clone = UnityEngine.Object.Instantiate(BlueprintRoot.Instance.DefaultPlayerCharacter);
            clone.name = "KmgLoaderCompat_" + label + "_" + (++unitIndex);
            clone.IsCheater = false;
            clones.Add(clone);
            UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(clone, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            if (unit != null) spawned.Add(unit);
            if (unit == null || unit.View == null) throw new InvalidOperationException("the game did not spawn a live " + label);
            unit.Descriptor.State.Immortality.Retain();
            if (!unit.Descriptor.IsTurnedOn) unit.Descriptor.TurnOn();
            observer.Units.Add(unit);
            return unit;
        }

        /// <summary>
        /// Holds every unit that is spawned from now on. At the end of the block, or of the probe if that comes first, each is removed the way
        /// the game removes units, also one that is still waiting to be created, and must then be registered nowhere.
        /// </summary>
        private IDisposable HoldNewUnits(string name)
        {
            var others = new HashSet<UnitEntityData>(spawned);
            return tentacles.Hold(name, () => UnitRemoval.Remove(spawned, unit => !others.Contains(unit), unit =>
            {
                observer.Shooters.Remove(unit);
                observer.Units.Remove(unit);
                RemoveWitness(unit);
            }, unit => Registrations(unit.UniqueId)));
        }

        /// <summary>A copy of the default player character under the first faction the game treats as the unit's enemy.</summary>
        private UnitEntityData SpawnHostile(UnitEntityData enemyOf, Vector3 position)
        {
            BlueprintUnit source = BlueprintRoot.Instance.DefaultPlayerCharacter;
            var seen = new HashSet<BlueprintFaction>();
            foreach (BlueprintUnit candidate in ResourcesLibrary.GetBlueprints<BlueprintUnit>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
            {
                BlueprintFaction faction = candidate.Faction;
                if (faction == null || ReferenceEquals(faction, source.Faction) || !seen.Add(faction)) continue;
                BlueprintUnit clone = UnityEngine.Object.Instantiate(source);
                clone.name = "KmgLoaderCompat_Hostile_" + (++unitIndex);
                clone.IsCheater = true;
                clone.Faction = faction;
                UnitEntityData unit = null;
                try
                {
                    unit = Game.Instance.EntityCreator.SpawnUnit(clone, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                    if (unit != null && unit.IsEnemy(enemyOf))
                    {
                        clones.Add(clone);
                        spawned.Add(unit);
                        unit.Descriptor.State.Immortality.Retain();
                        observer.Units.Add(unit);
                        return unit;
                    }
                }
                catch (Exception)
                {
                    // The next faction is tried.
                }

                if (unit != null) { Unqueue(unit); unit.Dispose(); }
                UnityEngine.Object.DestroyImmediate(clone);
            }

            throw new InvalidOperationException("no loaded faction produced a hostile disposable target");
        }

        private static void Level(UnitEntityData unit, BlueprintCharacterClass characterClass, BlueprintArchetype archetype, int levels)
        {
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            if (apply == null) throw new MissingMethodException("LevelUpController.ApplyLevelup");
            for (int level = 1; level <= levels; level++)
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                    level == 1 ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("the level-up controller refused " + characterClass.name + " at level " + level);
                    if (archetype != null && level == 1 && !controller.AddArchetype(archetype))
                        throw new InvalidOperationException("the level-up controller refused the archetype " + archetype.name);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { unit.Descriptor });
                }
                finally
                {
                    controller.Cancel();
                }

                int reached = unit.Descriptor.Progression.GetClassLevel(characterClass);
                if (reached != level) throw new InvalidOperationException("levelling reached " + reached + " after requested level " + level);
            }
        }

        private UnitEntityData Gunslinger(string label, Vector3 position, int levels, int wisdom, BlueprintArchetype archetype = null)
        {
            UnitEntityData unit = SpawnFriendly(label, position);
            unit.Descriptor.Stats.Wisdom.BaseValue = wisdom;
            unit.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(unit, Blueprint<BlueprintCharacterClass>("class"), archetype, levels);
            BlueprintAbilityResource grit = Blueprint<BlueprintAbilityResource>("grit");
            unit.Descriptor.Resources.Restore(grit, 100);
            return unit;
        }

        private int Grit(UnitEntityData unit) => unit.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>("grit"));

        private static Buff OnUnit(UnitEntityData unit, BlueprintBuff blueprint)
        {
            return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(candidate => ReferenceEquals(candidate.Blueprint, blueprint));
        }

        private static JToken TimeLeft(Buff buff)
        {
            if (buff == null) return null;
            return buff.IsPermanent ? (JToken)"permanent" : Math.Round(buff.TimeLeft.TotalSeconds, 2);
        }

        private int Events(string kind, BlueprintBuff blueprint, UnitEntityData unit, double since)
        {
            return observer.BuffEvents.Count(token => (string)token["event"] == kind && (string)token["guid"] == blueprint.AssetGuid &&
                (string)token["unit"] == unit.Blueprint.name && (double)token["gameSeconds"] >= Math.Round(since, 2) - 0.011);
        }

        /// <summary>Every notice of this kind the game has raised for this buff on this unit so far.</summary>
        private int Notices(string kind, BlueprintBuff blueprint, UnitEntityData unit)
        {
            return observer.BuffEvents.Count(token => (string)token["event"] == kind && (string)token["guid"] == blueprint.AssetGuid &&
                (string)token["unit"] == unit.Blueprint.name);
        }

        private double? EventAt(string kind, BlueprintBuff blueprint, UnitEntityData unit, double since)
        {
            JToken last = observer.BuffEvents.LastOrDefault(token => (string)token["event"] == kind && (string)token["guid"] == blueprint.AssetGuid &&
                (string)token["unit"] == unit.Blueprint.name && (double)token["gameSeconds"] >= Math.Round(since, 2) - 0.011);
            return last == null ? (double?)null : (double)last["gameSeconds"];
        }

        /// <summary>
        /// Game seconds the buff was on the unit, from the game's own added and removed notices when both were raised,
        /// otherwise from when this probe saw it gone. Null while it is still on the unit.
        /// </summary>
        private double? Lasted(BlueprintBuff blueprint, UnitEntityData unit, double since)
        {
            if (OnUnit(unit, blueprint) != null) return null;
            double? added = EventAt("added", blueprint, unit, since), removed = EventAt("removed", blueprint, unit, since);
            return Math.Round(added.HasValue && removed.HasValue && removed.Value >= added.Value ? removed.Value - added.Value : Now() - since, 2);
        }

        private static bool OneRound(double? lasted) => lasted.HasValue && Close(lasted.Value, 6.0, 0.35);

        private static JToken Seconds(double? value) => value.HasValue ? (JToken)value.Value : null;

        private object Ended(BlueprintBuff blueprint, UnitEntityData unit)
        {
            return Until(blueprint.name + " to end", () => OnUnit(unit, blueprint) == null, 16);
        }

        private void Watch(params BlueprintBuff[] blueprints)
        {
            foreach (BlueprintBuff blueprint in blueprints) observer.Buffs.Add(blueprint.AssetGuid);
        }

        private void Fight(UnitEntityData unit, UnitEntityData hostile)
        {
            unit.CombatState.JoinCombat();
            hostile.CombatState.JoinCombat();
            unit.CombatState.Cooldown.Initiative = 0f;
            hostile.CombatState.Cooldown.Initiative = 0f;
            if (!unit.Memory.Contains(hostile)) unit.Memory.Add(hostile);
            if (!hostile.Memory.Contains(unit)) hostile.Memory.Add(unit);
        }

        // ---- abilities and attacks ----

        private UnitUseAbility Use(UnitEntityData unit, BlueprintAbility blueprint, UnitEntityData target, JObject record)
        {
            Ability fact = unit.Descriptor.Abilities.GetAbility(blueprint);
            if (fact == null) throw new InvalidOperationException(unit.Blueprint.name + " was not granted " + blueprint.name);
            var data = new AbilityData(fact);
            record["availableBeforeUse"] = data.IsAvailable;
            unit.Commands.InterruptAll(true);
            var command = new UnitUseAbility(data, new TargetWrapper(target));
            command.IgnoreCooldown(null);
            unit.Commands.Run(command);
            return command;
        }

        private static JObject Used(UnitUseAbility command)
        {
            return new JObject
            {
                ["commandResult"] = command.Result.ToString(), ["commandFinished"] = command.IsFinished,
                ["deliveryEnded"] = command.ExecutionProcess != null && command.ExecutionProcess.IsEnded
            };
        }

        private bool Available(UnitEntityData unit, BlueprintAbility blueprint)
        {
            Ability fact = unit.Descriptor.Abilities.GetAbility(blueprint);
            return fact != null && new AbilityData(fact).IsAvailable;
        }

        private ItemEntityWeapon Equip(UnitEntityData unit, BlueprintItemWeapon blueprint)
        {
            if (unit.Body.SecondaryHand != null && unit.Body.SecondaryHand.HasItem) unit.Body.SecondaryHand.RemoveItem();
            if (unit.Body.PrimaryHand.HasItem) unit.Body.PrimaryHand.RemoveItem();
            var weapon = new ItemEntityWeapon(blueprint);
            unit.Body.PrimaryHand.InsertItem(weapon);
            if (!ReferenceEquals(unit.Body.PrimaryHand.MaybeItem, weapon)) throw new InvalidOperationException(blueprint.name + " did not stay in the primary hand");
            return weapon;
        }

        private static BlueprintItemWeapon Firearm(string kind)
        {
            object catalog = ProductStatic(Bootstrap, "ProductionFirearms");
            return (BlueprintItemWeapon)Member(Member(catalog, kind), "Item");
        }

        /// <summary>One loaded lead ball in a sound firearm, set through the product's own item-state service.</summary>
        private static void LoadRound(ItemEntityWeapon weapon)
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object lead = ProductStatic("KingmakerGunslinger.Firearms.FirearmStateTokenCatalog", "DiagnosticLeadBall");
            object normal = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            object state = stateType.GetConstructors(Any).Single(constructor => constructor.GetParameters().Length == 4).Invoke(new[] { schema, 1, lead, normal });
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            MethodInfo set = service.GetType().GetMethods(Any).Single(method => method.Name == "Set" && method.GetParameters().Length == 2);
            set.Invoke(service, new[] { (object)weapon, state });
        }

        private static int Seed(int natural)
        {
            for (int seed = 1; seed <= 100000; seed++)
            {
                UnityEngine.Random.InitState(seed);
                if (RulebookEvent.Dice.D20.Value == natural) return seed;
            }

            throw new InvalidOperationException("no native d20 seed produced " + natural);
        }

        /// <summary>
        /// The game's own weapon attack rule with the given equipped weapon. A firearm gets one loaded round first and its
        /// natural roll through the product's forced-roll queue; any other weapon rolls from a seeded native generator.
        /// </summary>
        private RuleAttackWithWeapon Attack(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, int natural, bool firearm, JArray log)
        {
            // The forced value replaces the reported natural roll, but a native 1 still misses; the native generator
            // is seeded as well so that both agree.
            Type misfire = Product("KingmakerGunslinger.Misfires.FirearmMisfireRuntime");
            int seed = Seed(natural);
            if (firearm)
            {
                LoadRound(weapon);
                misfire.GetMethod("QueueForcedNaturalRoll", Any).Invoke(null, new object[] { natural });
            }

            UnityEngine.Random.InitState(seed);
            RuleAttackWithWeapon attack;
            try { attack = Rulebook.Trigger(new RuleAttackWithWeapon(attacker, target, weapon, 0)); }
            finally { if (firearm) misfire.GetMethod("CancelForcedNaturalRoll", Any).Invoke(null, null); }
            if (attack.AttackRoll == null) throw new InvalidOperationException("the attack produced no attack roll");
            if (log != null)
                log.Add(new JObject
                {
                    ["weapon"] = weapon.Blueprint.name, ["requestedNatural"] = natural, ["hit"] = attack.AttackRoll.IsHit,
                    ["result"] = attack.AttackRoll.Result.ToString(), ["criticalConfirmed"] = attack.AttackRoll.IsCriticalConfirmed,
                    ["targetArmorClass"] = attack.AttackRoll.TargetAC, ["targetFlatFooted"] = attack.AttackRoll.IsTargetFlatFooted,
                    ["gameSeconds"] = Math.Round(Now(), 2)
                });
            return attack;
        }

        private void Expect(bool condition, string finding)
        {
            if (!condition) findings.Add(finding);
        }

        private static bool Close(double value, double expected, double tolerance) => Math.Abs(value - expected) <= tolerance;

        // ---- Gunslinger's Dodge ----

        private IEnumerator<object> Dodge()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            Watch(blueprint);
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Record["abilityComponents"] = new JArray(ability.ComponentsArray.Select(component => (object)(component == null ? "<null>" : component.GetType().Name)).ToArray());
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("DodgeGunslinger", Near(3f, 3f), 1, 20);
            UnitEntityData hostile = SpawnHostile(actor, actor.Position + new Vector3(1.5f, 0f, 0f));
            ItemEntityWeapon fist = hostile.Body.PrimaryHand.MaybeWeapon ?? hostile.Body.EmptyHandWeapon;
            if (fist == null) throw new InvalidOperationException("the hostile unit has no weapon to attack with");
            hostile.Descriptor.Stats.BaseAttackBonus.BaseValue = 5;
            var attacks = new JArray();
            Record["incomingAttacks"] = attacks;
            Fight(actor, hostile);
            yield return GameSeconds(0.5);
            Fight(actor, hostile);

            int armorClassBase = actor.Descriptor.Stats.AC.ModifiedValue;
            RuleAttackWithWeapon control = Attack(hostile, actor, fist, 10, false, attacks);
            long guardBefore = Counter(DodgeGuard, "ExpiredRemovals");
            long onBefore = Counter(DodgeBonus, "TurnedOn"), offBefore = Counter(DodgeBonus, "TurnedOff");

            // 1. One real activation: the grit transaction, the buff, the bonus against an incoming attack, the end.
            var first = new JObject();
            Record["firstActivation"] = first;
            int gritBefore = Grit(actor);
            double castAt = Now();
            UnitUseAbility command = Use(actor, ability, actor, first);
            yield return Finished(command);
            first.Merge(Used(command));
            Buff buff = OnUnit(actor, blueprint);
            first["gritBefore"] = gritBefore;
            first["gritAfter"] = Grit(actor);
            first["buffOnUnit"] = buff != null;
            first["buffActive"] = buff != null && buff.Active;
            first["timeLeftSeconds"] = TimeLeft(buff);
            first["armorClassBefore"] = armorClassBase;
            first["armorClassAfter"] = actor.Descriptor.Stats.AC.ModifiedValue;
            // The registered ability applies the buff with the native apply-buff action, which marks the buff only when
            // AddBuff hands it back; AddBuff hands nothing back when activation is cut short. Builds up to PR #170 also
            // carry a custom delivery class that is not one of the ability's components and is never entered; its
            // diagnostic is recorded where the build still has it.
            first["markedNotDispelableByNativeAction"] = buff != null && buff.IsNotDispelable;
            first["customDeliveryClassEvidence"] = ProductProbes.Entry().Assembly.GetType(DodgeDiagnostics, false) == null
                ? "retired: this build has no custom delivery class"
                : Convert.ToString(ProductStatic(DodgeDiagnostics, "DeliveryEvidence"), CultureInfo.InvariantCulture);
            first["buffAddedNotices"] = Events("added", blueprint, actor, castAt);
            first["availableWhileActive"] = Available(actor, ability);
            Expect(buff != null, "the Dodge buff is not on the gunslinger after the ability was used");
            Expect(Grit(actor) == gritBefore - 1, "Dodge changed grit from " + gritBefore + " to " + Grit(actor) + ", expected one spent");
            Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase + 2, "armor class went from " + armorClassBase + " to " + actor.Descriptor.Stats.AC.ModifiedValue + ", expected +2");
            Expect((bool)first["markedNotDispelableByNativeAction"], "the native apply-buff action did not receive the Dodge buff back (activation was cut short)");
            Expect((int)first["buffAddedNotices"] == 1, "the game raised " + first["buffAddedNotices"] + " buff-added notices for Dodge, expected 1");
            Expect(!(bool)first["availableWhileActive"], "Dodge can be activated again while it is active");
            Fight(actor, hostile);
            RuleAttackWithWeapon during = Attack(hostile, actor, fist, 10, false, attacks);
            first["incomingAttackArmorClass"] = new JObject
            {
                ["beforeDodge"] = control.AttackRoll.TargetAC, ["duringDodge"] = during.AttackRoll.TargetAC,
                ["flatFootedBefore"] = control.AttackRoll.IsTargetFlatFooted, ["flatFootedDuring"] = during.AttackRoll.IsTargetFlatFooted
            };
            if (control.AttackRoll.IsTargetFlatFooted || during.AttackRoll.IsTargetFlatFooted)
                findings.Add("an incoming attack treated the gunslinger as flat-footed, so the dodge bonus could not be read from it");
            else
                Expect(during.AttackRoll.TargetAC == control.AttackRoll.TargetAC + 2, "an incoming attack read armor class " + during.AttackRoll.TargetAC + " during Dodge, " + control.AttackRoll.TargetAC + " before it");

            yield return Ended(blueprint, actor);
            double? lasted = Lasted(blueprint, actor, castAt);
            first["endedAfterGameSeconds"] = Seconds(lasted);
            first["armorClassAfterEnd"] = actor.Descriptor.Stats.AC.ModifiedValue;
            first["expiryGuardRemovals"] = Counter(DodgeGuard, "ExpiredRemovals") - guardBefore;
            first["buffRemovedNotices"] = Events("removed", blueprint, actor, castAt);
            first["bonusTurnedOn"] = Counter(DodgeBonus, "TurnedOn") - onBefore;
            first["bonusTurnedOff"] = Counter(DodgeBonus, "TurnedOff") - offBefore;
            Expect(OneRound(lasted), lasted.HasValue ? "Dodge lasted " + lasted + " s of game time, expected one round" : "Dodge did not end by itself");
            Expect((int)first["buffRemovedNotices"] == 1, "the game raised " + first["buffRemovedNotices"] + " buff-removed notices for Dodge, expected 1");
            Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase, "armor class is " + actor.Descriptor.Stats.AC.ModifiedValue + " after Dodge ended, " + armorClassBase + " before it");
            Expect((long)first["bonusTurnedOn"] == 1 && (long)first["bonusTurnedOff"] == 1, "the bonus was turned on " + first["bonusTurnedOn"] + " and off " + first["bonusTurnedOff"] + " times, expected once each");
            Fight(actor, hostile);
            RuleAttackWithWeapon after = Attack(hostile, actor, fist, 10, false, attacks);
            first["incomingAttackArmorClass"]["afterDodge"] = after.AttackRoll.TargetAC;

            // 2. An early end, then a new activation before the first one's deadline: nothing owed to the first
            //    activation may end the second. The check means something only if both activations really happened
            //    and the first one's own instance was really gone before the second; each is required first.
            var recast = new JObject();
            Record["recastBeforeEarlierDeadline"] = recast;
            guardBefore = Counter(DodgeGuard, "ExpiredRemovals");

            var earlierRow = new JObject();
            recast["earlierActivation"] = earlierRow;
            int gritBeforeEarlier = Grit(actor);
            int addedBeforeEarlier = Notices("added", blueprint, actor);
            double earlierCastAt = Now();
            command = Use(actor, ability, actor, earlierRow);
            yield return Finished(command);
            earlierRow.Merge(Used(command));
            Buff earlier = OnUnit(actor, blueprint);
            earlierRow["buffOnUnit"] = earlier != null;
            earlierRow["buffAddedNotices"] = Notices("added", blueprint, actor) - addedBeforeEarlier;
            earlierRow["gritSpent"] = gritBeforeEarlier - Grit(actor);
            bool earlierHappened = command.IsFinished && command.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success &&
                command.ExecutionProcess != null && command.ExecutionProcess.IsEnded && earlier != null &&
                (int)earlierRow["buffAddedNotices"] == 1 && gritBeforeEarlier - Grit(actor) == 1;
            earlierRow["completed"] = earlierHappened;
            Expect(earlierHappened, "the earlier activation of the recast check did not complete as required (command " + earlierRow["commandResult"] +
                ", delivery ended " + earlierRow["deliveryEnded"] + ", buff on unit " + earlierRow["buffOnUnit"] + ", notices " + earlierRow["buffAddedNotices"] +
                ", grit spent " + earlierRow["gritSpent"] + ")");

            yield return GameSeconds(2.0);
            var removalRow = new JObject();
            recast["earlyRemovalByFixture"] = removalRow;
            Buff beforeRemoval = OnUnit(actor, blueprint);
            bool sameAsEarlier = earlier != null && ReferenceEquals(beforeRemoval, earlier);
            int removedBeforeRemoval = Notices("removed", blueprint, actor);
            if (beforeRemoval != null) actor.Descriptor.Buffs.RemoveFact(beforeRemoval);
            bool earlierGone = earlier != null && !actor.Descriptor.Buffs.RawFacts.Contains(earlier) && OnUnit(actor, blueprint) == null;
            removalRow["afterGameSeconds"] = Math.Round(Now() - earlierCastAt, 2);
            removalRow["instanceOnUnitWasTheEarlierOne"] = sameAsEarlier;
            removalRow["earlierInstanceGone"] = earlierGone;
            removalRow["buffRemovedNotices"] = Notices("removed", blueprint, actor) - removedBeforeRemoval;
            removalRow["armorClassAfter"] = actor.Descriptor.Stats.AC.ModifiedValue;
            bool earlierRemoved = sameAsEarlier && earlierGone && (int)removalRow["buffRemovedNotices"] == 1 &&
                actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase;
            removalRow["verified"] = earlierRemoved;
            Expect(earlierRemoved, "the earlier activation's own instance was not verifiably removed before the later one (same instance " + sameAsEarlier +
                ", gone " + earlierGone + ", removed notices " + removalRow["buffRemovedNotices"] + ", armor class " + removalRow["armorClassAfter"] + ")");

            yield return GameSeconds(0.5);
            var laterRow = new JObject();
            recast["laterActivation"] = laterRow;
            double laterCastAt = Now();
            int gritBeforeLater = Grit(actor);
            int addedBeforeLater = Notices("added", blueprint, actor);
            command = Use(actor, ability, actor, laterRow);
            yield return Finished(command);
            laterRow.Merge(Used(command));
            Buff later = OnUnit(actor, blueprint);
            laterRow["castAfterEarlierGameSeconds"] = Math.Round(laterCastAt - earlierCastAt, 2);
            laterRow["buffOnUnit"] = later != null;
            laterRow["isANewInstance"] = later != null && !ReferenceEquals(later, earlier);
            laterRow["timeLeftSeconds"] = TimeLeft(later);
            laterRow["buffAddedNotices"] = Notices("added", blueprint, actor) - addedBeforeLater;
            laterRow["gritSpent"] = gritBeforeLater - Grit(actor);
            bool laterHappened = command.IsFinished && command.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success &&
                command.ExecutionProcess != null && command.ExecutionProcess.IsEnded && later != null && !ReferenceEquals(later, earlier) &&
                (int)laterRow["buffAddedNotices"] == 1 && gritBeforeLater - Grit(actor) == 1;
            laterRow["completed"] = laterHappened;
            Expect(laterHappened, "the later activation of the recast check did not complete as required (command " + laterRow["commandResult"] +
                ", delivery ended " + laterRow["deliveryEnded"] + ", buff on unit " + laterRow["buffOnUnit"] + ", new instance " + laterRow["isANewInstance"] +
                ", notices " + laterRow["buffAddedNotices"] + ", grit spent " + laterRow["gritSpent"] + ")");

            bool prerequisites = earlierHappened && earlierRemoved && laterHappened;
            recast["prerequisitesMet"] = prerequisites;
            if (!prerequisites)
            {
                recast["isolation"] = "not judged";
                findings.Add("the recast isolation check was not judged: an activation or the early removal it depends on is missing");
                if (OnUnit(actor, blueprint) != null) yield return Ended(blueprint, actor);
            }
            else
            {
                yield return Until("the earlier activation's deadline", () => Now() >= earlierCastAt + 6.6, 60);
                Buff atEarlierDeadline = OnUnit(actor, blueprint);
                recast["atEarlierDeadline"] = new JObject
                {
                    ["gameSecondsAfterEarlierCast"] = Math.Round(Now() - earlierCastAt, 2), ["laterStillOnUnit"] = atEarlierDeadline != null,
                    ["sameInstance"] = atEarlierDeadline != null && ReferenceEquals(atEarlierDeadline, later),
                    ["timeLeftSeconds"] = TimeLeft(atEarlierDeadline), ["armorClass"] = actor.Descriptor.Stats.AC.ModifiedValue,
                    ["expiryGuardRemovals"] = Counter(DodgeGuard, "ExpiredRemovals") - guardBefore
                };
                Expect(atEarlierDeadline != null && ReferenceEquals(atEarlierDeadline, later), "the second activation was gone when the first one's deadline passed");
                Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase + 2,
                    "armor class is " + actor.Descriptor.Stats.AC.ModifiedValue + " at the first deadline, expected the second activation's +2");
                yield return Ended(blueprint, actor);
                double? laterLasted = Lasted(blueprint, actor, laterCastAt);
                recast["laterEndedAfterGameSeconds"] = Seconds(laterLasted);
                recast["armorClassAfterEnd"] = actor.Descriptor.Stats.AC.ModifiedValue;
                recast["expiryGuardRemovals"] = Counter(DodgeGuard, "ExpiredRemovals") - guardBefore;
                recast["activeBonusModifiers"] = Counter(DodgeBonus, "ActiveModifiers");
                recast["isolation"] = "judged";
                Expect(OneRound(laterLasted), laterLasted.HasValue ? "the second activation lasted " + laterLasted + " s of game time, expected one round" : "the second activation did not end by itself");
                Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase,
                    "armor class is " + actor.Descriptor.Stats.AC.ModifiedValue + " after the second activation ended, " + armorClassBase + " before any");
            }

            // 3. With no grit the ability is refused before anything is spent or applied.
            int remaining = Grit(actor);
            if (remaining > 0) actor.Descriptor.Resources.Spend(Blueprint<BlueprintAbilityResource>("grit"), remaining);
            Record["withoutGrit"] = new JObject { ["grit"] = Grit(actor), ["available"] = Available(actor, ability), ["buffOnUnit"] = OnUnit(actor, blueprint) != null };
            Expect(!Available(actor, ability), "Dodge is available with no grit");
        }

        // ---- armed states: Deadeye, Up Close and Deadly, Steady Aim ----

        private IEnumerator<object> Armed()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            int gritAtArm = int.Parse(Id("gritAtArm"), CultureInfo.InvariantCulture);
            int gritAtShot = int.Parse(Id("gritAtShot"), CultureInfo.InvariantCulture);
            // "refusedWhileArmed" is "true" for an ability whose own logic refuses a second use while its state is up.
            bool refusedWhileArmed = Id("refusedWhileArmed") == "true";
            Watch(blueprint);
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Game.Instance.IsPaused = true;
            BlueprintArchetype archetype = ids.ContainsKey("archetype") ? Blueprint<BlueprintArchetype>("archetype") : null;
            UnitEntityData actor = Gunslinger("ArmedGunslinger", Near(3f, 3f), 1, 20, archetype);
            UnitEntityData hostile = SpawnHostile(actor, actor.Position + new Vector3(3f, 0f, 0f));
            ItemEntityWeapon firearm = Equip(actor, Firearm(Id("firearm")));
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            Record["firearm"] = firearm.Blueprint.name;
            Record["archetype"] = archetype == null ? null : archetype.name;
            var shots = new JArray();
            Record["shots"] = shots;
            yield return GameSeconds(0.5);

            // 1. Arm through the real ability, then fire one eligible shot.
            var consumed = new JObject();
            Record["armedThenShot"] = consumed;
            int gritBefore = Grit(actor);
            double armedAt = Now();
            UnitUseAbility command = Use(actor, ability, actor, consumed);
            yield return Finished(command);
            consumed.Merge(Used(command));
            Buff armed = OnUnit(actor, blueprint);
            consumed["gritBefore"] = gritBefore;
            consumed["gritAfterArming"] = Grit(actor);
            consumed["armedOnUnit"] = armed != null;
            consumed["timeLeftSeconds"] = TimeLeft(armed);
            consumed["buffAddedNotices"] = Events("added", blueprint, actor, armedAt);
            consumed["availableWhileArmed"] = Available(actor, ability);
            Expect(armed != null, blueprint.name + " is not on the gunslinger after the ability was used");
            Expect(Grit(actor) == gritBefore - gritAtArm, "arming changed grit from " + gritBefore + " to " + Grit(actor) + ", expected " + gritAtArm + " spent");
            Expect((int)consumed["buffAddedNotices"] == 1, "the game raised " + consumed["buffAddedNotices"] + " buff-added notices for " + blueprint.name + ", expected 1");
            if (refusedWhileArmed) Expect(!(bool)consumed["availableWhileArmed"], "the ability can be used again while armed");
            int gritBeforeShot = Grit(actor);
            RuleAttackWithWeapon shot = Attack(actor, hostile, firearm, 15, true, shots);
            consumed["shotHit"] = shot.AttackRoll.IsHit;
            consumed["armedAfterShot"] = OnUnit(actor, blueprint) != null;
            consumed["gritAfterShot"] = Grit(actor);
            consumed["buffRemovedNotices"] = Events("removed", blueprint, actor, armedAt);
            Expect(shot.AttackRoll.IsHit, "the eligible firearm shot did not hit");
            Expect(OnUnit(actor, blueprint) == null, blueprint.name + " was not consumed by the eligible firearm shot");
            Expect(Grit(actor) == gritBeforeShot - gritAtShot, "the shot changed grit from " + gritBeforeShot + " to " + Grit(actor) + ", expected " + gritAtShot + " spent");
            if (OnUnit(actor, blueprint) != null)
            {
                // Not consumed: let it run out so the next part starts from an unarmed gunslinger.
                yield return Ended(blueprint, actor);
                consumed["leftOverEndedAfterGameSeconds"] = Seconds(Lasted(blueprint, actor, armedAt));
            }

            yield return GameSeconds(1.0);

            // 2. Arm again and do not shoot: the state ends by itself, with no refund.
            var timedOut = new JObject();
            Record["armedThenLeft"] = timedOut;
            gritBefore = Grit(actor);
            armedAt = Now();
            command = Use(actor, ability, actor, timedOut);
            yield return Finished(command);
            timedOut.Merge(Used(command));
            timedOut["armedOnUnit"] = OnUnit(actor, blueprint) != null;
            timedOut["gritBefore"] = gritBefore;
            timedOut["gritAfterArming"] = Grit(actor);
            Expect(OnUnit(actor, blueprint) != null, blueprint.name + " is not on the gunslinger after the second use");
            yield return Ended(blueprint, actor);
            double? lasted = Lasted(blueprint, actor, armedAt);
            timedOut["endedAfterGameSeconds"] = Seconds(lasted);
            timedOut["gritAfterEnd"] = Grit(actor);
            timedOut["buffRemovedNotices"] = Events("removed", blueprint, actor, armedAt);
            Expect(OneRound(lasted), lasted.HasValue ? blueprint.name + " lasted " + lasted + " s of game time unused, expected one round" : blueprint.name + " did not end by itself");
            Expect(Grit(actor) == gritBefore - gritAtArm, "grit is " + Grit(actor) + " after the unused state ended, expected " + (gritBefore - gritAtArm) + " (no refund, no extra charge)");

            // 3. A shot after the state ended gets nothing from it and is charged nothing.
            int gritBeforeLate = Grit(actor);
            Attack(actor, hostile, firearm, 15, true, shots);
            Record["shotAfterEnd"] = new JObject { ["gritBefore"] = gritBeforeLate, ["gritAfter"] = Grit(actor), ["armedOnUnit"] = OnUnit(actor, blueprint) != null };
            Expect(Grit(actor) == gritBeforeLate, "a shot after the state ended changed grit from " + gritBeforeLate + " to " + Grit(actor));
        }

        // ---- Up Close and Deadly: damage, cost and consumption through the real route (REP-02) ----

        private const string RecoveryDiagnostics = "KingmakerGunslinger.Grit.FirearmGritRecoveryRuntimeDiagnostics";
        private const string UpCloseVerdict = "KingmakerGunslinger.RuntimeTesting.UpCloseAndDeadlyCaseVerdict";

        private static int RecoveryApplied() => Convert.ToInt32(ProductStatic(RecoveryDiagnostics, "CriticalApplied"), CultureInfo.InvariantCulture) +
            Convert.ToInt32(ProductStatic(RecoveryDiagnostics, "KillingBlowApplied"), CultureInfo.InvariantCulture);

        /// <summary>
        /// Recovery since the mark. None applied anywhere is a valid zero. Any applied recovery is unknown for this
        /// actor: the recovery diagnostics are global and do not name the unit they restored.
        /// </summary>
        private static void RestoredSince(int mark, JObject observation)
        {
            int applied = RecoveryApplied() - mark;
            observation["recoveryAppliedAnywhere"] = applied;
            observation["gritRestored"] = applied == 0 ? (JToken)0 : JValue.CreateNull();
            observation["gritRestoredAttribution"] = applied == 0 ? "none-applied" : "unattributed";
        }

        /// <summary>
        /// The product's recovery policy re-evaluated on the inputs read when the roll resolved: what the critical
        /// clause would decide for this actor. A reading, not the runtime's own record.
        /// </summary>
        private static JObject CriticalRecoveryDecision(RuleAttackRoll roll, JObject row)
        {
            var inputs = new JObject();
            try
            {
                bool exact = (bool)Member(Product("KingmakerGunslinger.Diagnostics.FirearmMarkerLookup").GetMethod("ReadFromRuleEvent", Any,
                    null, new[] { typeof(RuleAttackRoll) }, null).Invoke(null, new object[] { roll }), "IsExactFirearm");
                bool qualifying = roll.IsCriticalConfirmed;
                bool initiatorInCombat = (bool)row["initiatorInCombat"], targetInCombat = (bool)row["targetInCombat"],
                    helpless = (bool)row["targetHelpless"];
                int targetLevel = Math.Max(0, (int)row["targetCharacterLevel"]), level = (int)row["initiatorCharacterLevel"];
                inputs["qualifyingOutcome"] = qualifying;
                inputs["exactFirearm"] = exact;
                inputs["initiatorInCombat"] = initiatorInCombat;
                inputs["targetHelplessOrNotInCombat"] = helpless || !targetInCombat;
                inputs["targetHitDice"] = targetLevel;
                inputs["characterLevel"] = level;
                Type kind = Product("KingmakerGunslinger.Grit.GritRecoveryEventKind");
                Type requestType = Product("KingmakerGunslinger.Grit.GritRecoveryRequest");
                object request = requestType.GetConstructors(Any).Single(constructor => constructor.GetParameters().Length == 8).Invoke(new object[]
                    { Enum.Parse(kind, "ConfirmedCritical"), qualifying, exact, initiatorInCombat, true, helpless || !targetInCombat, targetLevel, level });
                object service = Activator.CreateInstance(Product("KingmakerGunslinger.Grit.GritRecoveryService"), true);
                object decision = service.GetType().GetMethod("Evaluate", Any).Invoke(service, new[] { request });
                inputs["policyDecision"] = Member(decision, "Status").ToString();
            }
            catch (Exception exception)
            {
                inputs["policyDecision"] = "not readable: " + exception.GetType().Name + ": " + exception.Message;
            }
            return inputs;
        }

        private static JObject UpCloseExpectation(string outcome, string damage, int dice, int charge, bool consume, bool armed = true)
        {
            return new JObject { ["outcome"] = outcome, ["damage"] = damage, ["dice"] = dice, ["charge"] = charge, ["consume"] = consume,
                ["armed"] = armed, ["completedNonMisfire"] = true };
        }

        /// <summary>
        /// One shot through the attack command, armed or not, observed for the product's case evaluator: the command's
        /// own roll, the deed's damage event apart from the weapon's, grit with recovery separated, hit points, and
        /// the exact armed instance.
        /// </summary>
        private IEnumerable<object> UpCloseShot(string name, UnitEntityData actor, UnitEntityData hostile, ItemEntityWeapon pistol,
            BlueprintAbility ability, BlueprintBuff blueprint, bool arm, int natural, int gritAtShot, JObject expectation, JObject cases)
        {
            var record = new JObject { ["armedThroughTheAbility"] = arm, ["requestedNatural"] = natural };
            cases[name] = record;
            Buff instance = null;
            if (arm)
            {
                var arming = new JObject();
                record["arming"] = arming;
                foreach (object wait in Arm(actor, ability, blueprint, arming)) yield return wait;
                instance = OnUnit(actor, blueprint);
            }

            BlueprintAbilityResource gritResource = Blueprint<BlueprintAbilityResource>("grit");
            int current = Grit(actor);
            if (current > gritAtShot) actor.Descriptor.Resources.Spend(gritResource, current - gritAtShot);
            // The actor's real armed state, read before the order, whatever this case intended.
            Buff presentBefore = OnUnit(actor, blueprint);
            int armedInstancesBefore = actor.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(candidate => ReferenceEquals(candidate.Blueprint, blueprint));
            record["armedBeforeShot"] = presentBefore != null;
            bool identified = instance != null && actor.Descriptor.Buffs.RawFacts.Contains(instance);
            if (!arm) Expect(presentBefore == null, name + ": an armed instance was on the actor before an unarmed shot");
            else Expect(armedInstancesBefore == 1 && ReferenceEquals(presentBefore, instance),
                name + ": " + armedInstancesBefore + " armed instances before the shot, expected exactly the one the ability created");
            double? deadline = identified && !instance.IsPermanent ? Math.Round(Now() + instance.TimeLeft.TotalSeconds, 3) : (double?)null;
            observer.WatchedInstance = identified ? instance : null;
            observer.WatchedRemovalSequence = null;
            observer.WatchedRemovalGameSeconds = null;
            observer.OtherInstanceRemovals = 0;
            int shotsBefore = observer.Shots.Count;
            int damageBefore = observer.Damage.Count;
            int recoveryMark = RecoveryApplied();
            int ignoredMark = Convert.ToInt32(ProductStatic(RecoveryDiagnostics, "Ignored"), CultureInfo.InvariantCulture);
            int gritBefore = Grit(actor);
            var shot = new JObject();
            record["shot"] = shot;
            foreach (object wait in Shoot(actor, hostile, pistol, natural, shot)) yield return wait;
            // The weapon's own damage arrives with its projectile, after the roll; the deed's packet comes first.
            yield return GameSeconds(1.0);
            JObject roll = shot["roll"] as JObject;
            JArray rows = new JArray(observer.Damage.Skip(damageBefore).Where(token => token["fromShooter"] != null && (bool)token["fromShooter"]).ToArray());
            JArray deed = new JArray(rows.Where(token => token["deedShape"] != null && (bool)token["deedShape"]).Select(token => new JObject
            {
                ["kind"] = token["packetKind"], ["diceRolls"] = token["diceRolls"], ["diceSides"] = token["diceSides"], ["bonus"] = token["bonus"],
                ["criticalModifier"] = token["criticalModifier"], ["rolled"] = token["rolled"], ["final"] = token["final"], ["applied"] = token["applied"]
            }).ToArray());
            record["weaponDamage"] = new JArray(rows.Where(token => token["deedShape"] == null || !(bool)token["deedShape"]).ToArray());
            RuleAttackRoll rollRule = observer.Shots.Count > shotsBefore ? observer.Shots[shotsBefore].Key : null;
            JToken deedRow = rows.FirstOrDefault(token => token["deedShape"] != null && (bool)token["deedShape"]);
            var armedInstance = new JObject
            {
                ["identified"] = identified,
                ["presentBeforeShot"] = presentBefore != null,
                ["armedInstancesBeforeShot"] = armedInstancesBefore,
                ["instanceBeforeShotIsTheArmedOne"] = instance != null && ReferenceEquals(presentBefore, instance),
                ["deliveryStartSequence"] = roll == null ? null : roll["sequence"],
                ["deedDamageSequence"] = deedRow == null ? null : deedRow["sequence"],
                ["deliveryEndSequence"] = JValue.CreateNull(),
                ["removalSequence"] = observer.WatchedRemovalSequence.HasValue ? (JToken)observer.WatchedRemovalSequence.Value : JValue.CreateNull(),
                ["removalGameSeconds"] = observer.WatchedRemovalGameSeconds.HasValue ? (JToken)observer.WatchedRemovalGameSeconds.Value : JValue.CreateNull(),
                ["expiryDeadlineGameSeconds"] = deadline.HasValue ? (JToken)deadline.Value : JValue.CreateNull(),
                ["instanceOnUnitAtDeedDamage"] = deedRow == null ? null : deedRow["watchedInstanceOnUnitAtThisEvent"],
                ["otherInstanceRemovals"] = observer.OtherInstanceRemovals,
                ["absentAtFinalRead"] = identified ? (JToken)!actor.Descriptor.Buffs.RawFacts.Contains(instance) : JValue.CreateNull()
            };
            observer.WatchedInstance = null;
            string missRollJson = rollRule == null || rollRule.RuleAttackWithWeapon == null ? null :
                (string)Product("KingmakerGunslinger.Archetypes.UpCloseAndDeadlyDeliveryRecords").GetMethod("MissRollJson", Any)
                    .Invoke(null, new object[] { rollRule.RuleAttackWithWeapon, actor.UniqueId });
            if (rollRule != null && roll != null && rollRule.IsCriticalConfirmed) record["criticalRecoveryInputs"] = CriticalRecoveryDecision(rollRule, roll);
            var observation = new JObject
            {
                ["hit"] = roll == null ? null : roll["hit"],
                ["criticalConfirmed"] = roll == null ? null : roll["criticalConfirmed"],
                ["criticalSource"] = roll == null ? null : (JToken)"engine",
                ["completedNonMisfire"] = roll == null ? null : roll["completedWithoutMisfire"],
                ["precisionImmune"] = roll == null ? null : roll["precisionImmune"],
                ["deedPackets"] = deed,
                ["missRoll"] = missRollJson == null ? JValue.CreateNull() : (JToken)JObject.Parse(missRollJson),
                ["gritBefore"] = gritBefore, ["gritAfter"] = Grit(actor),
                ["recoveryIgnored"] = Convert.ToInt32(ProductStatic(RecoveryDiagnostics, "Ignored"), CultureInfo.InvariantCulture) - ignoredMark,
                ["armedInstance"] = armedInstance,
                ["attackRollsResolved"] = shot["attackRollsResolved"],
                ["rollIsTheCommandsOwn"] = shot["rollIsTheCommandsOwn"],
                ["targetHitPointsLeft"] = hostile.HPLeft, ["targetDead"] = hostile.Descriptor.State.IsDead
            };
            RestoredSince(recoveryMark, observation);
            record["observation"] = observation;
            string json = (string)Product(UpCloseVerdict).GetMethod("EvaluateJson", Any).Invoke(null, new object[] { expectation.ToString(), observation.ToString() });
            JObject verdict = JObject.Parse(json);
            record["expectation"] = expectation;
            record["verdict"] = verdict;
            foreach (string part in new[] { "outcome", "damage", "cost", "consumption" })
                Expect((bool)verdict[part]["pass"], name + " " + part + ": expected " + verdict[part]["expected"] + ", observed " + verdict[part]["observed"]);
            Expect(shot["attackRollsResolved"] != null && (int)shot["attackRollsResolved"] == 1, name + ": " + shot["attackRollsResolved"] + " attack rolls, expected exactly 1");
            Expect(shot["rollIsTheCommandsOwn"] != null && (bool)shot["rollIsTheCommandsOwn"], name + ": the observed roll is not the attack command's own");
            Expect(!hostile.Descriptor.State.IsDead && hostile.HPLeft > 0, name + ": the target did not survive the shot");
        }

        private IEnumerator<object> UpCloseDamage()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            BlueprintArchetype archetype = Blueprint<BlueprintArchetype>("archetype");
            Watch(blueprint);
            observer.ArmedState = blueprint;
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Game.Instance.IsPaused = true;

            Vector3 from, to;
            bool clearOfUnits = ClearLine(3.0, true, out from, out to);
            if (!clearOfUnits && !ClearLine(3.0, false, out from, out to)) throw new InvalidOperationException("no straight walkable line of 3 m was found near the main character");
            UnitEntityData actor = Gunslinger("UpClosePistolero", from, 1, 20, archetype);
            UnitEntityData hostile = SpawnHostile(actor, to);
            // Hit points to spare, so that no shot is a killing blow; no movement; nobody acts for itself.
            hostile.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            hostile.Descriptor.State.AddCondition(UnitCondition.CantMove);
            foreach (UnitEntityData unit in new[] { actor, hostile }) unit.IsBrainActive = false;
            observer.Shooters.Add(actor);
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            // A high attack bonus so the requested naturals hit and a threat confirms; the engine still makes each roll.
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            int level = actor.Descriptor.Progression.GetClassLevel(Blueprint<BlueprintCharacterClass>("class"));
            int dice = Convert.ToInt32(Product("KingmakerGunslinger.Rules.UpCloseAndDeadlyPolicy").GetMethod("DiceAtLevel", Any).Invoke(null, new object[] { level }), CultureInfo.InvariantCulture);
            Record["fixture"] = new JObject
            {
                ["archetype"] = archetype.name, ["gunslingerLevel"] = level, ["deedDice"] = dice,
                ["abilityGrantedByProgression"] = actor.Descriptor.Abilities.GetAbility(ability) != null,
                ["firearm"] = pistol.Blueprint.name, ["firearmCriticalEdge"] = pistol.Blueprint.CriticalRollEdge,
                ["firearmCriticalMultiplier"] = pistol.Blueprint.CriticalModifier.ToString(),
                ["targetSpotClearOfOtherUnits"] = clearOfUnits, ["distanceFeetAtStart"] = Math.Round(actor.DistanceTo(hostile) * FeetPerMeter, 2),
                ["targetHitPoints"] = hostile.HPLeft, ["targetArmorClass"] = hostile.Stats.AC.ModifiedValue, ["grit"] = Grit(actor),
                ["gritMaximum"] = Blueprint<BlueprintAbilityResource>("grit").GetMaxAmount(actor.Descriptor)
            };
            Expect(actor.Descriptor.Abilities.GetAbility(ability) != null, "the Pistolero's progression did not grant " + ability.name);
            var cases = new JObject();
            Record["cases"] = cases;
            yield return GameSeconds(0.5);

            // 1. An ordinary hit with the deed armed.
            foreach (object wait in UpCloseShot("ordinaryHit", actor, hostile, pistol, ability, blueprint, true, 15, 5,
                UpCloseExpectation("hit", "full", dice, 1, true), cases)) yield return wait;

            // 2. An engine-confirmed critical with the deed armed, below the grit cap so that critical recovery can show.
            foreach (object wait in UpCloseShot("confirmedCritical", actor, hostile, pistol, ability, blueprint, true, 20, 3,
                UpCloseExpectation("critical", "full", dice, 1, true), cases)) yield return wait;

            // 3. A non-misfire miss with the deed armed.
            // Deflection: the shot is resolved against touch armor class, which ignores natural armor.
            var armour = hostile.Descriptor.Stats.AC.AddModifier(500, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Deflection);
            try
            {
                foreach (object wait in UpCloseShot("miss", actor, hostile, pistol, ability, blueprint, true, 10, 5,
                    UpCloseExpectation("miss", "half", dice, 1, true), cases)) yield return wait;
            }
            finally { armour.Remove(); }

            // 4. A following unarmed shot: no packet and no charge.
            foreach (object wait in UpCloseShot("unarmedAfter", actor, hostile, pistol, ability, blueprint, false, 15, 5,
                UpCloseExpectation("hit", "none", dice, 0, false, false), cases)) yield return wait;

            // 5. Armed, an attack order cancelled before it can start, then the state left to expire.
            var cancelled = new JObject();
            cases["cancelledBeforeDischarge"] = cancelled;
            var arming = new JObject();
            cancelled["arming"] = arming;
            foreach (object wait in Arm(actor, ability, blueprint, arming)) yield return wait;
            Buff instance = OnUnit(actor, blueprint);
            double armedAt = Now();
            int gritBeforeOrder = Grit(actor);
            int shotsBefore = observer.Shots.Count, damageBefore = observer.Damage.Count;
            LoadRound(pistol);
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.Commands.InterruptAll(true);
            var order = new UnitAttack(hostile);
            order.IgnoreCooldown(null);
            actor.Commands.Run(order);
            cancelled["orderTakenByTheUnit"] = actor.Commands.Raw.Any(queued => ReferenceEquals(queued, order));
            actor.Commands.InterruptAll(true);
            cancelled["orderStarted"] = order.IsStarted;
            cancelled["orderActed"] = order.IsActed;
            cancelled["orderResult"] = order.Result.ToString();
            yield return GameSeconds(1.0);
            cancelled["attackRollsResolved"] = observer.Shots.Count - shotsBefore;
            cancelled["deedOrWeaponDamageEvents"] = observer.Damage.Count - damageBefore;
            cancelled["damageEventsInWindow"] = new JArray(observer.Damage.Skip(damageBefore).ToArray());
            cancelled["deedPacketsFromShooterInWindow"] = observer.Damage.Skip(damageBefore).Count(token =>
                token["fromShooter"] != null && (bool)token["fromShooter"] && token["deedShape"] != null && (bool)token["deedShape"]);
            cancelled["armedInstanceRetainedAfterCancel"] = instance != null && actor.Descriptor.Buffs.RawFacts.Contains(instance);
            cancelled["gritBeforeOrder"] = gritBeforeOrder;
            cancelled["gritAfterCancel"] = Grit(actor);
            Expect(instance != null, "cancellation case: the state was not armed");
            yield return Ended(blueprint, actor);
            double? lasted = Lasted(blueprint, actor, armedAt);
            cancelled["endedAfterGameSeconds"] = Seconds(lasted);
            cancelled["gritAfterExpiry"] = Grit(actor);
            string cancellationJson = (string)Product(UpCloseVerdict).GetMethod("EvaluateCancellationJson", Any).Invoke(null, new object[] { cancelled.ToString() });
            JObject cancellationVerdict = JObject.Parse(cancellationJson);
            cancelled["verdict"] = cancellationVerdict;
            foreach (string part in new[] { "prerequisite", "noShot", "retention", "cost", "expiry" })
                Expect((bool)cancellationVerdict[part]["pass"], "cancellation " + part + ": expected " + cancellationVerdict[part]["expected"] +
                    ", observed " + cancellationVerdict[part]["observed"]);
        }

        // ---- Deadeye: the flat arming cost and the armed-state contract (POL-02) ----

        /// <summary>Arms Deadeye through the registered ability and records the grit and the exact instance.</summary>
        private IEnumerable<object> DeadeyeArm(UnitEntityData actor, BlueprintAbility ability, BlueprintBuff blueprint, JObject record)
        {
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            actor.CombatState.Cooldown.SwiftAction = 0f;
            int before = Grit(actor);
            record["availableBeforeUse"] = Available(actor, ability);
            UnitUseAbility command = Use(actor, ability, actor, record);
            yield return Finished(command);
            record.Merge(Used(command));
            record["gritBefore"] = before;
            record["gritAfter"] = Grit(actor);
            record["armedOnUnit"] = OnUnit(actor, blueprint) != null;
        }

        private IEnumerator<object> DeadeyeCost()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            BlueprintAbilityResource gritResource = Blueprint<BlueprintAbilityResource>("grit");
            Watch(blueprint);
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Game.Instance.IsPaused = true;
            Vector3 from, to;
            bool clearOfUnits = ClearLine(45d / FeetPerMeter, true, out from, out to);
            if (!clearOfUnits && !ClearLine(45d / FeetPerMeter, false, out from, out to)) throw new InvalidOperationException("no straight walkable line of 45 ft was found near the main character");
            UnitEntityData actor = Gunslinger("DeadeyeGunslinger", from, 1, 20);
            UnitEntityData far = SpawnHostile(actor, to);
            UnitEntityData near = SpawnHostile(actor, from + (to - from).normalized * 2.5f + Vector3.Cross(Vector3.up, (to - from).normalized) * 1.5f);
            foreach (UnitEntityData unit in new[] { far, near })
            {
                unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
                unit.IsBrainActive = false;
            }
            // Ordinary AC eight above touch on the far target, so the selected AC is identifiable.
            far.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.NaturalArmor);
            actor.IsBrainActive = false;
            observer.Shooters.Add(actor);
            observer.ArmedState = blueprint;
            ItemEntityWeapon musket = Equip(actor, Firearm("Musket"));
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            Record["fixture"] = new JObject
            {
                ["firearm"] = musket.Blueprint.name, ["firearmRangeFeet"] = musket.Blueprint.Type.AttackRange.Value,
                ["farDistanceFeet"] = Math.Round(actor.DistanceTo(far) * FeetPerMeter, 2),
                ["nearDistanceFeet"] = Math.Round(actor.DistanceTo(near) * FeetPerMeter, 2),
                ["targetSpotClearOfOtherUnits"] = clearOfUnits, ["gritMaximum"] = gritResource.GetMaxAmount(actor.Descriptor),
                ["abilityGranted"] = actor.Descriptor.Abilities.GetAbility(ability) != null
            };
            Expect(actor.Descriptor.Abilities.GetAbility(ability) != null, "the Gunslinger was not granted Deadeye");
            yield return GameSeconds(0.5);

            // 1. Refused before commit: no grit, nothing spent, nothing armed.
            var refused = new JObject();
            Record["refusedWithoutGrit"] = refused;
            actor.Descriptor.Resources.Spend(gritResource, Grit(actor));
            foreach (object wait in DeadeyeArm(actor, ability, blueprint, refused)) yield return wait;
            Expect(!(bool)refused["availableBeforeUse"], "Deadeye reported available with no grit");
            Expect(!(bool)refused["armedOnUnit"] && (int)refused["gritAfter"] == 0, "a refused activation armed or changed grit: " + refused.ToString(Newtonsoft.Json.Formatting.None));

            // 2. Activation spends one grit once; an armed shot beyond the first increment that hits uses touch AC and spends nothing.
            actor.Descriptor.Resources.Restore(gritResource, 3);
            var hit = new JObject();
            Record["armedHitBeyondFirstIncrement"] = hit;
            foreach (object wait in DeadeyeArm(actor, ability, blueprint, hit)) yield return wait;
            Expect((bool)hit["armedOnUnit"] && (int)hit["gritBefore"] - (int)hit["gritAfter"] == 1, "activation did not spend exactly one grit and arm: " + hit.ToString(Newtonsoft.Json.Formatting.None));
            Buff instance = OnUnit(actor, blueprint);
            int gritAtShot = Grit(actor);
            var hitShot = new JObject();
            hit["shot"] = hitShot;
            foreach (object wait in Shoot(actor, far, musket, 19, hitShot)) yield return wait;
            hit["exactInstanceRemoved"] = instance != null && !actor.Descriptor.Buffs.RawFacts.Contains(instance);
            hit["gritAfterShot"] = Grit(actor);
            JObject roll = hitShot["roll"] as JObject;
            Expect(roll != null && (bool)roll["hit"] && (string)roll["selected"] == "touch" && (double)roll["distanceFeet"] > 40d,
                "the armed shot beyond the first increment did not hit against touch AC: " + (roll == null ? "no roll" : roll.ToString(Newtonsoft.Json.Formatting.None)));
            Expect((bool)hit["exactInstanceRemoved"] && Grit(actor) == gritAtShot, "the hit did not consume the state or spent grit: " + hit.ToString(Newtonsoft.Json.Formatting.None));

            // 3. An armed shot beyond the first increment that misses: consumed, no second debit.
            var miss = new JObject();
            Record["armedMissBeyondFirstIncrement"] = miss;
            foreach (object wait in DeadeyeArm(actor, ability, blueprint, miss)) yield return wait;
            instance = OnUnit(actor, blueprint);
            gritAtShot = Grit(actor);
            var armour = far.Descriptor.Stats.AC.AddModifier(500, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Deflection);
            var missShot = new JObject();
            miss["shot"] = missShot;
            try { foreach (object wait in Shoot(actor, far, musket, 10, missShot)) yield return wait; }
            finally { armour.Remove(); }
            miss["exactInstanceRemoved"] = instance != null && !actor.Descriptor.Buffs.RawFacts.Contains(instance);
            miss["gritAfterShot"] = Grit(actor);
            roll = missShot["roll"] as JObject;
            Expect((int)miss["gritBefore"] - (int)miss["gritAfter"] == 1, "the second activation did not spend exactly one grit");
            Expect(roll != null && !(bool)roll["hit"] && (bool)roll["completedWithoutMisfire"], "the armed shot did not miss cleanly: " + (roll == null ? "no roll" : roll.ToString(Newtonsoft.Json.Formatting.None)));
            Expect((bool)miss["exactInstanceRemoved"] && Grit(actor) == gritAtShot, "the miss did not consume the state or spent grit: " + miss.ToString(Newtonsoft.Json.Formatting.None));

            // 4. A first-increment shot: consumed by the eligible firearm shot, no touch-AC benefit, no debit.
            actor.Descriptor.Resources.Restore(gritResource, 3);
            var nearCase = new JObject();
            Record["armedShotWithinFirstIncrement"] = nearCase;
            foreach (object wait in DeadeyeArm(actor, ability, blueprint, nearCase)) yield return wait;
            instance = OnUnit(actor, blueprint);
            gritAtShot = Grit(actor);
            near.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.NaturalArmor);
            var nearShot = new JObject();
            nearCase["shot"] = nearShot;
            foreach (object wait in Shoot(actor, near, musket, 19, nearShot)) yield return wait;
            nearCase["exactInstanceRemoved"] = instance != null && !actor.Descriptor.Buffs.RawFacts.Contains(instance);
            nearCase["gritAfterShot"] = Grit(actor);
            roll = nearShot["roll"] as JObject;
            Expect(roll != null && (double)roll["distanceFeet"] <= 40d, "the near shot was not within the first increment: " + (roll == null ? "no roll" : roll.ToString(Newtonsoft.Json.Formatting.None)));
            Expect((bool)nearCase["exactInstanceRemoved"] && Grit(actor) == gritAtShot, "the first-increment shot did not consume the state or spent grit: " + nearCase.ToString(Newtonsoft.Json.Formatting.None));

            // 5. Armed, then an attack order cancelled before it starts: kept, no refund; then its unaided end, no refund.
            var cancelled = new JObject();
            Record["armedThenCancelledAttack"] = cancelled;
            foreach (object wait in DeadeyeArm(actor, ability, blueprint, cancelled)) yield return wait;
            instance = OnUnit(actor, blueprint);
            double armedAt = Now();
            int paid = Grit(actor);
            int shotsBefore = observer.Shots.Count;
            LoadRound(musket);
            actor.Commands.InterruptAll(true);
            var order = new UnitAttack(far);
            order.IgnoreCooldown(null);
            actor.Commands.Run(order);
            cancelled["orderTakenByTheUnit"] = actor.Commands.Raw.Any(queued => ReferenceEquals(queued, order));
            actor.Commands.InterruptAll(true);
            cancelled["orderStarted"] = order.IsStarted;
            cancelled["orderActed"] = order.IsActed;
            cancelled["orderResult"] = order.Result.ToString();
            yield return GameSeconds(1.0);
            cancelled["attackRollsResolved"] = observer.Shots.Count - shotsBefore;
            cancelled["retainedAfterCancel"] = instance != null && actor.Descriptor.Buffs.RawFacts.Contains(instance);
            cancelled["gritAfterCancel"] = Grit(actor);
            yield return Ended(blueprint, actor);
            double? lasted = Lasted(blueprint, actor, armedAt);
            cancelled["endedAfterGameSeconds"] = Seconds(lasted);
            cancelled["gritAfterExpiry"] = Grit(actor);
            Expect((bool)cancelled["orderTakenByTheUnit"] && !(bool)cancelled["orderStarted"] && !(bool)cancelled["orderActed"] &&
                (string)cancelled["orderResult"] == "Interrupt", "cancellation prerequisite not met: " + cancelled.ToString(Newtonsoft.Json.Formatting.None));
            Expect((int)cancelled["attackRollsResolved"] == 0 && (bool)cancelled["retainedAfterCancel"] && (int)cancelled["gritAfterCancel"] == paid,
                "the cancelled attack consumed the state or refunded grit: " + cancelled.ToString(Newtonsoft.Json.Formatting.None));
            Expect(OneRound(lasted) && (int)cancelled["gritAfterExpiry"] == paid, "the unused state did not end after one round without a refund: " + cancelled.ToString(Newtonsoft.Json.Formatting.None));
        }

        // ---- Steady Aim: the range of the next two-handed shot ----

        private const double FeetPerMeter = 1d / 0.3048d;

        /// <summary>
        /// A spot for the shooter and one for the target the given distance away, joined by a straight walkable line, so
        /// that the attack command has both a clear line of fire and room to close to its weapon's range.
        /// </summary>
        private bool ClearLine(double meters, bool clearOfUnits, out Vector3 from, out Vector3 to)
        {
            Vector3 main = Game.Instance.Player.MainCharacter.Value.Position;
            foreach (Vector3 offset in new[] { new Vector3(3f, 0f, 3f), new Vector3(-3f, 0f, 3f), new Vector3(3f, 0f, -3f), new Vector3(-3f, 0f, -3f), Vector3.zero })
            {
                Vector3 start = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(main + offset).clampedPosition;
                if (!Kingmaker.View.ObstacleAnalyzer.IsPointInsideNavMesh(start)) continue;
                for (int step = 0; step < 24; step++)
                {
                    double angle = step * Math.PI / 12d;
                    Vector3 end = start + new Vector3((float)(Math.Cos(angle) * meters), 0f, (float)(Math.Sin(angle) * meters));
                    Vector3 reached = Kingmaker.View.ObstacleAnalyzer.TraceAlongNavmesh(start, end);
                    if (new Vector2(reached.x - end.x, reached.z - end.z).magnitude > 0.05f) continue;
                    // Nobody from the save within 20 ft of the target's spot: a bystander next to the target would
                    // engage it once the fight starts, and the game then takes 4 off every shot into that melee.
                    if (clearOfUnits && Game.Instance.State.Units.Any(unit => unit != null && unit.DistanceTo(reached) < 6.1f)) continue;
                    from = start;
                    to = reached;
                    return true;
                }
            }

            from = to = Vector3.zero;
            return false;
        }

        private void QueueNatural(int natural)
        {
            Product(Misfires).GetMethod("QueueForcedNaturalRoll", Any).Invoke(null, new object[] { natural });
            observer.NextSeed = Seed(natural);
        }

        private void CancelNatural()
        {
            Product(Misfires).GetMethod("CancelForcedNaturalRoll", Any).Invoke(null, null);
            observer.NextSeed = null;
        }

        /// <summary>
        /// One shot through the game's own attack command: the unit is told to attack, closes to its weapon's range if
        /// it has to, plays the attack and the command triggers the weapon attack rule. The firearm is given one loaded
        /// round first, and the natural roll is fixed as the roll starts.
        /// </summary>
        private IEnumerable<object> Shoot(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon, int natural, JObject record,
            bool firearm = true, Action sampleFrame = null, double? observeNoRollGameSeconds = null, bool singleAttack = false)
        {
            target.Descriptor.Damage = 0;
            if (firearm)
            {
                LoadRound(weapon);
                QueueNatural(natural);
            }
            else observer.NextSeed = Seed(natural);
            shooter.CombatState.Cooldown.StandardAction = 0f;
            shooter.CombatState.Cooldown.MoveAction = 0f;
            shooter.CombatState.Cooldown.SwiftAction = 0f;
            shooter.Commands.InterruptAll(true);
            int before = observer.Shots.Count;
            int gritBefore = Grit(shooter);
            var command = new UnitAttack(target);
            if (singleAttack) command.IsSingleAttack = true;
            command.IgnoreCooldown(null);
            record["through"] = "attack command";
            record["requestedNatural"] = natural;
            record["distanceFeetWhenOrdered"] = Math.Round(shooter.DistanceTo(target) * FeetPerMeter, 2);
            shooter.Commands.Run(command);
            record["commandTakenByTheUnit"] = shooter.Commands.Raw.Any(queued => ReferenceEquals(queued, command));
            double observationDeadline = Now() + (observeNoRollGameSeconds ?? double.PositiveInfinity);
            yield return Until("the attack command to resolve an attack roll or reach its observation boundary", () =>
            {
                sampleFrame?.Invoke();
                return observer.Shots.Count > before ||
                    (observeNoRollGameSeconds.HasValue && (command.IsFinished || Now() >= observationDeadline));
            }, 25);
            CancelNatural();
            bool resolved = observer.Shots.Count > before;
            // The command is left to end by itself. An attack command still in the unit's slot absorbs the next attack
            // order instead of being replaced by it, and that order then never runs.
            double rolledAt = Now();
            if (resolved || !observeNoRollGameSeconds.HasValue)
            {
                yield return Until("the attack command to end", () =>
                {
                    sampleFrame?.Invoke();
                    return command.IsFinished || Now() >= rolledAt + 5d;
                }, 60);
            }
            if (observeNoRollGameSeconds.HasValue)
            {
                record["boundedWithoutRoll"] = !resolved;
                record["noRollObservationLimitGameSeconds"] = observeNoRollGameSeconds.Value;
                record["distanceFeetWhenObservationEnded"] = Math.Round(shooter.DistanceTo(target) * FeetPerMeter, 2);
            }
            record["commandStarted"] = command.IsStarted;
            record["commandActed"] = command.IsActed;
            record["commandFinished"] = command.IsFinished;
            record["commandEndedAfterGameSeconds"] = Math.Round(Now() - rolledAt, 2);
            record["commandResult"] = command.Result.ToString();
            record["attackRollsResolved"] = observer.Shots.Count - before;
            record["gritBefore"] = gritBefore;
            record["gritAfter"] = Grit(shooter);
            if (observer.Shots.Count > before)
            {
                KeyValuePair<RuleAttackRoll, JObject> shot = observer.Shots[before];
                record["rollIsTheCommandsOwn"] = command.LastAttackRule != null && ReferenceEquals(command.LastAttackRule.AttackRoll, shot.Key);
                record["roll"] = shot.Value;
            }

            observeSteadyAimBeforeAttackCleanup?.Invoke();
            shooter.Commands.InterruptAll(true);
            double interruptedAt = Now();
            yield return Until("the unit's attack slot to clear", () => !shooter.Commands.Raw.Any(queued => queued is UnitAttack && !queued.IsFinished) || Now() >= interruptedAt + 2d, 30);
        }

        /// <summary>The same shot through the weapon attack rule alone, for the cases that must resolve at once.</summary>
        private JObject ShootByRule(UnitEntityData shooter, UnitEntityData target, ItemEntityWeapon weapon, int natural, JObject record)
        {
            int before = observer.Shots.Count;
            int gritBefore = Grit(shooter);
            record["through"] = "weapon attack rule";
            record["requestedNatural"] = natural;
            target.Descriptor.Damage = 0;
            LoadRound(weapon);
            QueueNatural(natural);
            try { Rulebook.Trigger(new RuleAttackWithWeapon(shooter, target, weapon, 0)); }
            finally { CancelNatural(); }
            record["attackRollsResolved"] = observer.Shots.Count - before;
            record["gritBefore"] = gritBefore;
            record["gritAfter"] = Grit(shooter);
            if (observer.Shots.Count > before) record["roll"] = observer.Shots[before].Value;
            return record;
        }

        /// <summary>What a recorded shot must show: which armor class it was resolved against, and the range bonus it carried.</summary>
        private void ExpectShot(string name, JObject record, string selected, int bonusFeet, bool? hit)
        {
            JObject roll = record["roll"] as JObject;
            if (roll == null)
            {
                findings.Add(name + ": no attack roll was resolved");
                return;
            }

            double feet = (double)roll["distanceFeet"];
            Expect((int)record["attackRollsResolved"] == 1, name + ": " + record["attackRollsResolved"] + " attack rolls were resolved, expected 1");
            Expect(feet > 40d && feet < 50d, name + ": the attack was resolved at " + feet + " ft, outside the 40 to 50 ft window the comparison needs");
            Expect((int)roll["rangeBonusFeet"] == bonusFeet, name + ": the attack carried a range bonus of " + roll["rangeBonusFeet"] + " ft, expected " + bonusFeet);
            Expect((string)roll["selected"] == selected, name + ": the attack was resolved against " + roll["selected"] + " armor class (" + roll["selectedArmorClass"] + "; ordinary " +
                roll["targetOrdinaryArmorClass"] + ", touch " + roll["targetTouchArmorClass"] + "), expected " + selected);
            string message = (string)roll["productArmorClassMessage"];
            string expectedMessage = selected == "touch" ? "Firearm: Touch AC (" : "Firearm: Normal AC (";
            Expect(message != null && message.StartsWith(expectedMessage, StringComparison.Ordinal), name + ": the product's combat-log line is '" + message + "', expected it to start '" + expectedMessage + "'");
            Expect((int)roll["weaponRangeFeet"] == 40, name + ": the musket's own range reads " + roll["weaponRangeFeet"] + " ft, expected 40");
            Expect((int)record["gritAfter"] == (int)record["gritBefore"], name + ": the shot changed grit from " + record["gritBefore"] + " to " + record["gritAfter"]);
            if (hit.HasValue) Expect((bool)roll["hit"] == hit.Value, name + ": the shot " + ((bool)roll["hit"] ? "hit" : "missed (" + roll["result"] + ")") + ", expected a " + (hit.Value ? "hit" : "miss"));
            if ((string)record["through"] == "attack command")
                Expect(record["rollIsTheCommandsOwn"] != null && (bool)record["rollIsTheCommandsOwn"], name + ": the recorded roll is not the one the attack command triggered");
        }

        private IEnumerator<object> SteadyAim()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            BlueprintAbility deadeyeAbility = Blueprint<BlueprintAbility>("deadeyeAbility");
            BlueprintBuff deadeyeBuff = Blueprint<BlueprintBuff>("deadeyeBuff");
            BlueprintArchetype archetype = Blueprint<BlueprintArchetype>("archetype");
            BlueprintAbilityResource gritResource = Blueprint<BlueprintAbilityResource>("grit");
            double startFeet = double.Parse(Id("startFeet"), CultureInfo.InvariantCulture);
            Watch(blueprint, deadeyeBuff);
            observer.ArmedState = blueprint;
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Game.Instance.IsPaused = true;

            Vector3 from, to;
            bool clearOfUnits = ClearLine(startFeet / FeetPerMeter, true, out from, out to);
            if (!clearOfUnits && !ClearLine(startFeet / FeetPerMeter, false, out from, out to)) throw new InvalidOperationException("no straight walkable line of " + startFeet + " ft was found near the main character");
            UnitEntityData actor = Gunslinger("SteadyGunslinger", from, 1, 20, archetype);
            UnitEntityData bystander = Gunslinger("OtherGunslinger", from + (from - to).normalized * 0.01f + Vector3.Cross(Vector3.up, (to - from).normalized) * 1.2f, 1, 20, archetype);
            UnitEntityData hostile = SpawnHostile(actor, to);
            // An ordinary armor class eight above touch, so the two cannot be mistaken; no Dexterity, so that being caught
            // flat-footed changes neither; and no movement, so that the distance is the shooter's doing alone.
            hostile.Descriptor.Stats.Dexterity.BaseValue = 10;
            hostile.Descriptor.Stats.AC.AddModifier(8, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.NaturalArmor);
            hostile.Descriptor.State.AddCondition(UnitCondition.CantMove);
            // Hit points to spare: a target knocked out by the first hit has a different armor class for the next shot.
            hostile.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            // No unit here acts for itself. Once the first shot starts a fight the game's own AI would otherwise order
            // attacks for the shooter as well, and those displace the attack commands under test.
            foreach (UnitEntityData unit in new[] { actor, bystander, hostile }) unit.IsBrainActive = false;
            observer.Shooters.Add(actor);
            observer.Shooters.Add(bystander);
            ItemEntityWeapon musket = Equip(actor, Firearm("Musket"));
            ItemEntityWeapon otherMusket = Equip(bystander, Firearm("Musket"));
            Record["fixture"] = new JObject
            {
                ["archetype"] = archetype.name, ["targetSpotClearOfOtherUnits"] = clearOfUnits, ["firearm"] = musket.Blueprint.name, ["firearmRangeFeet"] = musket.Blueprint.Type.AttackRange.Value,
                ["requestedDistanceFeet"] = startFeet, ["distanceFeetAtStart"] = Math.Round(actor.DistanceTo(hostile) * FeetPerMeter, 2),
                ["targetOrdinaryArmorClass"] = hostile.Stats.AC.ModifiedValue, ["targetTouchArmorClass"] = hostile.Stats.AC.Touch,
                ["targetFlatFootedArmorClass"] = hostile.Stats.AC.FlatFooted, ["targetFlatFootedTouchArmorClass"] = hostile.Stats.AC.FlatFootedTouch,
                ["targetHitPoints"] = hostile.HPLeft,
                ["grit"] = Grit(actor), ["deadeyeGranted"] = actor.Descriptor.Abilities.GetAbility(deadeyeAbility) != null
            };
            Expect(hostile.Stats.AC.ModifiedValue != hostile.Stats.AC.Touch, "the target's ordinary and touch armor class are the same");
            yield return GameSeconds(0.5);

            // 1. Not armed: the control shot.
            var control = new JObject();
            Record["controlShot"] = control;
            foreach (object wait in Shoot(actor, hostile, musket, 10, control)) yield return wait;
            ExpectShot("control shot", control, "ordinary", 0, null);

            // 2. Armed through the real ability, then a shot that hits.
            var armedHit = new JObject();
            Record["armedShotThatHits"] = armedHit;
            foreach (object wait in Arm(actor, ability, blueprint, armedHit)) yield return wait;
            Expect(!(bool)armedHit["availableWhileArmed"], "Steady Aim can be used again while armed");
            var hitShot = new JObject();
            armedHit["shot"] = hitShot;
            int removedBefore = Notices("removed", blueprint, actor);
            foreach (object wait in Shoot(actor, hostile, musket, 19, hitShot)) yield return wait;
            armedHit["armedAfterShot"] = OnUnit(actor, blueprint) != null;
            armedHit["buffRemovedNotices"] = Notices("removed", blueprint, actor) - removedBefore;
            ExpectShot("armed shot", hitShot, "touch", 10, true);
            ExpectConsumed("armed shot", armedHit, hitShot);

            // 3. The next shot is an ordinary one again.
            var following = new JObject();
            Record["followingShot"] = following;
            if (OnUnit(actor, blueprint) != null)
            {
                following["leftOverStateWaitedOut"] = true;
                yield return Ended(blueprint, actor);
            }

            foreach (object wait in Shoot(actor, hostile, musket, 10, following)) yield return wait;
            ExpectShot("following shot", following, "ordinary", 0, null);

            // 4. Armed, then a shot that misses without misfiring.
            var armedMiss = new JObject();
            Record["armedShotThatMisses"] = armedMiss;
            foreach (object wait in Arm(actor, ability, blueprint, armedMiss)) yield return wait;
            var missShot = new JObject();
            armedMiss["shot"] = missShot;
            removedBefore = Notices("removed", blueprint, actor);
            foreach (object wait in Shoot(actor, hostile, musket, 3, missShot)) yield return wait;
            armedMiss["armedAfterShot"] = OnUnit(actor, blueprint) != null;
            armedMiss["buffRemovedNotices"] = Notices("removed", blueprint, actor) - removedBefore;
            ExpectShot("armed miss", missShot, "touch", 10, false);
            ExpectConsumed("armed miss", armedMiss, missShot);
            Expect(missShot["roll"] != null && (bool)missShot["roll"]["completedWithoutMisfire"], "armed miss: the product did not record the shot as completed without a misfire");

            // 5. A one-handed firearm shot while armed leaves the state for the musket shot that follows.
            var nonqualifying = new JObject();
            Record["oneHandedShotWhileArmed"] = nonqualifying;
            foreach (object wait in Arm(actor, ability, blueprint, nonqualifying)) yield return wait;
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            JObject pistolShot = ShootByRule(actor, hostile, pistol, 15, new JObject());
            nonqualifying["pistolShot"] = pistolShot;
            nonqualifying["armedAfterPistolShot"] = OnUnit(actor, blueprint) != null;
            Expect(OnUnit(actor, blueprint) != null, "a pistol shot consumed Steady Aim");
            Expect(pistolShot["roll"] != null && (int)pistolShot["roll"]["rangeBonusFeet"] == 0, "a pistol shot carried a Steady Aim range bonus");
            musket = Equip(actor, Firearm("Musket"));
            var afterPistol = new JObject();
            nonqualifying["musketShot"] = afterPistol;
            removedBefore = Notices("removed", blueprint, actor);
            foreach (object wait in Shoot(actor, hostile, musket, 19, afterPistol)) yield return wait;
            nonqualifying["armedAfterShot"] = OnUnit(actor, blueprint) != null;
            nonqualifying["buffRemovedNotices"] = Notices("removed", blueprint, actor) - removedBefore;
            ExpectShot("musket shot after the pistol shot", afterPistol, "touch", 10, true);
            ExpectConsumed("musket shot after the pistol shot", nonqualifying, afterPistol);

            // 6. Another gunslinger's shot neither uses the state nor gains from it.
            var isolation = new JObject();
            Record["anotherGunslingersShot"] = isolation;
            foreach (object wait in Arm(actor, ability, blueprint, isolation)) yield return wait;
            JObject otherShot = ShootByRule(bystander, hostile, otherMusket, 15, new JObject());
            isolation["otherShot"] = otherShot;
            isolation["armedAfterOtherShot"] = OnUnit(actor, blueprint) != null;
            Expect(OnUnit(actor, blueprint) != null, "another gunslinger's shot consumed the armed state");
            Expect(otherShot["roll"] != null && (int)otherShot["roll"]["rangeBonusFeet"] == 0, "another gunslinger's shot carried the range bonus");
            Expect(otherShot["roll"] != null && (string)otherShot["roll"]["selected"] == "ordinary", "another gunslinger's shot was not resolved against ordinary armor class");

            // 7. Deadeye armed as well: its own range reading must already include the Steady Aim bonus, so it finds the
            //    shot inside the first increment and does not authorize anything itself.
            var withDeadeye = new JObject();
            Record["withDeadeyeArmed"] = withDeadeye;
            var deadeyeUse = new JObject();
            withDeadeye["deadeye"] = deadeyeUse;
            UnitUseAbility deadeyeCommand = Use(actor, deadeyeAbility, actor, deadeyeUse);
            yield return Finished(deadeyeCommand);
            deadeyeUse.Merge(Used(deadeyeCommand));
            withDeadeye["steadyAimStillArmed"] = OnUnit(actor, blueprint) != null;
            withDeadeye["deadeyeArmed"] = OnUnit(actor, deadeyeBuff) != null;
            long appliedBefore = Counter(DeadeyeDiagnostics, "Applied"), rejectedBefore = Counter(DeadeyeDiagnostics, "Rejected"), faultsBefore = Counter(DeadeyeDiagnostics, "Faults");
            removedBefore = Notices("removed", blueprint, actor);
            JObject bothShot = ShootByRule(actor, hostile, musket, 19, new JObject());
            withDeadeye["shot"] = bothShot;
            withDeadeye["armedAfterShot"] = OnUnit(actor, blueprint) != null;
            withDeadeye["deadeyeArmedAfterShot"] = OnUnit(actor, deadeyeBuff) != null;
            withDeadeye["buffRemovedNotices"] = Notices("removed", blueprint, actor) - removedBefore;
            withDeadeye["deadeyeAuthorized"] = Counter(DeadeyeDiagnostics, "Applied") - appliedBefore;
            withDeadeye["deadeyeNotAuthorized"] = Counter(DeadeyeDiagnostics, "Rejected") - rejectedBefore;
            withDeadeye["deadeyeFaults"] = Counter(DeadeyeDiagnostics, "Faults") - faultsBefore;
            Expect((bool)withDeadeye["steadyAimStillArmed"] && (bool)withDeadeye["deadeyeArmed"], "Steady Aim and Deadeye were not both armed when the shot was fired");
            ExpectShot("shot with Deadeye armed", bothShot, "touch", 10, true);
            ExpectConsumed("shot with Deadeye armed", withDeadeye, bothShot);
            Expect((long)withDeadeye["deadeyeNotAuthorized"] == 1 && (long)withDeadeye["deadeyeAuthorized"] == 0 && (long)withDeadeye["deadeyeFaults"] == 0,
                "Deadeye did not read the Steady Aim range: authorized " + withDeadeye["deadeyeAuthorized"] + ", not authorized " + withDeadeye["deadeyeNotAuthorized"] + ", faults " + withDeadeye["deadeyeFaults"] +
                " (expected 0, 1, 0: inside the lengthened first increment)");
            if (OnUnit(actor, deadeyeBuff) != null) actor.Descriptor.Buffs.RemoveFact(OnUnit(actor, deadeyeBuff));
            if (OnUnit(actor, blueprint) != null) yield return Ended(blueprint, actor);

            // 8. Grit lost after arming: the shot still uses the state up and gains nothing.
            var gritLost = new JObject();
            Record["gritLostAfterArming"] = gritLost;
            actor.Descriptor.Resources.Restore(gritResource, 100);
            foreach (object wait in Arm(actor, ability, blueprint, gritLost)) yield return wait;
            actor.Descriptor.Resources.Spend(gritResource, Grit(actor));
            gritLost["gritWhenFired"] = Grit(actor);
            var emptyShot = new JObject();
            gritLost["shot"] = emptyShot;
            removedBefore = Notices("removed", blueprint, actor);
            foreach (object wait in Shoot(actor, hostile, musket, 19, emptyShot)) yield return wait;
            gritLost["armedAfterShot"] = OnUnit(actor, blueprint) != null;
            gritLost["buffRemovedNotices"] = Notices("removed", blueprint, actor) - removedBefore;
            gritLost["availableWithNoGrit"] = Available(actor, ability);
            Expect((int)gritLost["gritWhenFired"] == 0, "grit was " + gritLost["gritWhenFired"] + " when the shot was fired, expected 0");
            ExpectShot("shot after grit was lost", emptyShot, "ordinary", 0, null);
            ExpectConsumed("shot after grit was lost", gritLost, emptyShot);
            Expect(!(bool)gritLost["availableWithNoGrit"], "Steady Aim reads as available with no grit");
            actor.Descriptor.Resources.Restore(gritResource, 100);

            // 9. Armed and left alone: the state ends by itself after one round.
            var unused = new JObject();
            Record["armedThenLeft"] = unused;
            double armedAt = Now();
            foreach (object wait in Arm(actor, ability, blueprint, unused)) yield return wait;
            yield return Ended(blueprint, actor);
            double? lasted = Lasted(blueprint, actor, armedAt);
            unused["endedAfterGameSeconds"] = Seconds(lasted);
            unused["gritAfterEnd"] = Grit(actor);
            Expect(OneRound(lasted), lasted.HasValue ? blueprint.name + " lasted " + lasted + " s of game time unused, expected one round" : blueprint.name + " did not end by itself");
            Expect(Grit(actor) == (int)unused["gritBefore"], "grit is " + Grit(actor) + " after the unused state ended, expected " + unused["gritBefore"]);
        }

        /// <summary>Arms through the real ability and records what arming did.</summary>
        private IEnumerable<object> Arm(UnitEntityData actor, BlueprintAbility ability, BlueprintBuff blueprint, JObject record)
        {
            if (OnUnit(actor, blueprint) != null)
            {
                // Left over from a shot that should have used it up: let it run out so this arming starts clean.
                record["leftOverStateWaitedOut"] = true;
                yield return Ended(blueprint, actor);
            }

            int gritBefore = Grit(actor);
            int addedBefore = Notices("added", blueprint, actor);
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            actor.CombatState.Cooldown.SwiftAction = 0f;
            UnitUseAbility command = Use(actor, ability, actor, record);
            yield return Finished(command);
            record.Merge(Used(command));
            Buff armed = OnUnit(actor, blueprint);
            record["gritBefore"] = gritBefore;
            record["gritAfterArming"] = Grit(actor);
            record["armedOnUnit"] = armed != null;
            record["timeLeftSeconds"] = TimeLeft(armed);
            record["buffAddedNotices"] = Notices("added", blueprint, actor) - addedBefore;
            record["availableWhileArmed"] = Available(actor, ability);
            Expect(armed != null, blueprint.name + " is not on the gunslinger after the ability was used");
            Expect(Grit(actor) == gritBefore, "arming changed grit from " + gritBefore + " to " + Grit(actor));
            Expect((int)record["buffAddedNotices"] == 1, "the game raised " + record["buffAddedNotices"] + " buff-added notices for " + blueprint.name + ", expected 1");
        }

        /// <summary>The armed state was on the gunslinger as the roll started and was removed once by the time it ended.</summary>
        private void ExpectConsumed(string name, JObject record, JObject shot)
        {
            JObject roll = shot["roll"] as JObject;
            Expect(roll != null && (bool)roll["armedWhenRollStarted"], name + ": the gunslinger was not armed when the roll started");
            Expect(roll != null && !(bool)roll["armedWhenRollEnded"], name + ": the armed state was still on the gunslinger when the roll ended");
            Expect(!(bool)record["armedAfterShot"], name + ": the armed state is still on the gunslinger after the shot");
            Expect((int)record["buffRemovedNotices"] == 1, name + ": the game raised " + record["buffRemovedNotices"] + " buff-removed notices, expected 1");
        }

        // ---- Bleeding Wound: four target bleeds ----

        private IEnumerator<object> Bleeds()
        {
            BlueprintAbility[] abilities = Blueprints<BlueprintAbility>("abilities");
            BlueprintBuff[] markers = Blueprints<BlueprintBuff>("markers");
            BlueprintBuff[] bleeds = Blueprints<BlueprintBuff>("bleeds");
            BlueprintAbility stopBleeding = Blueprint<BlueprintAbility>("stopBleeding");
            string[] kinds = { "hitPoints", "Strength", "Dexterity", "Constitution" };
            int[] costs = { 1, 2, 2, 2 };
            if (abilities.Length != 4 || markers.Length != 4 || bleeds.Length != 4) throw new InvalidOperationException("four abilities, markers and bleeds are needed");
            Watch(markers);
            Watch(bleeds);
            Record["blueprints"] = new JArray(bleeds.Select(bleed => (object)BuffCensus.Describe(bleed)).ToArray());
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("BleedGunslinger", Near(3f, 3f), 11, 26);
            ItemEntityWeapon firearm = Equip(actor, Firearm("Pistol"));
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            int dexterityBonus = actor.Descriptor.Stats.Dexterity.Bonus;
            Record["gunslinger"] = new JObject { ["level"] = 11, ["dexterityBonus"] = dexterityBonus, ["grit"] = Grit(actor) };

            // The targets stand within touch range of the gunslinger, so the cure needs no movement. They are friendly
            // disposable units; the attack rule does not ask about faction.
            var offsets = new[] { new Vector3(0.9f, 0f, 0f), new Vector3(-0.9f, 0f, 0f), new Vector3(0f, 0f, 0.9f), new Vector3(0f, 0f, -0.9f) };
            var victims = new UnitEntityData[4];
            for (int index = 0; index < 4; index++)
            {
                victims[index] = SpawnFriendly("BleedTarget" + kinds[index], actor.Position + offsets[index]);
                victims[index].Descriptor.Stats.Constitution.BaseValue = 20;
                victims[index].Descriptor.Stats.HitPoints.BaseValue = 200;
            }

            var shots = new JArray();
            Record["shots"] = shots;
            yield return GameSeconds(0.5);

            // 1. Each kind: arm through its ability, then one eligible firearm hit. One second later the shot's own
            //    damage has landed; everything after that is the bleed's.
            var applied = new JArray();
            Record["applied"] = applied;
            var appliedAt = new double[4];
            var afterShot = new int[4];
            var bleeding = new bool[4];
            for (int index = 0; index < 4; index++)
            {
                var row = new JObject { ["kind"] = kinds[index] };
                applied.Add(row);
                double armedAt = Now();
                UnitUseAbility arm = Use(actor, abilities[index], actor, row);
                yield return Finished(arm);
                row.Merge(Used(arm));
                row["markerOnGunslinger"] = OnUnit(actor, markers[index]) != null;
                row["markerAddedNotices"] = Events("added", markers[index], actor, armedAt);
                int gritBefore = Grit(actor);
                appliedAt[index] = Now();
                RuleAttackWithWeapon shot = Attack(actor, victims[index], firearm, 15, true, shots);
                Buff bleed = OnUnit(victims[index], bleeds[index]);
                bleeding[index] = bleed != null;
                row["shotHit"] = shot.AttackRoll.IsHit;
                row["markerAfterShot"] = OnUnit(actor, markers[index]) != null;
                row["bleedOnTarget"] = bleed != null;
                row["bleedActive"] = bleed != null && bleed.Active;
                row["bleedTimeLeft"] = TimeLeft(bleed);
                row["bleedAddedNotices"] = Events("added", bleeds[index], victims[index], appliedAt[index]);
                row["gritSpent"] = gritBefore - Grit(actor);
                Expect(shot.AttackRoll.IsHit, "the armed " + kinds[index] + " shot did not hit");
                Expect(bleed != null, kinds[index] + " bleed is not on the target after the armed firearm hit");
                Expect(OnUnit(actor, markers[index]) == null, kinds[index] + " armed marker was not consumed by the shot");
                Expect(gritBefore - Grit(actor) == costs[index], kinds[index] + " bleed spent " + (gritBefore - Grit(actor)) + " grit, expected " + costs[index]);
                Expect((int)row["bleedAddedNotices"] == 1, "the game raised " + row["bleedAddedNotices"] + " buff-added notices for the " + kinds[index] + " bleed, expected 1");
                yield return GameSeconds(1.0);
                afterShot[index] = Suffered(victims[index], kinds[index]);
                row["damageOneSecondAfterShot"] = afterShot[index];
            }

            // 2. Two full rounds after the last hit.
            yield return Until("two rounds after the last hit", () => Now() >= appliedAt[3] + 12.6, 80);
            var rounds = new JArray();
            Record["afterTwoRounds"] = rounds;
            for (int index = 0; index < 4; index++)
            {
                UnitEntityData victim = victims[index];
                int ticks = Ticks(victim, kinds[index], appliedAt[index] + 1.0, Now());
                int inflicted = Suffered(victim, kinds[index]) - afterShot[index];
                rounds.Add(new JObject
                {
                    ["kind"] = kinds[index], ["ticks"] = ticks, ["tickGameSecondsAfterHit"] = TickTimes(victim, kinds[index], appliedAt[index] + 1.0, appliedAt[index]),
                    ["inflictedByBleed"] = inflicted, ["bleedStillOnTarget"] = OnUnit(victim, bleeds[index]) != null,
                    ["gameSecondsSinceHit"] = Math.Round(Now() - appliedAt[index], 2)
                });
                if (!bleeding[index]) continue;
                Expect(ticks >= 2, "the " + kinds[index] + " bleed ticked " + ticks + " times in " + Math.Round(Now() - appliedAt[index], 1) + " s of game time, expected at least 2");
                int perTick = index == 0 ? dexterityBonus : 1;
                Expect(inflicted == ticks * perTick, "the " + kinds[index] + " bleed inflicted " + inflicted + " in " + ticks + " ticks, expected " + perTick + " each");
                Expect(OnUnit(victim, bleeds[index]) != null, "the " + kinds[index] + " bleed ended without being removed");
            }

            // 3. The supported cure: the Utility Shot deed's Stop Bleeding, one loaded shot per bleed, no grit.
            if (ids.ContainsKey("cure") && ids["cure"] == "false")
            {
                Record["cure"] = "not run in this step";
                yield break;
            }

            var cured = new JArray();
            Record["cured"] = cured;
            var curedAt = new double[4];
            var atCure = new int[4];
            for (int index = 0; index < 4; index++)
            {
                var row = new JObject { ["kind"] = kinds[index] };
                cured.Add(row);
                if (!bleeding[index])
                {
                    row["skipped"] = "no bleed to remove";
                    curedAt[index] = Now();
                    atCure[index] = Suffered(victims[index], kinds[index]);
                    continue;
                }

                // A standard action leaves the gunslinger on cooldown for the rest of its round. The fixture clears
                // that between cures; it is not part of what is being judged.
                actor.CombatState.Cooldown.StandardAction = 0f;
                actor.CombatState.Cooldown.MoveAction = 0f;
                actor.CombatState.Cooldown.SwiftAction = 0f;
                LoadRound(firearm);
                int gritBefore = Grit(actor);
                double startedAt = Now();
                UnitEntityData victim = victims[index];
                BlueprintBuff bleedBlueprint = bleeds[index];
                UnitUseAbility cure = Use(actor, stopBleeding, victim, row);
                // The whole command and its delivery, not just the bleed's disappearance: the next cure must not
                // interrupt a command that is still finishing.
                yield return Finished(cure);
                row.Merge(Used(cure));
                Expect(cure.IsFinished && cure.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success && cure.ExecutionProcess != null &&
                    cure.ExecutionProcess.IsEnded, "the Stop Bleeding command for the " + kinds[index] + " bleed did not complete (" + row["commandResult"] +
                    ", delivery ended " + row["deliveryEnded"] + ")");
                curedAt[index] = EventAt("removed", bleedBlueprint, victim, startedAt) ?? Now();
                atCure[index] = Suffered(victim, kinds[index]);
                row["bleedOnTargetAfter"] = OnUnit(victim, bleedBlueprint) != null;
                row["bleedRemovedNotices"] = Events("removed", bleedBlueprint, victim, startedAt);
                row["gameSecondsToRemove"] = Math.Round(curedAt[index] - startedAt, 2);
                row["gritSpent"] = gritBefore - Grit(actor);
                row["inflictedByBleedAtCure"] = atCure[index] - afterShot[index];
                Expect(OnUnit(victim, bleedBlueprint) == null, "Stop Bleeding left the " + kinds[index] + " bleed on its target");
                Expect(gritBefore == Grit(actor), "Stop Bleeding changed grit from " + gritBefore + " to " + Grit(actor));
                Expect((int)row["bleedRemovedNotices"] == 1, "the game raised " + row["bleedRemovedNotices"] + " buff-removed notices for the " + kinds[index] + " bleed, expected 1");
            }

            actor.Commands.InterruptAll(true);

            // 4. More than a round later: no further ticks, and what was already inflicted stays.
            yield return GameSeconds(7.5);
            var afterCure = new JArray();
            Record["afterCure"] = afterCure;
            for (int index = 0; index < 4; index++)
            {
                if (!bleeding[index]) continue;
                int later = Suffered(victims[index], kinds[index]);
                int lateTicks = Ticks(victims[index], kinds[index], curedAt[index] + 0.02, Now());
                afterCure.Add(new JObject
                {
                    ["kind"] = kinds[index], ["ticksAfterCure"] = lateTicks, ["damageAtCure"] = atCure[index], ["damageNow"] = later,
                    ["inflictedByBleed"] = later - afterShot[index], ["gameSecondsSinceCure"] = Math.Round(Now() - curedAt[index], 2)
                });
                Expect(OnUnit(victims[index], bleeds[index]) == null, "the " + kinds[index] + " bleed is back on its target");
                Expect(lateTicks == 0, "the " + kinds[index] + " bleed ticked " + lateTicks + " times after it was removed");
                Expect(later == atCure[index], "damage from the " + kinds[index] + " bleed went from " + atCure[index] + " to " + later + " after removal; removal must neither add nor refund");
                Expect(later - afterShot[index] > 0, "the " + kinds[index] + " bleed had inflicted nothing by the time it was removed");
            }
        }

        private static int Suffered(UnitEntityData victim, string kind)
        {
            switch (kind)
            {
                case "hitPoints": return victim.Descriptor.Damage;
                case "Strength": return victim.Descriptor.Stats.Strength.Damage;
                case "Dexterity": return victim.Descriptor.Stats.Dexterity.Damage;
                default: return victim.Descriptor.Stats.Constitution.Damage;
            }
        }

        private IEnumerable<JToken> TickEvents(UnitEntityData victim, string kind, double since)
        {
            return observer.Damage.Where(token => (string)token["target"] == victim.Blueprint.name && (string)token["kind"] == kind && (double)token["gameSeconds"] >= since - 0.011);
        }

        private int Ticks(UnitEntityData victim, string kind, double since, double until)
        {
            return TickEvents(victim, kind, since).Count(token => (double)token["gameSeconds"] <= until + 0.011);
        }

        private JArray TickTimes(UnitEntityData victim, string kind, double since, double relativeTo)
        {
            return new JArray(TickEvents(victim, kind, since).Select(token => (object)Math.Round((double)token["gameSeconds"] - relativeTo, 2)).ToArray());
        }

        // ---- Startling Shot and Targeting (Head): a condition on the target for one round ----

        private IEnumerator<object> Condition()
        {
            BlueprintAbility ability = Blueprint<BlueprintAbility>("ability");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            var condition = (UnitCondition)Enum.Parse(typeof(UnitCondition), Id("condition"));
            int gritCost = int.Parse(Id("gritCost"), CultureInfo.InvariantCulture);
            Watch(blueprint);
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Game.Instance.IsPaused = true;
            UnitEntityData actor = Gunslinger("ConditionGunslinger", Near(3f, 3f), 7, 20);
            UnitEntityData hostile = SpawnHostile(actor, actor.Position + new Vector3(3f, 0f, 0f));
            ItemEntityWeapon firearm = Equip(actor, Firearm("Pistol"));
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            yield return GameSeconds(0.5);

            var attempts = new JArray();
            Record["attempts"] = attempts;
            double appliedAt = 0;
            Buff buff = null;
            for (int attempt = 0; attempt < 4 && buff == null; attempt++)
            {
                var row = new JObject();
                attempts.Add(row);
                LoadRound(firearm);
                int gritBefore = Grit(actor);
                appliedAt = Now();
                UnitUseAbility command = Use(actor, ability, hostile, row);
                yield return Finished(command);
                row.Merge(Used(command));
                buff = OnUnit(hostile, blueprint);
                row["gritSpent"] = gritBefore - Grit(actor);
                row["buffOnTarget"] = buff != null;
                row["timeLeftSeconds"] = TimeLeft(buff);
                row["conditionOnTarget"] = hostile.Descriptor.State.HasCondition(condition);
                row["buffAddedNotices"] = Events("added", blueprint, hostile, appliedAt);
                if (buff != null)
                {
                    Expect(gritBefore - Grit(actor) == gritCost, ability.name + " spent " + (gritBefore - Grit(actor)) + " grit, expected " + gritCost);
                    Expect(hostile.Descriptor.State.HasCondition(condition), "the target does not have " + condition + " while " + blueprint.name + " is on it");
                    Expect((int)row["buffAddedNotices"] == 1, "the game raised " + row["buffAddedNotices"] + " buff-added notices for " + blueprint.name + ", expected 1");
                }
                else yield return GameSeconds(1.0);
            }

            if (buff == null)
            {
                findings.Add(ability.name + " did not put " + blueprint.name + " on the target in four attempts");
                yield break;
            }

            yield return Ended(blueprint, hostile);
            double? lasted = Lasted(blueprint, hostile, appliedAt);
            Record["end"] = new JObject
            {
                ["endedAfterGameSeconds"] = Seconds(lasted),
                ["conditionOnTargetAfter"] = hostile.Descriptor.State.HasCondition(condition), ["buffRemovedNotices"] = Events("removed", blueprint, hostile, appliedAt)
            };
            Expect(OneRound(lasted), lasted.HasValue ? blueprint.name + " lasted " + lasted + " s of game time, expected one round" : blueprint.name + " did not end by itself");
            Expect(!hostile.Descriptor.State.HasCondition(condition), "the target still has " + condition + " after " + blueprint.name + " ended");
        }

        // ---- Falling Petal ----

        private RuleAttackWithWeapon ConfirmedCritical(UnitEntityData actor, UnitEntityData hostile, ItemEntityWeapon weapon, JArray log)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                RuleAttackWithWeapon attack = Attack(actor, hostile, weapon, 20, false, log);
                if (attack.AttackRoll.IsHit && attack.AttackRoll.IsCriticalConfirmed) return attack;
                UnityEngine.Random.InitState(1000 + attempt);
            }

            throw new InvalidOperationException("no confirmed critical hit in twelve natural 20s");
        }

        private IEnumerator<object> FallingPetal()
        {
            BlueprintItemWeapon named = Blueprint<BlueprintItemWeapon>("weapon");
            BlueprintItemWeapon other = Blueprint<BlueprintItemWeapon>("otherWeapon");
            BlueprintBuff blueprint = Blueprint<BlueprintBuff>("buff");
            Watch(blueprint);
            Record["blueprint"] = BuffCensus.Describe(blueprint);
            Game.Instance.IsPaused = true;
            UnitEntityData actor = SpawnFriendly("FallingPetalWielder", Near(3f, 3f));
            UnitEntityData hostile = SpawnHostile(actor, actor.Position + new Vector3(1.5f, 0f, 0f));
            ItemEntityWeapon weapon = Equip(actor, named);
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            var attacks = new JArray();
            Record["attacks"] = attacks;
            yield return GameSeconds(0.5);
            int armorClassBase = actor.Descriptor.Stats.AC.ModifiedValue;

            // 1. An ordinary hit grants nothing; a confirmed critical hit grants the bonus, which ends by itself.
            RuleAttackWithWeapon ordinary = Attack(actor, hostile, weapon, 10, false, attacks);
            Record["ordinaryHit"] = new JObject { ["hit"] = ordinary.AttackRoll.IsHit, ["buffOnUnit"] = OnUnit(actor, blueprint) != null };
            Expect(OnUnit(actor, blueprint) == null, "an ordinary hit granted " + blueprint.name);
            double grantedAt = Now();
            ConfirmedCritical(actor, hostile, weapon, attacks);
            Buff buff = OnUnit(actor, blueprint);
            var critical = new JObject
            {
                ["buffOnUnit"] = buff != null, ["timeLeftSeconds"] = TimeLeft(buff), ["armorClassBefore"] = armorClassBase,
                ["armorClassAfter"] = actor.Descriptor.Stats.AC.ModifiedValue, ["buffAddedNotices"] = Events("added", blueprint, actor, grantedAt)
            };
            Record["confirmedCritical"] = critical;
            Expect(buff != null, "a confirmed critical hit did not grant " + blueprint.name);
            Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase + 1, "armor class went from " + armorClassBase + " to " + actor.Descriptor.Stats.AC.ModifiedValue + ", expected +1");
            Expect((int)critical["buffAddedNotices"] == 1, "the game raised " + critical["buffAddedNotices"] + " buff-added notices for " + blueprint.name + ", expected 1");
            yield return Ended(blueprint, actor);
            double? lasted = Lasted(blueprint, actor, grantedAt);
            critical["endedAfterGameSeconds"] = Seconds(lasted);
            critical["armorClassAfterEnd"] = actor.Descriptor.Stats.AC.ModifiedValue;
            Expect(OneRound(lasted), lasted.HasValue ? blueprint.name + " lasted " + lasted + " s of game time, expected one round" : blueprint.name + " did not end by itself");
            Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassBase, "armor class is " + actor.Descriptor.Stats.AC.ModifiedValue + " after " + blueprint.name + " ended, " + armorClassBase + " before it");

            // 2. The weapon boundary: the bonus holds only while Falling Petal is the active weapon.
            ConfirmedCritical(actor, hostile, weapon, attacks);
            int withNamed = actor.Descriptor.Stats.AC.ModifiedValue;
            ItemEntityWeapon plain = Equip(actor, other);
            int armorClassOtherBase = armorClassBase;
            var boundary = new JObject
            {
                ["armorClassWithFallingPetal"] = withNamed, ["otherWeapon"] = plain.Blueprint.name,
                ["armorClassWithOtherWeapon"] = actor.Descriptor.Stats.AC.ModifiedValue, ["buffStillOnUnit"] = OnUnit(actor, blueprint) != null
            };
            Record["weaponBoundary"] = boundary;
            Expect(withNamed == armorClassBase + 1, "armor class is " + withNamed + " after the second confirmed critical hit, expected +1");
            Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassOtherBase, "armor class is " + actor.Descriptor.Stats.AC.ModifiedValue + " with another weapon in hand, expected the bonus to be withheld");
            yield return Ended(blueprint, actor);
            boundary["armorClassAfterEnd"] = actor.Descriptor.Stats.AC.ModifiedValue;
            Expect(actor.Descriptor.Stats.AC.ModifiedValue == armorClassOtherBase, "armor class is " + actor.Descriptor.Stats.AC.ModifiedValue + " after the swapped-out bonus ended");
        }

        // ---- Mountain-Sunder ----

        private IEnumerator<object> MountainSunder()
        {
            BlueprintItemWeapon named = Blueprint<BlueprintItemWeapon>("weapon");
            BlueprintBuff marker = Blueprint<BlueprintBuff>("buff");
            BlueprintFeature powerAttackFeature = Blueprint<BlueprintFeature>("powerAttackFeature");
            Watch(marker);
            Record["blueprint"] = BuffCensus.Describe(marker);
            Game.Instance.IsPaused = true;
            UnitEntityData actor = SpawnFriendly("MountainSunderWielder", Near(3f, 3f));
            UnitEntityData hostile = SpawnHostile(actor, actor.Position + new Vector3(1.5f, 0f, 0f));
            actor.Descriptor.Stats.BaseAttackBonus.BaseValue = 100;
            actor.Descriptor.AddFact(powerAttackFeature);
            ActivatableAbility powerAttack = actor.Descriptor.ActivatableAbilities.Enumerable.Single(value => value != null && value.Blueprint.AssetGuid == Id("powerAttackToggle"));
            ItemEntityWeapon weapon = Equip(actor, named);
            var attacks = new JArray();
            Record["attacks"] = attacks;
            powerAttack.IsOn = true;
            yield return Until("Power Attack to run", () => powerAttack.IsRunning, 15);
            Record["powerAttackRunning"] = powerAttack.IsRunning;
            Func<long> applications = () => Counter(EasternDiagnostics, "MountainSunderApplications");
            long start = applications();

            double markedAt = Now();
            Attack(actor, hostile, weapon, 10, false, attacks);
            long afterFirst = applications() - start;
            Buff present = OnUnit(actor, marker);
            Attack(actor, hostile, weapon, 10, false, attacks);
            long afterSecond = applications() - start;
            var round = new JObject
            {
                ["applicationsAfterFirstHit"] = afterFirst, ["applicationsAfterSecondHitSameRound"] = afterSecond, ["markerOnUnit"] = present != null,
                ["markerHiddenInUi"] = marker.IsHiddenInUI, ["markerTimeLeftSeconds"] = TimeLeft(present), ["markerAddedNotices"] = Events("added", marker, actor, markedAt)
            };
            Record["firstRound"] = round;
            Expect(afterFirst == 1, "the first Power Attack hit produced " + afterFirst + " force-damage applications, expected 1");
            Expect(afterSecond == 1, "a second hit in the same round produced " + (afterSecond - afterFirst) + " more applications, expected none");
            Expect(present != null, "the round marker is not on the wielder after the first application");
            Expect(marker.IsHiddenInUI, "the round marker is not hidden");
            yield return Ended(marker, actor);
            double? lasted = Lasted(marker, actor, markedAt);
            round["markerEndedAfterGameSeconds"] = Seconds(lasted);
            Expect(OneRound(lasted), lasted.HasValue ? "the round marker lasted " + lasted + " s of game time, expected one round" : "the round marker did not end by itself");
            Attack(actor, hostile, weapon, 10, false, attacks);
            long nextRound = applications() - start;
            Record["nextRound"] = new JObject { ["applicationsAfterHit"] = nextRound, ["gameSecondsAfterFirstApplication"] = Math.Round(Now() - markedAt, 2), ["markerOnUnit"] = OnUnit(actor, marker) != null };
            Expect(nextRound == 2, "a hit in the next round brought applications to " + nextRound + ", expected 2");
        }
    }
}
