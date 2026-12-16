using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist acceptance GC09/GC10, the cartridge cases the effort-3 evidence left open. Flare (a level-8 Gun Chemist,
    /// Int 18, cartridge DC 18, every attack a forced natural 19): a direct target that saves (dazzled, not blinded), a miss
    /// (no condition and no burst for anyone), and a target immune to blindness. Dragon's Breath (seeded shared faces, an
    /// uninfused load so the cartridge packet stands alone): one creature that fails and one that saves in the same cone (12
    /// and 6 for faces 3 and 5 with Savant's +4), double ones (one misfire, no damage), an empty cone (the load expended, no
    /// damage). Infused Dragon's Breath records at Intelligence 14 and 20: the cartridge DC stays 18 while the ordnance DC is
    /// 16 and 19.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private UnitEntityData CartridgeChemist(int intelligence, out ItemEntityWeapon pistol, out ItemEntityWeapon blunderbuss)
        {
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            UnitEntityData chemist = PersistentWitness(Near(3f, intelligence == 18 ? 0f : intelligence * 0.1f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = intelligence;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            pistol = new ItemEntityWeapon(Firearm("Pistol"));
            blunderbuss = new ItemEntityWeapon(Firearm("Blunderbuss"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(blunderbuss);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            return chemist;
        }

        private static string Conditions2(UnitEntityData unit)
        {
            bool blind = unit.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == "187f88d96a0ef464280706b63635f2af" ||
                fact.Blueprint.AssetGuid == BlindSpellEffectGuid);
            bool dazzled = unit.Descriptor.Buffs.RawFacts.Any(fact => fact.Blueprint.AssetGuid == DazzledSpellEffectGuid);
            return blind ? "blinded" : dazzled ? "dazzled" : "none";
        }

        private IEnumerator<object> GunChemistAcceptanceCartridgeEdges()
        {
            Game.Instance.IsPaused = true;
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            object cartridges = Cartridges();
            UnitEntityData chemist = CartridgeChemist(18, out ItemEntityWeapon pistol, out ItemEntityWeapon blunderbuss);
            var ammo = new AmmunitionScope();
            ammo.Exactly(20, 20, 0);
            ItemsCollection inventory = Game.Instance.Player.Inventory;
            inventory.Add((BlueprintItem)Member(cartridges, "Flare"), 10);
            inventory.Add((BlueprintItem)Member(cartridges, "DragonsBreath"), 10);
            ActivatableAbility useFlare = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseFlare"));
            ActivatableAbility useDragon = Activatable(chemist, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
            ActivatableAbility next = Toggle(chemist);
            var rows = new JObject();
            Record["cartridgeEdges"] = rows;
            var saveEvents = new CartridgeSaves();
            rows["saveEvents"] = saveEvents.Rows;
            Kingmaker.PubSubSystem.EventBus.Subscribe(saveEvents);
            Vector3 spot = chemist.Position + chemist.OrientationDirection * 5f;
            try
            {
                Game.Instance.IsPaused = false;
                UnitEntityData warm = Dummy(chemist, spot + new Vector3(0f, 0f, 4f));
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                SetState(pistol, EmptyNormal());
                ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                foreach (object wait in FireHeld(chemist, warm, rows, "warmup")) yield return wait;
                RemoveWitness(warm);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // Flare: a saved direct target, a miss, an immune target.
                foreach (string label in new[] { "flareSaved", "flareMiss", "flareImmune" })
                {
                    var row = new JObject();
                    rows[label] = row;
                    UnitEntityData target = Dummy(chemist, spot);
                    UnitEntityData near = Dummy(chemist, spot + new Vector3(1.5f, 0f, 1.0f));
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    target.Descriptor.Stats.Constitution.BaseValue = label == "flareSaved" ? 60 : 1;
                    near.Descriptor.Stats.Constitution.BaseValue = 1;
                    saveEvents.Tracked.Add(target);
                    saveEvents.Tracked.Add(near);
                    row["targetId"] = target.UniqueId;
                    row["nearId"] = near.UniqueId;
                    if (label == "flareMiss") target.Descriptor.Stats.AC.AddModifier(300, (GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                    if (label == "flareImmune")
                    {
                        var immunity = ResourcesLibrary.GetBlueprints<BlueprintUnitFact>().OrderBy(value => value.AssetGuid, StringComparer.Ordinal)
                            .FirstOrDefault(fact => fact.ComponentsArray.OfType<Kingmaker.UnitLogic.FactLogic.BuffDescriptorImmunity>()
                                .Any(component => (component.Descriptor & Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Blindness) != 0) &&
                                fact.ComponentsArray.Length <= 2);
                        row["immunityFact"] = immunity == null ? null : immunity.name;
                        if (immunity != null) target.Descriptor.AddFact(immunity);
                    }
                    Game.Instance.IsPaused = true;
                    SetState(pistol, EmptyNormal());
                    useFlare.IsOn = true;
                    row["load"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    useFlare.IsOn = false;
                    long halved = Counter(ResolutionRuntimeType, "FlareHalved");
                    Game.Instance.IsPaused = false;
                    foreach (object wait in FireHeld(chemist, target, rows, label + "Shot")) yield return wait;
                    row["halvedDelta"] = Counter(ResolutionRuntimeType, "FlareHalved") - halved;
                    row["resolution"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
                    row["directSaves"] = saveEvents.Count(target, "Fortitude", 18);
                    row["nearSaves"] = saveEvents.Count(near, "Fortitude", 18);
                    row["target"] = Conditions2(target);
                    row["near"] = Conditions2(near);
                    RemoveWitness(target);
                    RemoveWitness(near);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                }
                Expect((string)rows["flareSaved"]["target"] == "dazzled" && (string)rows["flareSaved"]["near"] == "dazzled" &&
                    (long)rows["flareSaved"]["halvedDelta"] == 1, "Flare saved: the direct target was not reduced to dazzled, or the hit was not halved once");
                Expect((string)rows["flareMiss"]["target"] == "none" && (string)rows["flareMiss"]["near"] == "none" &&
                    (long)rows["flareMiss"]["halvedDelta"] == 0 && (int)rows["flareMiss"]["directSaves"] == 0 && (int)rows["flareMiss"]["nearSaves"] == 0, "Flare miss: a condition or a burst followed a miss");
                Expect(rows["flareImmune"]["immunityFact"].Type != JTokenType.Null && (string)rows["flareImmune"]["target"] != "blinded" &&
                    (int)rows["flareImmune"]["directSaves"] == 1 && (int)rows["flareImmune"]["nearSaves"] == 1 &&
                    (string)rows["flareImmune"]["near"] == "dazzled", "Flare immunity: an immune target was blinded, or the burst failed");

                // Dragon's Breath (uninfused): a failed and a saved creature in one cone, double ones, an empty cone.
                chemist.Body.CurrentHandEquipmentSetIndex = 1;
                foreach (var plan in new[] { new KeyValuePair<string, int[]>("dragonSaves", new[] { 3, 5 }),
                    new KeyValuePair<string, int[]>("dragonAllSave", new[]{4,5}),
                    new KeyValuePair<string, int[]>("dragonDoubleOnes", new[] { 1, 1 }), new KeyValuePair<string, int[]>("dragonEmptyCone", new[] { 4, 4 }) })
                {
                    var row = new JObject();
                    rows[plan.Key] = row;
                    UnitEntityData fails = null, saves = null;
                    Vector3 aim = plan.Key == "dragonEmptyCone"
                        ? chemist.Position - chemist.OrientationDirection * 4f : chemist.Position + chemist.OrientationDirection * 4f;
                    if(plan.Key=="dragonAllSave") aim=chemist.Position-chemist.OrientationDirection*4f;
                    if (plan.Key == "dragonEmptyCone")
                    {
                        // A cone pointed behind the shooter can still contain a party member.
                        var resolver = Activator.CreateInstance(Product("KingmakerGunslinger.Scatter.NativeScatterConeTargetResolver"), true);
                        var resolve = resolver.GetType().GetMethod("Resolve", Any, null, new[] { typeof(UnitEntityData), typeof(Vector3) }, null);
                        bool empty = false;
                        for (int angle = 0; angle < 360 && !empty; angle += 10)
                        {
                            aim = chemist.Position + Quaternion.Euler(0, angle, 0) * chemist.OrientationDirection * 4f;
                            var planTargets = (IEnumerable<UnitEntityData>)resolve.Invoke(resolver, new object[] { chemist, aim });
                            empty = !planTargets.Any(unit => unit != null && unit != chemist && !unit.Descriptor.State.IsDead);
                        }
                        row["emptyAimFound"] = empty;
                        if (!empty) { findings.Add("empty cone: no vacant direction in this fixture"); continue; }
                    }
                    if (plan.Key != "dragonEmptyCone")
                    {
                        Vector3 direction=(aim-chemist.Position).normalized;
                        fails = Dummy(chemist, chemist.Position + direction * 2.5f);
                        saves = Dummy(chemist, chemist.Position + direction * 3.5f + new Vector3(0.6f, 0f, 0f));
                        Game.Instance.IsPaused = false;
                        yield return GameSeconds(0.5);
                        fails.Descriptor.Stats.Dexterity.BaseValue = plan.Key=="dragonAllSave"?90:1;
                        saves.Descriptor.Stats.Dexterity.BaseValue = 90;
                    }
                    Game.Instance.IsPaused = true;
                    SetState(blunderbuss, EmptyNormal());
                    useDragon.IsOn = true;
                    row["load"] = ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                    useDragon.IsOn = false;
                    long cones = Counter(ResolutionRuntimeType, "DragonsBreathCones");
                    long misfires = Counter(ResolutionRuntimeType, "DragonsBreathMisfires");
                    int[] taken = { fails == null ? 0 : fails.Descriptor.Damage, saves == null ? 0 : saves.Descriptor.Damage };
                    var camera=UnityEngine.Object.FindObjectOfType<Kingmaker.View.CameraRig>();
                    camera?.ScrollToImmediately((chemist.Position+aim)*.5f);
                    var photos=new JArray();
                    row["frames"]=photos;
                    row["caster"]=chemist.UniqueId;
                    row["origin"]=chemist.Position.ToString();
                    row["aim"]=aim.ToString();
                    row["loaded"]=ItemProof(blunderbuss);
                    int fans=Convert.ToInt32(ProductStatic(CueType,"Fans"));
                    int failures=Convert.ToInt32(ProductStatic(CueType,"Failed"));
                    Game.Instance.IsPaused=false;
                    foreach(var w in Frames(6)) yield return w;
                    foreach(var w in CaptureGc(photos,plan.Key+"-ready")) yield return w;
                    row["releaseFrame"]=Time.frameCount;
                    row["paused"]=Game.Instance.IsPaused;
                    UnityEngine.Random.InitState(SeedD6Pair(plan.Value[0], plan.Value[1]));
                    string error = null;
                    try { Product(ResolutionRuntimeType).GetMethod("Execute", Any).Invoke(null, new object[] { chemist, aim }); }
                    catch (System.Reflection.TargetInvocationException exception) { error = (exception.InnerException ?? exception).Message; }
                    row["error"] = error;
                    row["resolution"] = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
                    row["conesDelta"] = Counter(ResolutionRuntimeType, "DragonsBreathCones") - cones;
                    row["misfiresDelta"] = Counter(ResolutionRuntimeType, "DragonsBreathMisfires") - misfires;
                    row["fanCount"]=Convert.ToInt32(ProductStatic(CueType,"Fans"))-fans;
                    row["lastCue"]=(string)ProductStatic(CueType,"Last");
                    row["classification"]=plan.Key=="dragonDoubleOnes"?"misfire":"success";
                    foreach(var w in Frames(2)) yield return w;
                    foreach(var w in CaptureGc(photos,plan.Key+"-release")) yield return w;
                    if (plan.Key=="dragonSaves")
                    {
                        Game.Instance.IsPaused=true;
                        row["activeAtPause"]=Convert.ToInt32(ProductStatic(CueType,"Active"));
                        foreach(var w in Frames(18)) yield return w;
                        row["activeDuringPause"]=Convert.ToInt32(ProductStatic(CueType,"Active"));
                        Game.Instance.IsPaused=false;
                        Expect((int)row["activeAtPause"]==1 && (int)row["activeDuringPause"]==1,"paused fan lifetime");
                    }
                    foreach(var w in Frames(4)) yield return w;
                    foreach(var w in CaptureGc(photos,plan.Key+"-fan")) yield return w;
                    yield return GameSeconds(1.0);
                    row["activeAfter"]=Convert.ToInt32(ProductStatic(CueType,"Active"));
                    row["fxFailure"]=Convert.ToInt32(ProductStatic(CueType,"Failed"))-failures;
                    Expect(ValidFanReadback(row) && (int)row["activeAfter"]==0 && !(bool)row["paused"] &&
                        ((int)row["fanCount"]==0 || ((string)row["lastCue"]??"").StartsWith("cone/"+chemist.UniqueId+"/")),
                        "unpaused fan outcome "+plan.Key);
                    row["failsTaken"] = fails == null ? 0 : fails.Descriptor.Damage - taken[0];
                    row["savesTaken"] = saves == null ? 0 : saves.Descriptor.Damage - taken[1];
                    row["itemAfter"] = ItemProof(blunderbuss);
                    if (fails != null) RemoveWitness(fails);
                    if (saves != null) RemoveWitness(saves);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(6.5);
                }
                Expect((int)rows["dragonAllSave"]["failsTaken"]==6 && (int)rows["dragonAllSave"]["savesTaken"]==6,
                    "two actual successful saves against 13");
                Expect((long)rows["dragonSaves"]["conesDelta"] == 1 && (int)rows["dragonSaves"]["failsTaken"] == 12 &&
                    (int)rows["dragonSaves"]["savesTaken"] == 6, "Dragon's Breath saves: faces 3 and 5 with Savant +4 did not give 12 and 6");
                Expect((long)rows["dragonDoubleOnes"]["misfiresDelta"] == 1 && (int)rows["dragonDoubleOnes"]["failsTaken"] == 0 &&
                    (int)rows["dragonDoubleOnes"]["savesTaken"] == 0 && (int)rows["dragonDoubleOnes"]["itemAfter"]["loadedRounds"] == 0,
                    "Dragon's Breath double ones: not exactly one misfire with no damage and the load expended");
                Expect((long)rows["dragonEmptyCone"]["conesDelta"] == 1 && (long)rows["dragonEmptyCone"]["misfiresDelta"] == 0 &&
                    (int)rows["dragonEmptyCone"]["itemAfter"]["loadedRounds"] == 0 && (string)rows["dragonEmptyCone"]["error"] == null &&
                    ((string)rows["dragonEmptyCone"]["resolution"] ?? "").Split(';').Contains("targets=0"),
                    "Dragon's Breath empty cone: the discharge did not resolve cleanly with the load expended");

                // Infused Dragon's Breath records: cartridge DC 18 at level 8; ordnance DC 16 (Int 14) and 19 (Int 20).
                foreach (int intelligence in new[] { 14, 20 })
                {
                    UnitEntityData other = CartridgeChemist(intelligence, out ItemEntityWeapon otherPistol, out ItemEntityWeapon otherBlunderbuss);
                    other.Descriptor.Resources.Restore(resource);
                    other.Body.CurrentHandEquipmentSetIndex = 1;
                    ActivatableAbility otherDragon = Activatable(other, (BlueprintActivatableAbility)Member(cartridges, "UseDragonsBreath"));
                    otherDragon.IsOn = true;
                    Toggle(other).IsOn = true;
                    var row = new JObject { ["load"] = ProductReload(other, Ammo("BlackPowder"), Ammo("LeadBall")) };
                    rows["dragonInt" + intelligence] = row;
                    otherDragon.IsOn = false;
                    row["record"] = (string)ItemProof(otherBlunderbuss)["record"];
                    row["cartridgeDc"] = (int)Product(ResolutionRuntimeType).GetMethods(Any)
                        .Single(method => method.Name == "CartridgeDc" && method.GetParameters().Length == 1).Invoke(null, new object[] { other });
                    Vector3 front = other.OrientationDirection;
                    UnitEntityData fails = Dummy(other, other.Position + front * 2.5f);
                    UnitEntityData saves = Dummy(other, other.Position + front * 3.5f);
                    Game.Instance.IsPaused = false;
                    yield return GameSeconds(0.5);
                    fails.Descriptor.Stats.Dexterity.BaseValue = 1;
                    saves.Descriptor.Stats.Dexterity.BaseValue = 90;
                    Game.Instance.IsPaused = true;
                    int beforeFail = fails.Descriptor.Damage, beforeSave = saves.Descriptor.Damage;
                    UnityEngine.Random.InitState(SeedD6Pair(3, 5));
                    Product(ResolutionRuntimeType).GetMethod("Execute", Any).Invoke(null, new object[] { other, other.Position + front * 4f });
                    string outcome = (string)ProductStatic(ResolutionRuntimeType, "LastResolution");
                    row["resolution"] = outcome;
                    row["failedRecipientDamage"] = fails.Descriptor.Damage - beforeFail;
                    row["savedRecipientDamage"] = saves.Descriptor.Damage - beforeSave;
                    row["after"] = ItemProof(otherBlunderbuss);
                    int modifier = (intelligence - 10) / 2;
                    int packet = 8 + modifier, minimum = 4 + modifier;
                    Expect(outcome.Contains("faces=3,5;") && outcome.Contains("dc=18;infused=True;") &&
                        outcome.Contains(":saved=False:cartridge=" + packet + "/" + packet + ":ordnance=" + minimum + "/" + minimum) &&
                        outcome.Contains(":saved=True:cartridge=" + (packet / 2) + "/" + (packet / 2) + ":ordnance=" + minimum + "/" + minimum) &&
                        (int)row["failedRecipientDamage"] == packet + minimum && (int)row["savedRecipientDamage"] == packet / 2 + minimum &&
                        (int)row["after"]["loadedRounds"] == 0, "Int " + intelligence + ": infused mixed-save packets or recipient HP did not match");
                    RemoveWitness(fails);
                    RemoveWitness(saves);
                }
                Expect(((string)rows["dragonInt14"]["record"] ?? "").Contains("dc=16") && (int)rows["dragonInt14"]["cartridgeDc"] == 18,
                    "Int 14: the ordnance DC is not 16 or the cartridge DC is not 18");
                Expect(((string)rows["dragonInt20"]["record"] ?? "").Contains("dc=19") && (int)rows["dragonInt20"]["cartridgeDc"] == 18,
                    "Int 20: the ordnance DC is not 19 or the cartridge DC is not 18");
            }
            finally
            {
                Kingmaker.PubSubSystem.EventBus.Unsubscribe(saveEvents);
                ammo.Dispose();
                Game.Instance.IsPaused = true;
            }
        }
    }
}
