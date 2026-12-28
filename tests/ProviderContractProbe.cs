using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

/// <summary>
/// Asks the compiled production contract about real provider files. It reads the assemblies and runs none of their code.
/// The caller states which requirements a file must fail; nothing is derived from the file.
/// </summary>
public static class ProviderContractProbe
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static |
        BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>Provider methods the reviewed code calls that are deliberately not compared, with the reason.</summary>
    private static readonly Dictionary<string, string> Boundary = new Dictionary<string, string> {
        { "CallOfTheWild.Helpers::CreateString", "text" }, { "CallOfTheWild.Helpers::GetIcon", "picture" },
        { "CallOfTheWild.Main::Error", "log" }, { "ZFavoredClass.Main::DebugError", "log" },
        { "CallOfTheWild.Helpers+GuidStorage::dump", "log" },
        { "ZFavoredClass.Properties.Resources::get_blueprints", "identities, checked live" },
        { "CallOfTheWild.FastSetter::Invoke", "no body" }, { "CallOfTheWild.FastGetter::Invoke", "no body" },
        { "CallOfTheWild.FastSetter::.ctor", "no body" }, { "CallOfTheWild.FastGetter::.ctor", "no body" },
        { "ZFavoredClass.DietySelection::run", "deities" }, { "ZFavoredClass.AlternativeRacialTraits::load", "racial traits" },
        { "ZFavoredClass.Traits::load", "traits" }, { "ZFavoredClass.StackingArchetypes::load", "judged by its finished rows" },
        { "ZFavoredClass.Core::addAbilityDamageBonus", "host bonus" },
        { "ZFavoredClass.Core::addAnimalCompanionFavoredClassBonuses", "host bonus" },
        { "ZFavoredClass.Core::addCasterLevelIncrease", "host bonus" },
        { "ZFavoredClass.Core::addConcentrationFavoredClassBonus", "host bonus" },
        { "ZFavoredClass.Core::addDwarfAlchemistMutagenBonus", "host bonus" },
        { "ZFavoredClass.Core::addEnergyResistanceFavoredClassBonus", "host bonus" },
        { "ZFavoredClass.Core::addExtraKnownSpellsFavoredClassBonus", "host bonus" },
        { "ZFavoredClass.Core::addExtraResourceFavoredClassBonus", "host bonus" },
        { "ZFavoredClass.Core::addExtraSelectionFavoredClassBonus", "host bonus" },
        { "ZFavoredClass.Core::addFavoredEnemyBonuses", "host bonus" },
        { "ZFavoredClass.Core::addPaladinFavoredClassBonuses", "host bonus" },
        { "ZFavoredClass.Core::addSlayerAcBonus", "host bonus" }, { "ZFavoredClass.Core::addStatBonus", "host bonus" },
        { "ZFavoredClass.Core::createFavoredPrestigeClassSkillFocusSelection", "host bonus" },
        { "ZFavoredClass.Core::createMultiTalented", "host bonus" }, { "ZFavoredClass.Core::fixCompanions", "host companions" },
        { "ZFavoredClass.Core::loadPrestigiousSpellCaster", "host prestige classes" } };

    public static void Run(Assembly mod, Assembly favoredClass, Assembly callOfTheWild, string[] expectedFailures, bool reference)
    {
        Type contractType = mod.GetType("KingmakerGunslinger.Compatibility.ProviderContract", true);
        object contract = contractType.GetMethod("Of", Hidden).Invoke(null, new object[] { favoredClass, callOfTheWild });
        string[] requirements = contractType.GetFields(Hidden).Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()).ToArray();
        var failed = new List<string>();
        foreach (string requirement in requirements)
        {
            var problem = (string)contractType.GetMethod("Problem", Hidden).Invoke(contract, new object[] { requirement });
            Console.WriteLine((problem == null ? "MET " : "NOT MET ") + requirement + (problem == null ? "" : " " + problem));
            if (problem != null) failed.Add(requirement);
        }
        if (requirements.Length != 13) throw new Exception("FAIL requirement count " + requirements.Length);
        if (!failed.OrderBy(value => value).SequenceEqual(expectedFailures.OrderBy(value => value)))
            throw new Exception("FAIL expected [" + string.Join(", ", expectedFailures) + "] but got [" + string.Join(", ", failed.ToArray()) + "]");
        if (reference) CheckHelpers(mod, contractType, contract);
        Console.WriteLine("Provider contract assertions: PASS");
    }

    /// <summary>Every provider method the listed methods call is listed too, or stands in the boundary above.</summary>
    private static void CheckHelpers(Assembly mod, Type contractType, object contract)
    {
        Type textType = mod.GetType("KingmakerGunslinger.Compatibility.ResolvedMethodText", true);
        object providers = contractType.GetProperty("Providers", Hidden).GetValue(contract, null);
        var listed = new HashSet<string>();
        var called = new Dictionary<string, string>();
        var entries = ((IEnumerable)contractType.GetField("Entries", Hidden).GetValue(null)).Cast<object>().ToArray();
        foreach (object entry in entries)
        {
            Func<string, string> value = name => (string)entry.GetType().GetField(name, Hidden).GetValue(entry);
            listed.Add(value("Type") + "::" + value("Method"));
        }
        // The slot repair compares this prefix itself.
        listed.Add("CallOfTheWild.SpellManipulationMechanics.MechanicActionBarSlotSpontaneusSpell__GetConvertedAbilityData__Patch::Prefix");
        foreach (string key in listed.ToArray())
        {
            string typeName = key.Substring(0, key.IndexOf("::")), method = key.Substring(key.IndexOf("::") + 2);
            Assembly owner = ((IDictionary<string, Assembly>)providers)[typeName.Substring(0, typeName.IndexOf('.'))];
            foreach (MethodBase member in owner.GetType(typeName, true).GetMembers(Hidden).OfType<MethodBase>().Where(value => value.Name == method))
            {
                object read = textType.GetMethod("Read", Hidden).Invoke(null, new object[] { member, providers, new int[0] });
                foreach (MethodBase used in ((IEnumerable)textType.GetProperty("ProviderMembers", Hidden).GetValue(read, null)).OfType<MethodBase>())
                {
                    Type declaring = used.DeclaringType.IsGenericType ? used.DeclaringType.GetGenericTypeDefinition() : used.DeclaringType;
                    called[declaring.FullName + "::" + used.Name] = key;
                }
            }
        }
        string[] unknown = called.Where(pair => !listed.Contains(pair.Key) && !Boundary.ContainsKey(pair.Key))
            .Select(pair => pair.Key + " (called by " + pair.Value + ")").ToArray();
        if (unknown.Length != 0) throw new Exception("FAIL unaccounted helpers: " + string.Join("; ", unknown));
        Console.WriteLine("HELPERS listed=" + listed.Count + ";called=" + called.Count + ";entries=" + entries.Length + ";unaccounted=0");
    }
}
