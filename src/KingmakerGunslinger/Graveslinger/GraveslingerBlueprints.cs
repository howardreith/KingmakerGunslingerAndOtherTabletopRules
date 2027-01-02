using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.GunChemist;
using UnityEngine;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>
    /// The Graveslinger archetype and everything it owns. It is registered on the first update after the main content, in one
    /// registry of its own: all of it or nothing. A failure here leaves the Gunslinger and the other archetypes as they are.
    /// </summary>
    internal static class GraveslingerBlueprints
    {
        internal const string BulletSymbol = "KMG.Graveslinger.GhostbaneBullet", PrepareSymbol = "KMG.Graveslinger.PrepareGhostbane",
            UseSymbol = "KMG.Graveslinger.UseGhostbane", UseMarkerSymbol = "KMG.Graveslinger.UseGhostbaneMarker",
            PreparedSymbol = "KMG.Graveslinger.PreparedToday", ShotSymbol = "KMG.Graveslinger.GhostbaneShot",
            AwarenessSymbol = "KMG.Graveslinger.SupernaturalAwareness", AnchorSymbol = "KMG.Graveslinger.EctoplasmicAnchor",
            AnchoredSymbol = "KMG.Graveslinger.Semicorporeal", HunterSymbol = "KMG.Graveslinger.UndeadHunter",
            StaggerSymbol = "KMG.Graveslinger.StaggeringShot", ArchetypeSymbol = "KMG.Graveslinger.Archetype";
        internal static readonly string[] MarkSymbols = { "KMG.Graveslinger.GhostbaneStack", "KMG.Graveslinger.GhostbaneBarrel1", "KMG.Graveslinger.GhostbaneBarrel2" };
        internal static readonly string[] TierSymbols = { "KMG.Graveslinger.DeedsLevel1", "KMG.Graveslinger.DeedsLevel7", "KMG.Graveslinger.DeedsLevel11", "KMG.Graveslinger.DeedsLevel15" };
        private const string BlindFightGuid = "4e219f5894ad0ea4daa0699e28c37b1d", UndeadGuid = "734a29b693e9ec346ba2951b27987e33",
            IncorporealGuid = "c4a7f98d743bc784c9d4cf2105852c39", StaggeredGuid = "df3950af5a783bd4d91ab73eb8fa0fd3",
            BonusFeatsGuid = "41c8486641f7d6d4283ca9dae4147a9f";

        internal const string ShotText =
            "Once per day, you can turn Lead Balls into Ghostbane Bullets with grave dirt and powdered bone. You make up to your Gunslinger level + your Wisdom modifier (at least 1). " +
            "This takes 10 minutes outside combat. The bullets last 24 hours and then become Lead Balls again. When you fire one you made, it counts as ghost touch against incorporeal undead. " +
            "Anyone else fires it as an ordinary bullet. Scatter shots and cones get no benefit.";
        internal const string AwarenessText =
            "You gain Blind-Fight. While you have at least 1 grit, you can act in a surprise round that incorporeal undead begin, even if you did not notice them. Only turn-based combat has surprise rounds.";
        internal const string AnchorText =
            "When you hit an incorporeal undead creature with your Ghostbane Bullet, it must succeed at a Will save (DC 10 + half your Gunslinger level + your Wisdom modifier) or become semicorporeal for 1 round. " +
            "It then takes half damage from nonmagical attacks and full damage from magic weapons, spells, and spell-like and supernatural abilities, whoever uses them.";
        internal const string HunterText =
            "Your Ghostbane Bullets are bane against all undead: a +2 bonus on attack and damage rolls, and 2d6 more damage. A weapon that is already bane against the target gains nothing more.";
        internal const string StaggerText =
            "When you confirm a critical hit on an undead creature with your Ghostbane Bullet, it is staggered for 1 round, with no saving throw.";
        internal const string UseText =
            "While this is on, you reload with your own Ghostbane Bullets and Black Powder Charges. Each barrel keeps its own bullet.";

        private static ModContext _context;

        internal static string Status { get; private set; }
        internal static BlueprintItem Bullet { get; private set; }
        internal static BlueprintAbility Prepare { get; private set; }
        internal static BlueprintActivatableAbility UseGhostbane { get; private set; }
        internal static BlueprintFeature Prepared { get; private set; }
        internal static BlueprintWeaponEnchantment[] Marks { get; private set; }
        internal static BlueprintFeature GhostbaneShot { get; private set; }
        internal static BlueprintFeature Awareness { get; private set; }
        internal static BlueprintFeature Anchor { get; private set; }
        internal static BlueprintBuff Anchored { get; private set; }
        internal static BlueprintFeature Hunter { get; private set; }
        internal static BlueprintFeature Stagger { get; private set; }
        internal static BlueprintBuff Staggered { get; private set; }
        internal static BlueprintFeature BlindFight { get; private set; }
        internal static BlueprintUnitFact Undead { get; private set; }
        internal static BlueprintUnitFact Incorporeal { get; private set; }
        internal static BlueprintArchetype Archetype { get; private set; }

        /// <summary>Gunslinger levels only. Other classes don't count.</summary>
        internal static int Level(UnitDescriptor unit)
        {
            return unit.Progression.GetClassLevel(BlueprintBootstrap.GunslingerClass.CharacterClass);
        }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += Update;
        }

        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            if (BlueprintBootstrap.IsFailed) { Status = "blocked"; return; }
            try
            {
                Status = Initialize(BlueprintBootstrap.Library);
                _context.ModEntry.OnUpdate += Sweep;
                _context.Logger.Info("graveslinger", "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure("graveslinger", "initialize.failed", "The Graveslinger is not offered; the other archetypes continue.", exception);
            }
        }

        private static void Sweep(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            try { GhostbaneStock.Update(); }
            catch (Exception exception)
            {
                _context.ModEntry.OnUpdate -= Sweep;
                _context.Logger.Failure("graveslinger", "expiry.failed", "Expired bullets keep their name until the next start. They give no benefit.", exception);
            }
        }

        private static string Initialize(LibraryScriptableObject library)
        {
            GhostbaneMark.VerifyContract();
            SupernaturalAwarenessPatch.VerifyContract();
            GunslingerClassBlueprintSet g = BlueprintBootstrap.GunslingerClass;
            BasicAmmunitionBlueprintSet ammunition = BlueprintBootstrap.BasicAmmunition;
            BlueprintFeature blindFight = BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, BlindFightGuid, "native Blind-Fight");
            BlueprintUnitFact undead = RequireFact(library, UndeadGuid, "native undead type"), incorporeal = RequireFact(library, IncorporealGuid, "native incorporeal subtype");
            BlueprintBuff staggered = BlueprintLibraryLookup.RequireExact<BlueprintBuff>(library, StaggeredGuid, "native Staggered");
            BlueprintFeatureSelection bonusFeats = BlueprintLibraryLookup.RequireExact<BlueprintFeatureSelection>(library, BonusFeatsGuid, "native Fighter combat-feat selection");
            if (!g.Progression.LevelEntries[GraveslingerPolicy.AwarenessLevel - 1].Features.Contains(bonusFeats))
                throw new InvalidOperationException("The Gunslinger has no bonus feat at level 4.");

            var registry = new BlueprintRegistry(library,
                BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
            try
            {
                BlueprintWeaponEnchantment[] marks = MarkSymbols.Select(symbol => registry.Register(symbol,
                    () => GunChemistBlueprints.CreateInfusionEnchantment(symbol.Replace("KMG.", "KMG_").Replace('.', '_')))).ToArray();
                // Its value is that of the Lead Ball it was and will be again.
                BlueprintItem bullet = registry.Register(BulletSymbol, () => AlchemicalCartridgeRuntime.CreateItem(ammunition.Source, BlueprintItemAccess.Resolve(),
                    "KMG_GhostbaneBullet_Item", "KMG.Item.GhostbaneBullet", "Ghostbane Bullet",
                    "A Lead Ball prepared with grave dirt and powdered bone. Turn on Use Ghostbane Bullets to load it with a Black Powder Charge.",
                    ammunition.LeadBall.Cost, ammunition.LeadBall.Icon));
                BlueprintFeature prepared = registry.Register(PreparedSymbol, () =>
                {
                    BlueprintFeature value = Feature("KMG_Graveslinger_PreparedToday", "Ghostbane Bullets Prepared", "You have prepared Ghostbane Bullets since your last rest.");
                    value.HideInUI = value.HideInCharacterSheetAndLevelUp = true;
                    return value;
                });
                BlueprintAbility prepare = registry.Register(PrepareSymbol, CreatePrepare);
                BlueprintBuff useMarker = registry.Register(UseMarkerSymbol,
                    () => AlchemicalCartridgeRuntime.CreateMarker("KMG_UseGhostbane_Buff", "Use Ghostbane Bullets"));
                BlueprintActivatableAbility use = registry.Register(UseSymbol, () => AlchemicalCartridgeRuntime.CreateSelector("KMG_UseGhostbane_ActivatableAbility",
                    "KMG.Graveslinger.UseGhostbane", "Use Ghostbane Bullets", UseText, useMarker, null));
                BlueprintFeature shot = registry.Register(ShotSymbol, () =>
                {
                    BlueprintFeature value = Feature("KMG_Graveslinger_GhostbaneShot", "Ghostbane Shot", ShotText);
                    var facts = ScriptableObject.CreateInstance<AddFacts>();
                    facts.name = "$KMG_GhostbaneShot_Abilities";
                    facts.Facts = new BlueprintUnitFact[] { prepare, use };
                    var logic = ScriptableObject.CreateInstance<GhostbaneShotLogic>();
                    logic.name = "$KMG_GhostbaneShot_Shots";
                    value.ComponentsArray = new BlueprintComponent[] { facts, logic };
                    return value;
                });
                BlueprintFeature awareness = registry.Register(AwarenessSymbol, () => Feature("KMG_Graveslinger_SupernaturalAwareness", "Supernatural Awareness", AwarenessText));
                BlueprintFeature anchor = registry.Register(AnchorSymbol, () => Feature("KMG_Graveslinger_EctoplasmicAnchor", "Ectoplasmic Anchor", AnchorText));
                BlueprintBuff anchored = registry.Register(AnchoredSymbol, CreateAnchored);
                BlueprintFeature hunter = registry.Register(HunterSymbol, () => Feature("KMG_Graveslinger_UndeadHunter", "Undead Hunter", HunterText));
                BlueprintFeature stagger = registry.Register(StaggerSymbol, () => Feature("KMG_Graveslinger_StaggeringShot", "Staggering Shot", StaggerText));
                string[] tierTexts = {
                    "You learn Ghostbane Shot, Gunslinger's Dodge, and Quick Clear.",
                    "You learn Ectoplasmic Anchor, Dead Shot, and Targeting deeds.",
                    "You learn Undead Hunter, Expert Loading, and Lightning Reload.",
                    "You learn Staggering Shot and Slinger’s Luck. While you have at least 1 grit, Evasive grants you Evasion, Uncanny Dodge and Improved Uncanny Dodge." };
                BlueprintFeature[] tiers = TierSymbols.Select((symbol, index) => registry.Register(symbol, () => Feature(
                    "KMG_Graveslinger_Deeds_Level_" + DeedTierBlueprints.Levels[index], "Graveslinger Deeds — Level " + DeedTierBlueprints.Levels[index], tierTexts[index]))).ToArray();
                BlueprintArchetype archetype = registry.Register(ArchetypeSymbol, () => CreateArchetype(g, bonusFeats, shot, awareness, blindFight, anchor, hunter, stagger, tiers));
                OwnedIconAssignments.ApplyLate(registry, BulletSymbol, PrepareSymbol, UseSymbol, ShotSymbol, AwarenessSymbol, AnchorSymbol, AnchoredSymbol, HunterSymbol, StaggerSymbol);

                // From here on the rules know these, also for a character who already has them while new content is off.
                Undead = undead; Incorporeal = incorporeal; Staggered = staggered; BlindFight = blindFight;
                Prepare = prepare; Prepared = prepared; Anchored = anchored; Awareness = awareness; Anchor = anchor; Hunter = hunter; Stagger = stagger;
                Marks = marks; Bullet = bullet; UseGhostbane = use; GhostbaneShot = shot; Archetype = archetype;
                if (!_context.FeatureModules.Active.Gunslinger) return "registered;offered=False";
                g.CharacterClass.Archetypes = g.CharacterClass.Archetypes.Concat(new[] { archetype }).ToArray();
                PlayerFacingPresentation.ApplyArchetypes(g.CharacterClass, g.CharacterClass.Icon);
                return "ready;offered=True";
            }
            catch
            {
                if (Archetype != null) g.CharacterClass.Archetypes = g.CharacterClass.Archetypes.Where(value => !ReferenceEquals(value, Archetype)).ToArray();
                Marks = null; Bullet = null; UseGhostbane = null; GhostbaneShot = null; Archetype = null; Prepare = null; Prepared = null;
                Anchored = null; Awareness = null; Anchor = null; Hunter = null; Stagger = null;
                registry.RollbackAll();
                throw;
            }
        }

        private static BlueprintUnitFact RequireFact(LibraryScriptableObject library, string guid, string what)
        {
            BlueprintScriptableObject value;
            var fact = library.BlueprintsByAssetId.TryGetValue(guid, out value) ? value as BlueprintUnitFact : null;
            if (fact == null) throw new InvalidOperationException("Missing " + what + ": " + guid);
            return fact;
        }

        private static BlueprintFeature Feature(string internalName, string name, string description)
        {
            var value = ScriptableObject.CreateInstance<BlueprintFeature>();
            value.name = internalName;
            value.Ranks = 1;
            value.IsClassFeature = true;
            value.ComponentsArray = Array.Empty<BlueprintComponent>();
            string key = internalName.Replace('_', '.');
            BlueprintUnitFactAccess.Resolve().Configure(value, LocalizationService.Create(key + ".Name", name), LocalizationService.Create(key + ".Description", description), null);
            return value;
        }

        private static BlueprintAbility CreatePrepare()
        {
            const string key = "KMG.Graveslinger.PrepareGhostbane";
            var value = ScriptableObject.CreateInstance<BlueprintAbility>();
            value.name = "KMG_PrepareGhostbane_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(value, LocalizationService.Create(key + ".Name", "Prepare Ghostbane Bullets"),
                LocalizationService.Create(key + ".Description", "Once per day, outside combat, spend 10 minutes to turn Lead Balls into Ghostbane Bullets, " +
                    "up to your Gunslinger level + your Wisdom modifier (at least 1). You see the number before you confirm. The bullets last 24 hours."), null);
            value.Type = AbilityType.Extraordinary;
            value.Range = AbilityRange.Personal;
            value.CanTargetSelf = true;
            value.ActionType = UnitCommand.CommandType.Free;
            value.SetIsFullRoundAction(false);
            value.NeedEquipWeapons = false;
            value.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            value.ResourceAssetIds = Array.Empty<string>();
            value.LocalizedDuration = LocalizationService.Create(key + ".Duration", "24 hours");
            value.LocalizedSavingThrow = LocalizationService.Create(key + ".Save", "None");
            var logic = ScriptableObject.CreateInstance<PrepareGhostbaneLogic>();
            logic.name = "$KMG_PrepareGhostbane";
            value.ComponentsArray = new BlueprintComponent[] { logic };
            return value;
        }

        private static BlueprintBuff CreateAnchored()
        {
            const string key = "KMG.Graveslinger.Semicorporeal";
            var value = ScriptableObject.CreateInstance<BlueprintBuff>();
            value.name = "KMG_Graveslinger_Semicorporeal_Buff";
            BlueprintUnitFactAccess.Resolve().Configure(value, LocalizationService.Create(key + ".Name", "Semicorporeal"),
                LocalizationService.Create(key + ".Description", "This incorporeal creature takes half damage from nonmagical attacks and full damage from magic weapons, spells, and spell-like and supernatural abilities."), null);
            value.ComponentsArray = Array.Empty<BlueprintComponent>();
            value.Stacking = StackingType.Replace;
            value.FxOnStart = new PrefabLink();
            value.FxOnRemove = new PrefabLink();
            value.ResourceAssetIds = Array.Empty<string>();
            return value;
        }

        private static BlueprintArchetype CreateArchetype(GunslingerClassBlueprintSet g, BlueprintFeatureSelection bonusFeats, BlueprintFeature shot,
            BlueprintFeature awareness, BlueprintFeature blindFight, BlueprintFeature anchor, BlueprintFeature hunter, BlueprintFeature stagger, BlueprintFeature[] tiers)
        {
            var value = ScriptableObject.CreateInstance<BlueprintArchetype>();
            value.name = "KMG_Graveslinger_Archetype";
            value.LocalizedName = LocalizationService.Create("KMG.Graveslinger.Name", "Graveslinger");
            value.LocalizedDescription = LocalizationService.Create("KMG.Graveslinger.Description",
                "A graveslinger hunts the restless dead. They prepare bullets that strike ghosts as if they were solid, and later pin such creatures down for their allies.");
            value.OverrideAttributeRecommendations = true;
            value.RecommendedAttributes = new[] { StatType.Dexterity, StatType.Wisdom };
            value.NotRecommendedAttributes = Array.Empty<StatType>();
            FieldInfo parent = typeof(BlueprintArchetype).GetField("m_ParentClass", BindingFlags.Instance | BindingFlags.NonPublic);
            if (parent == null) throw new MissingFieldException(typeof(BlueprintArchetype).FullName, "m_ParentClass");
            parent.SetValue(value, g.CharacterClass);
            value.ReplaceStartingEquipment = false;
            value.RemoveFeatures = new[] {
                Entry(1, g.Deadeye.Feature, g.DeedTiers[0]),
                Entry(GraveslingerPolicy.AwarenessLevel, bonusFeats),
                Entry(GraveslingerPolicy.AnchorLevel, g.StartlingShot.Feature, g.DeedTiers[1]),
                Entry(GraveslingerPolicy.HunterLevel, g.BleedingWound.Feature, g.DeedTiers[2]),
                Entry(GraveslingerPolicy.StaggerLevel, g.MenacingShot.Feature, g.DeedTiers[3]) };
            value.AddFeatures = new[] {
                Entry(1, shot, tiers[0]),
                Entry(GraveslingerPolicy.AwarenessLevel, awareness, blindFight),
                Entry(GraveslingerPolicy.AnchorLevel, anchor, tiers[1]),
                Entry(GraveslingerPolicy.HunterLevel, hunter, tiers[2]),
                Entry(GraveslingerPolicy.StaggerLevel, stagger, tiers[3]) };
            value.ComponentsArray = Array.Empty<BlueprintComponent>();
            return value;
        }

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            return new LevelEntry { Level = level, Features = features.ToList() };
        }
    }
}
