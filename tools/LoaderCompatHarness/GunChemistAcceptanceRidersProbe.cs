using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC08 (discovery riders). A level-12 Gun Chemist (Int 18: 6d6+4, minimum 10, DC 20) knows every
    /// converted discovery and Precise Bomb; a level-7 Gunslinger fires the infused blunderbuss the chemist hands over with
    /// the native Scatter Shot plan (the runtime's own target resolver and plan service; every attack a seeded natural 19).
    /// In the cone: an enemy the shot hits, an enemy whose armour makes the same natural 19 miss, a native Large enemy, and an
    /// ally. Per conversion the splash branch is applied once to each distinct enemy recipient, hit or missed, with no direct-
    /// only rider (delayed acid, prone, glue, curse, burning, blindness) and the positive splash rider where the source gives
    /// one (dazzle, entangle, nausea); Precise Bomb leaves the ally out. Direct pistol shots then show the ongoing effects over
    /// following rounds (delayed acid, burning), all four curses, a curse choice that persists through the loaded item, and
    /// the transferred own-spell dispel with three distinct identities (creator, shooter, caster).
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly string[] CurseBuffGuids =
            { "caae9592917719a41b601b678a8e6ddf", "c092750ba895e014cb24a25e2e8274a7", "7fbb7799e8684434e80487cef9cc7f09", "de92c96c86cb2cd4c8eb8e2881b84d99" };
        private const string AcidRiderBuffGuid = "4e15565b830d4b841b59e701d3395371";
        private const string ExplosiveRiderBuffGuid = "63063a8ab91bcbc44a13294227580e84";
        private const string GluedRiderBuffGuid = "696073ae669097a4ca3a5c8765fa4a3f";
        private const string EntangledRiderBuffGuid = "3642547f895815f4786b7f2ac716e03e";
        private const string ChokingRiderBuffGuid = "edd19d49f6392e543a827f1cda927068";
        private const string BlindnessRiderBuffGuid = "187f88d96a0ef464280706b63635f2af";

        private static bool HasBuffGuid(UnitEntityData unit, string guid)
        {
            return unit.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == guid);
        }

        private static JObject RiderState(UnitEntityData unit, int damageBefore)
        {
            return new JObject
            {
                ["damage"] = unit.Descriptor.Damage - damageBefore,
                ["delayedAcid"] = HasBuffGuid(unit, AcidRiderBuffGuid), ["prone"] = unit.Descriptor.State.Prone.Active,
                ["glued"] = HasBuffGuid(unit, GluedRiderBuffGuid), ["entangled"] = HasBuffGuid(unit, EntangledRiderBuffGuid),
                ["blinded"] = HasBuffGuid(unit, BlindnessRiderBuffGuid), ["dazzled"] = HasBuffGuid(unit, DazzledSpellEffectGuid),
                ["nauseated"] = HasBuffGuid(unit, ChokingRiderBuffGuid), ["burning"] = HasBuffGuid(unit, ExplosiveRiderBuffGuid),
                ["cursed"] = CurseBuffGuids.Any(guid => HasBuffGuid(unit, guid))
            };
        }

        private UnitEntityData LargeHostile(UnitEntityData enemyOf, Vector3 at)
        {
            foreach (BlueprintUnit blueprint in ResourcesLibrary.GetBlueprints<BlueprintUnit>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal))
            {
                if (blueprint == null || blueprint.Size != Size.Large || blueprint.Faction == null || blueprint.Faction.Peaceful ||
                    blueprint.name.StartsWith("KMG_", StringComparison.Ordinal)) continue;
                UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(blueprint, at, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
                if (unit == null) continue;
                Game.Instance.EntityCreator.Tick();
                if (!unit.IsEnemy(enemyOf)) { unit.Destroy(); continue; }
                spawned.Add(unit);
                observer.Units.Add(unit);
                return unit;
            }
            return null;
        }

        private static void Pin(UnitEntityData unit, bool lowSaves)
        {
            unit.IsBrainActive = false;
            unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
            if (unit.Descriptor.State.Immortality.Count == 0) unit.Descriptor.State.Immortality.Retain();
            unit.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            if (lowSaves)
            {
                unit.Descriptor.Stats.Dexterity.BaseValue = 1;
                unit.Descriptor.Stats.Constitution.BaseValue = 1;
                unit.Descriptor.Stats.Wisdom.BaseValue = 1;
            }
        }

        private void CheckScatterRecipient(JObject row, string key, UnitEntityData unit, int code, bool ally, bool precise)
        {
            var state = (JObject)row[key];
            var rolls = ((JArray)row["attacks"]).Where(x => (string)x["id"] == unit.UniqueId).ToList();
            var saves = ((JArray)row["saves"]).Where(x => (string)x["who"] == unit.UniqueId).ToList();
            var damage = ((JArray)row["packets"]).Where(x => (string)x["targetId"] == unit.UniqueId).ToList();
            var splash = damage.Where(x => !(bool)x["hasAttackRoll"]).ToList();
            var weapon = damage.Where(x => (bool)x["hasAttackRoll"]).ToList();
            bool excluded = ally && precise;
            bool damaging = !excluded && code != 7;
            bool savesHere = !excluded && (code == 5 || code == 6 || code == 7);
            bool resisted = saves.Count == 1 && (bool)saves[0]["passed"];
            bool rider = savesHere && !resisted;
            string label = "scatter " + code + " (" + key + ", " + unit.UniqueId + "): ";
            state["id"] = unit.UniqueId;
            state["size"] = unit.Descriptor.State.Size.ToString();
            state["splashPackets"] = splash.Count;
            state["basePackets"] = weapon.Count;
            state["saves"] = saves.Count;
            state["preciseExcluded"] = excluded;
            state["splashRiders"] = unit.Descriptor.Buffs.RawFacts.Count(f => f.Blueprint.AssetGuid == DazzledSpellEffectGuid ||
                f.Blueprint.AssetGuid == EntangledRiderBuffGuid || f.Blueprint.AssetGuid == ChokingRiderBuffGuid);
            Expect((int)state["splashRiders"] == (rider ? 1 : 0), label + "unexpected number of active splash riders");
            Expect(rolls.Count == 1 && ((JArray)row["nativeTargets"]).Values<string>().Count(id => id == unit.UniqueId) == 1 &&
                (bool)rolls[0]["hit"] == (key != "miss"), label + "absent, duplicate or incorrect roll in final plan");
            Expect(key != "large" || unit.Descriptor.State.Size == Size.Large, label + "not a native Large target");
            Expect(splash.Count == (damaging ? 1 : 0) && (!damaging || (int)splash[0]["beforeDifficulty"] == 10) &&
                weapon.Count == (key == "miss" ? 0 : 1) && (int)state["damage"] == damage.Sum(d => (int)d["applied"]),
                label + "wrong base or splash packets or total");
            Expect(saves.Count == (savesHere ? 1 : 0) && (!savesHere || ((string)saves[0]["type"] ==
                (code == 7 ? "Fortitude" : "Reflex") && (string)saves[0]["caster"] == (string)row["shooter"] &&
                (int)saves[0]["dc"] == 20)), label + "wrong number or kind of saves");
            Expect((bool)state["dazzled"] == (rider && code == 5) && (bool)state["entangled"] == (rider && code == 6) &&
                (bool)state["nauseated"] == (rider && code == 7), label + "splash rider differs from this unit's own save");
            Expect(!(bool)state["delayedAcid"] && !(bool)state["prone"] && !(bool)state["glued"] && !(bool)state["cursed"] &&
                !(bool)state["burning"] && !(bool)state["blinded"], label + "direct rider leaked");
            if (savesHere && (key == "hit" || key == "miss"))
                Expect(resisted == (key == "hit"), label + "mixed save control missing");
        }

        private IEnumerable<object> CaptureDispelLog(JObject rows, JArray photos, bool paired)
        {
            string key = paired ? "pairedDispelLog" : "dispelLog";
            const string log = "KingmakerGunslinger.Diagnostics.NativeCombatLog";
            string exact = (string)ProductStatic(log, "LastMessage");
            rows[key] = new JObject { ["message"] = exact, ["faults"] = Counter(log, "Faults") };
            Expect(exact != null && exact.Contains("Dispelling Bomb") && exact.Contains("removed one effect") &&
                // The target may save: the message names the bomb then, and the flash otherwise.
                (exact.Contains("saved against Blinding Bomb") || exact.Contains("The flash blinds the target")) == paired && !exact.Contains(" damage ("), key + ": incorrect native delivery message");
            foreach (object w in Frames(18)) yield return w;
            rows[key]["visible"] = new JArray(VisibleTexts().Where(t => t.Contains("Dispelling Bomb")).Distinct());
            foreach (object w in CaptureGc(photos, key)) yield return w;
        }

        private IEnumerator<object> GunChemistAcceptanceRiders(bool cursesOnly = false)
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var features = (IDictionary)Member(set, "ConversionFeatures");
            var toggles = (IDictionary)Member(set, "ConversionToggles");
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 12);
            foreach (BlueprintFeature feature in features.Values) chemist.Descriptor.AddFact(feature);
            var preciseFact = chemist.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("5c396342f614dd644a48c3af08d79701"));
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            OwnCaster = chemist;
            UnitEntityData slinger = Gunslinger("RiderWielder", Near(-3f, 0f), 7, 16);
            slinger.IsBrainActive = false;
            slinger.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(slinger);
            var ammo = new AmmunitionScope();
            ammo.Exactly(80, 80, 0);
            Type scatterRuntime = Product("KingmakerGunslinger.Scatter.ScatterShotRuntime");
            var rows = new JObject();
            Record["riders"] = rows;
            rows["isolated"] = IsolateAttackWitnesses(chemist, slinger);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            try
            {
                foreach (int test in cursesOnly ? new int[0] : new[] { 2, 3, 5, 6, 7, 11, 12, -5 })
                {
                    bool precise = test > 0;
                    int code = Math.Abs(test);
                    if (!precise) chemist.Descriptor.RemoveFact(preciseFact);
                    var row = new JObject { ["precise"] = precise };
                    rows[precise ? "scatter-" + code : "allyControl"] = row;
                    Game.Instance.IsPaused = true;
                    Vector3 ahead = slinger.Position + slinger.OrientationDirection * 3f;
                    Vector3 side = Vector3.Cross(slinger.OrientationDirection, Vector3.up).normalized;
                    UnitEntityData hit = Dummy(slinger, ahead + side * 0.8f);
                    UnitEntityData miss = Dummy(slinger, ahead - side * 0.8f);
                    UnitEntityData large = LargeHostile(slinger, ahead + slinger.OrientationDirection * 1.6f);
                    UnitEntityData ally = SpawnFriendly("RiderAlly", ahead + slinger.OrientationDirection * 0.4f);
                    var neutral=code==5 ? Neutral25(slinger,ahead-slinger.OrientationDirection*1.2f) : null;
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    Game.Instance.IsPaused = true;
                    if (large == null) { findings.Add("Missing native Large witness"); yield break; }
                    foreach (UnitEntityData unit in new[] { hit, miss, large, ally }) if (unit != null) Pin(unit, true);
                    hit.Descriptor.Stats.SaveReflex.AddModifier(100, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                    hit.Descriptor.Stats.SaveFortitude.AddModifier(100, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                    miss.Descriptor.Stats.AC.AddModifier(300, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                    // The conversion armed on the chemist; the infused blunderbuss handed to the Gunslinger.
                    foreach (ActivatableAbility armed in chemist.Descriptor.ActivatableAbilities.Enumerable.ToArray())
                        if (armed.IsOn && armed.Blueprint.name.StartsWith("KMG_GunChemist_Conversion_")) armed.IsOn = false;
                    Owned(chemist, (BlueprintActivatableAbility)toggles[code]).IsOn = true;
                    ItemEntityWeapon gun = InfusedHandOver(chemist, slinger, "Blunderbuss", resource, "Normal");
                    row["load"] = ItemProof(gun);
                    var camera=UnityEngine.Object.FindObjectOfType<Kingmaker.View.CameraRig>();
                    var comparison=new JArray();
                    row["comparison"]=comparison;
                    if(test==2 || test==5 || test==-5)
                    {
                        camera?.ScrollToImmediately((slinger.Position+hit.Position)*.5f);
                        foreach(var w in Frames(8)) yield return w;
                    }
                    // The runtime's own target plan.
                    object resolver = scatterRuntime.GetField("Targets", Any).GetValue(null);
                    var native = ((IEnumerable)resolver.GetType().GetMethods(Any).Single(method => method.Name == "Resolve" &&
                            method.GetParameters().Length == 2 && method.GetParameters()[1].ParameterType == typeof(UnitEntityData))
                        .Invoke(resolver, new object[] { slinger, hit })).Cast<UnitEntityData>().Where(unit => unit != null).ToArray();
                    row["nativeTargets"] = new JArray(native.Select(unit => unit.UniqueId));
                    row["shooter"] = slinger.UniqueId;
                    var units = new[] { hit, miss, large, ally, neutral }.Where(u=>u!=null).ToArray();
                    row["relations"]=new JArray(units.Select(u=>Relations25(slinger,u)));
                    if(code==5) Expect(neutral!=null && !slinger.IsEnemy(neutral) && !slinger.IsAlly(neutral) &&
                        slinger.IsAlly(ally),"scatter requires ally and neutral from live wielder");
                    var before = units.Select(unit => unit == null ? 0 : unit.Descriptor.Damage).ToArray();
                    var tape = new CartridgeSaves();
                    foreach (var unit in units) { observer.Units.Add(unit); tape.Tracked.Add(unit); }
                    var attacks = new JArray();
                    row["attacks"] = attacks;
                    int damageIndex = observer.Damage.Count;
                    row["allyNonEnemy"] = !slinger.IsEnemy(ally);
                    Expect((bool)row["allyNonEnemy"] && slinger.IsEnemy(large) && slinger.IsEnemy(hit) && slinger.IsEnemy(miss),
                        "recipient faction mismatch");
                    Kingmaker.PubSubSystem.EventBus.Subscribe(tape);
                    int naturalSeed = SeedD20(19);
                    int[] forced = Enumerable.Repeat(19, Math.Max(1, native.Length)).ToArray();
                    string error = null;
                    Game.Instance.IsPaused = false;
                    int fansBefore=Convert.ToInt32(ProductStatic(CueType,"Fans"));
                    row["releaseFrame"]=Time.frameCount;
                    row["paused"]=Game.Instance.IsPaused;
                    row["origin"]=slinger.Position.ToString();
                    row["aim"]=hit.Position.ToString();
                    try
                    {
                        scatterRuntime.GetMethods(Any).Single(method => method.Name == "Execute" &&
                            method.GetParameters()[1].ParameterType == typeof(UnitEntityData))
                            .Invoke(null, new object[] { slinger, hit,
                                (Action<RuleAttackWithWeapon>)(attack =>
                                {
                                    UnityEngine.Random.InitState(naturalSeed);
                                    Kingmaker.RuleSystem.Rulebook.Trigger(attack);
                                    attacks.Add(new JObject { ["id"] = attack.Target.UniqueId, ["hit"] = attack.AttackRoll.IsHit,
                                        ["natural"] = (int)attack.AttackRoll.Roll });
                                }),
                                forced });
                    }
                    catch (TargetInvocationException exception) { error = (exception.InnerException ?? exception).Message; }
                    finally { Kingmaker.PubSubSystem.EventBus.Unsubscribe(tape); }
                    row["saves"] = tape.Rows;
                    // Splash is synchronous. The base projectile resolves on later game frames.
                    // Keep every actor present and observe both streams before comparing totals.
                    row["firedAt"] = Game.Instance.TimeController.GameTime.Ticks;
                    if(test==2 || test==5 || test==-5)
                    {
                        foreach(var w in CaptureGc(comparison,"scatter-"+test+"-release")) yield return w;
                        foreach(var w in Frames(3)) yield return w;
                        foreach(var w in CaptureGc(comparison,"scatter-"+test+"-travel")) yield return w;
                    }
                    row["dragonFans"]=Convert.ToInt32(ProductStatic(CueType,"Fans"))-fansBefore;
                    Expect((int)row["dragonFans"]==0,"scatter leaked Dragon fan");
                    yield return GameSeconds(1.25);
                    row["settledAt"] = Game.Instance.TimeController.GameTime.Ticks;
                    row["packets"] = new JArray(observer.Damage.Skip(damageIndex).Where(x =>
                        (string)x["sourceId"] == slinger.UniqueId && units.Any(u => u.UniqueId == (string)x["targetId"])));

                    Game.Instance.IsPaused = true;
                    row["error"] = error;
                    row["lastDelivery"] = (string)ProductStatic(GunChemistRuntimeType, "LastDelivery");
                    row["hit"] = RiderState(hit, before[0]);
                    row["miss"] = RiderState(miss, before[1]);
                    row["large"] = large == null ? null : RiderState(large, before[2]);
                    row["ally"] = RiderState(ally, before[3]);
                    row["itemAfter"] = ItemProof(gun);
                    Expect(error == null && (int)row["itemAfter"]["loadedRounds"] == 0,
                        "scatter " + code + ": discharge failed " + error);
                    CheckScatterRecipient(row, "hit", hit, code, false, precise);
                    CheckScatterRecipient(row, "miss", miss, code, false, precise);
                    CheckScatterRecipient(row, "large", large, code, false, precise);
                    CheckScatterRecipient(row, "ally", ally, code, true, precise);
                    if(neutral!=null)
                    {
                        row["neutral"]=RiderState(neutral,before[4]);
                        CheckScatterRecipient(row,"neutral",neutral,code,true,precise);
                    }
                    foreach (UnitEntityData unit in units) if (unit != null) RemoveWitness(unit);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                }

                if (!cursesOnly) chemist.Descriptor.AddFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("5c396342f614dd644a48c3af08d79701"));
                // Direct shots by the chemist: ongoing effects over following rounds, the four curses, a persisting curse choice.
                var pistol = new ItemEntityWeapon(Firearm("Pistol"));
                chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
                chemist.Body.CurrentHandEquipmentSetIndex = 0;
                ActivatableAbility next = Toggle(chemist);
                Func<int, ActivatableAbility> toggle = code => Owned(chemist, (BlueprintActivatableAbility)toggles[code]);
                foreach (var plan in new[] { new KeyValuePair<string, int>("delayedAcid", 2), new KeyValuePair<string, int>("burning", 12),
                    new KeyValuePair<string, int>("curseDeterioration", 8), new KeyValuePair<string, int>("curseFeebleBody", 9),
                    new KeyValuePair<string, int>("curseIdiocy", 10), new KeyValuePair<string, int>("curseWeakness", 11),
                    new KeyValuePair<string, int>("curseChoicePersists", 9), new KeyValuePair<string, int>("curseIdiocySaved", 10) })
                {
                    bool curse = plan.Key.StartsWith("curse", StringComparison.Ordinal);
                    if (cursesOnly && !curse) continue;
                    var row = new JObject();
                    rows["direct-" + plan.Key] = row;
                    UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    Pin(target, true);
                    Game.Instance.IsPaused = true;
                    foreach (ActivatableAbility armed in chemist.Descriptor.ActivatableAbilities.Enumerable.ToArray())
                        if (armed.IsOn && armed.Blueprint.name.StartsWith("KMG_GunChemist_Conversion_")) armed.IsOn = false;
                    chemist.Descriptor.Resources.Restore(resource);
                    SetState(pistol, EmptyNormal());
                    toggle(plan.Value).IsOn = true;
                    next.IsOn = true;
                    row["load"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    if (plan.Key == "curseChoicePersists")
                    {
                        // The choice is captured in the loaded item's record: switching the toggle afterwards changes nothing.
                        toggle(11).IsOn = true;
                        row["toggleAfterLoad"] = "weakness";
                    }
                    int before = target.Descriptor.Damage;
                    // 063802Z correctly saved against Idiocy. Low Wisdom alone does not guarantee a failed save.
                    bool save = plan.Key == "curseIdiocySaved";
                    var checks = new CartridgeSaves();
                    if (curse)
                    {
                        target.Descriptor.Stats.SaveWill.AddModifier(save ? 100 : -100, (GameLogicComponent)null,
                            ModifierDescriptor.UntypedStackable);
                        checks.Tracked.Add(target);
                        Kingmaker.PubSubSystem.EventBus.Subscribe(checks);
                    }
                    try
                    {
                        foreach (object wait in FireHeld(chemist, target, rows, "directShot-" + plan.Key)) yield return wait;
                    }
                    finally { if (curse) Kingmaker.PubSubSystem.EventBus.Unsubscribe(checks); }
                    if (curse)
                    {
                        row["saves"] = checks.Rows;
                        row["target"] = target.UniqueId;
                        Expect(checks.Rows.Count == 1 && checks.Count(target, "Will", 20) == 1 &&
                            (bool)checks.Rows[0]["passed"] == save && (long)rows["directShot-" + plan.Key]["deliveriesDelta"] == 1,
                            plan.Key + ": missing direct delivery or discriminating Will save");
                    }
                    row["afterShot"] = RiderState(target, before);
                    int afterShot = target.Descriptor.Damage;
                    if (plan.Key == "delayedAcid" || plan.Key == "burning")
                    {
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(13.0);
                        Game.Instance.IsPaused = true;
                        row["laterRounds"] = RiderState(target, afterShot);
                    }
                    row["curseBuffs"] = new JArray(CurseBuffGuids.Select(guid => HasBuffGuid(target, guid)));
                    RemoveWitness(target);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                }
                if (!cursesOnly) Expect((bool)rows["direct-delayedAcid"]["afterShot"]["delayedAcid"] && (int)rows["direct-delayedAcid"]["laterRounds"]["damage"] > 0,
                    "delayed acid: the rider was not applied or dealt nothing in the following rounds");
                if (!cursesOnly) Expect((bool)rows["direct-burning"]["afterShot"]["burning"] && (int)rows["direct-burning"]["laterRounds"]["damage"] > 0,
                    "burning: the rider was not applied or dealt nothing in the following rounds");
                string[] curses = { "curseDeterioration", "curseFeebleBody", "curseIdiocy", "curseWeakness" };
                for (int index = 0; index < curses.Length; index++)
                    Expect((bool)rows["direct-" + curses[index]]["curseBuffs"][index] &&
                        ((JArray)rows["direct-" + curses[index]]["curseBuffs"]).Count(value => (bool)value) == 1,
                        curses[index] + ": not exactly its own curse");
                // The delivered conversion names the loaded item's choice (Feeble Body) although Weakness was armed at firing;
                // the curse itself may be saved against.
                string persisted = (string)rows["directShot-curseChoicePersists"]["lastDelivery"] ?? "";
                Expect(persisted.Contains("conversion=cursed-bomb.feeble-body") && !(bool)rows["direct-curseChoicePersists"]["curseBuffs"][3],
                    "curse choice: the loaded item's Feeble Body was replaced by the toggle switched after loading");

                Expect(!((JArray)rows["direct-curseIdiocySaved"]["curseBuffs"]).Any(value => (bool)value) &&
                    ((string)rows["directShot-curseIdiocySaved"]["lastDelivery"] ?? "").Contains("rider=saved"),
                    "a successful Will save must prevent the curse");
                if (cursesOnly) yield break;

                // Transferred own-spell dispel: creator A (the chemist), shooter B (the Gunslinger), and the casters.
                foreach (ActivatableAbility armed in chemist.Descriptor.ActivatableAbilities.Enumerable.ToArray())
                    if (armed.IsOn && armed.Blueprint.name.StartsWith("KMG_GunChemist_Conversion_")) armed.IsOn = false;
                var dispelRow = new JObject();
                rows["transferredDispel"] = dispelRow;
                UnitEntityData victim = Dummy(slinger, slinger.Position + slinger.OrientationDirection * 5f);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                Pin(victim, false);
                Game.Instance.IsPaused = true;
                // A's own effect at caster level 25 (no roll can beat it), a stronger foreign effect at 26, and a shooter-owned
                // effect at 25 (creator-foreign: it must not be dispelled automatically).
                SpellEffect(victim, StaggeredGuid, 26);
                SpellEffectBy(chemist, victim, DazzledSpellEffectGuid, 25);
                SpellEffectBy(slinger, victim, BlindSpellEffectGuid, 25);
                Owned(chemist, (BlueprintActivatableAbility)Member(set, "DispellingToggle")).IsOn = true;
                ItemEntityWeapon dispelGun = InfusedHandOver(chemist, slinger, "Pistol", resource, "Normal");
                Owned(chemist, (BlueprintActivatableAbility)Member(set, "DispellingToggle")).IsOn = false;
                dispelRow["load"] = ItemProof(dispelGun);
                foreach (object wait in FireHeld(slinger, victim, rows, "transferredDispelShot")) yield return wait;
                Func<string, bool> fromSpell = guid => victim.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == guid &&
                    ((Kingmaker.UnitLogic.Buffs.Buff)fact).IsFromSpell);
                dispelRow["delivery"] = (string)rows["transferredDispelShot"]["lastDelivery"];
                dispelRow["creatorOwnGone"] = !fromSpell(DazzledSpellEffectGuid);
                dispelRow["foreignKept"] = fromSpell(StaggeredGuid);
                dispelRow["shooterOwnedKept"] = fromSpell(BlindSpellEffectGuid);
                Expect((bool)dispelRow["creatorOwnGone"] && (bool)dispelRow["foreignKept"] && (bool)dispelRow["shooterOwnedKept"],
                    "transferred dispel: the creator's own effect was not dispelled automatically, or a creator-foreign effect was");

                var photos = new JArray();
                rows["screenshots"] = photos;
                foreach (object w in CaptureDispelLog(rows, photos, false)) yield return w;

                RemoveWitness(victim);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);
                var pairedTarget = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                yield return GameSeconds(0.5);
                Pin(pairedTarget, true);
                Game.Instance.IsPaused = true;
                SpellEffectBy(chemist, pairedTarget, DazzledSpellEffectGuid, 25);
                // InfusedHandOver switched the creator to the now-empty second set.
                chemist.Body.CurrentHandEquipmentSetIndex = 0;
                Expect(ReferenceEquals(chemist.Body.PrimaryHand.MaybeWeapon, pistol), "paired pistol missing");
                toggle(5).IsOn = true;
                Owned(chemist, (BlueprintActivatableAbility)Member(set, "DispellingToggle")).IsOn = true;
                PrepareLoad(chemist, pistol, resource, next, true);
                rows["pairedLoad"] = ItemProof(pistol);
                Expect((string)rows["pairedLoad"]["layerStatus"] == "Present" &&
                    ((string)rows["pairedLoad"]["record"] ?? "").Contains("modifier=5;"), "Blinding load missing");
                foreach (object w in FireHeld(chemist, pairedTarget, rows, "pairedShot")) yield return w;
                Expect((long)rows["pairedShot"]["deliveriesDelta"] == 1 &&
                    ((string)rows["pairedShot"]["lastDelivery"] ?? "").Contains("target=" + pairedTarget.UniqueId) &&
                    !pairedTarget.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint.AssetGuid == DazzledSpellEffectGuid &&
                        ((Kingmaker.UnitLogic.Buffs.Buff)b).IsFromSpell), "paired spell removal or delivery missing");
                foreach (object w in CaptureDispelLog(rows, photos, true)) yield return w;
            }
            finally
            {
                ammo.Dispose();
                Game.Instance.IsPaused = true;
            }
        }
    }
}
