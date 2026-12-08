using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Save/load of per-item pistol state and live feat ownership on the fixture's main character (the written save is
    /// this session's own disposable save). Setup: two copies of the mundane pistol in set 0, one loaded with a paper
    /// cartridge, one Broken and empty; Quick Draw, Gun Twirling, Dazzling Display and Weapon Focus (Pistol) added.
    /// Check (fresh process, the written save): each item keeps its own state; the feats and the granted feint remain;
    /// Quick Draw is effective.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static object PaperLoaded()
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object profile = ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", "PaperCartridge");
            object paper = Member(profile, "LoadedAmmunition");
            object normal = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Normal");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            return stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new[] { schema, 1, paper, normal });
        }

        private static object BrokenEmpty()
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object broken = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Broken");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            return stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new[] { schema, 0, null, broken });
        }

        private static void SetState(ItemEntityWeapon weapon, object state)
        {
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            MethodInfo set = service.GetType().GetMethods(Any).Single(m => m.Name == "Set" && m.GetParameters().Length == 2);
            set.Invoke(service, new[] { (object)weapon, state });
        }

        private static JObject FullState(ItemEntityWeapon weapon)
        {
            if (weapon == null) return null;
            object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
            var arguments = new object[] { weapon, null, null };
            if (!(bool)service.GetType().GetMethod("TryGetExisting", Any).Invoke(service, arguments))
                return new JObject { ["blueprint"] = weapon.Blueprint.name, ["state"] = "none: " + arguments[2] };
            object state = Member(Member(arguments[1], "Repository"), "State");
            object ammo = Member(state, "LoadedAmmunition");
            return new JObject
            {
                ["blueprint"] = weapon.Blueprint.name,
                ["loadedRounds"] = JToken.FromObject(Member(state, "LoadedRounds")),
                ["loadedAmmunition"] = ammo == null ? null : ammo.ToString(),
                ["condition"] = Member(state, "Condition").ToString()
            };
        }

        private static JObject Ownership(UnitEntityData unit)
        {
            return new JObject
            {
                ["quickDrawFallback"] = HasFeat(unit, FallbackQuickDraw),
                ["quickDrawProvider"] = HasFeat(unit, ProviderQuickDraw),
                ["effectiveQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime").GetMethod("HasQuickDraw", Any)
                    .Invoke(null, new object[] { unit.Descriptor }),
                ["gunTwirling"] = HasFeat(unit, GunTwirlingFeat),
                ["feintGranted"] = unit.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GunTwirlingFeintAbility)) != null,
                ["dazzlingDisplay"] = HasFeat(unit, DazzlingDisplayFeature)
            };
        }

        private IEnumerator<object> DualPistolPersistSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem();
            if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem();
            var primary = new ItemEntityWeapon(Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            main.Body.PrimaryHand.InsertItem(primary);
            main.Body.SecondaryHand.InsertItem(secondary);
            SetState(primary, PaperLoaded());
            SetState(secondary, BrokenEmpty());
            var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw) ?? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            AddFeat(main, quickDraw.AssetGuid);
            AddFeat(main, DazzlingDisplayFeature);
            AddFeat(main, WeaponFocusParametrized, PistolFocusParam());
            AddFeat(main, GunTwirlingFeat);
            Record["before"] = new JObject { ["primary"] = FullState(primary), ["secondary"] = FullState(secondary),
                ["sameBlueprint"] = ReferenceEquals(primary.Blueprint, secondary.Blueprint), ["ownership"] = Ownership(main) };
            yield return GameSeconds(0.2);
        }

        private IEnumerator<object> DualPistolPersistCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            Record["after"] = new JObject
            {
                ["primary"] = FullState(main.Body.PrimaryHand.MaybeWeapon),
                ["secondary"] = FullState(main.Body.SecondaryHand.MaybeWeapon),
                ["distinctItems"] = !ReferenceEquals(main.Body.PrimaryHand.MaybeWeapon, main.Body.SecondaryHand.MaybeWeapon),
                ["ownership"] = Ownership(main)
            };
            yield return GameSeconds(0.2);
        }
    }
}
