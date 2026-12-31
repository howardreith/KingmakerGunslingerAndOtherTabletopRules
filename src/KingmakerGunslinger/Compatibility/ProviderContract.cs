using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// What the reference builds of Favored Class and Call of the Wild do at the points this mod relies on, as reviewed
    /// instruction digests. Another build meets a requirement when each listed method has the same instructions,
    /// members, constants, branches and exception regions. A requirement lists every provider method its result depends
    /// on, so a changed helper is found although its caller is the same. Each consumer asks only for its own
    /// requirements.
    /// <para>The values come from the reference files and are fixed here. Never fill them in from an unverified build.</para>
    /// <para>Named by the reviewed callers, but not compared: Helpers.CreateString and Main.Error (text and logging),
    /// Helpers.GetIcon (a picture), Resources.get_blueprints and GuidStorage.dump (the identity list and its log, checked
    /// through the live identities), Helpers' own static fields, and the host's bonuses for other classes, deities and
    /// traits, which this mod neither copies nor changes.</para>
    /// </summary>
    internal sealed class ProviderContract
    {
        internal const string RaceCheck = "PrerequisiteRace.Check";
        internal const string CoreInitialization = "Core.initialization";
        internal const string FullRankCheck = "PrerequisiteFeatureFullRank.Check";
        internal const string AddBonus = "Core.addFavoredClassBonus";
        internal const string CustomBonus = "Core.loadCustomFeature";
        internal const string CoreLoad = "Core.load";
        internal const string LoadPostfix = "Main.LoadDictionary.Postfix";
        internal const string StackLookup = "StackingArchetypes.combined_archetypes";
        internal const string StackPredicate = "StackingArchetypes.canCombineArchetypes";
        internal const string StackHook = "StackingArchetypes.AddArchetype.Postfix";
        internal const string SlotConversion = "SpontaneousSlot.conversion";
        internal const string RageRouting = "FactCollection.HasFact.Postfix";
        internal const string RageEnding = "ContextActionRemoveBuffFromCaster.RunAction";

        private const BindingFlags Declared = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private sealed class Entry
        {
            internal readonly string Requirement, Type, Method, Digest;

            /// <summary>Which string loads only supply text to show or log. Every other string must match.</summary>
            internal readonly int[] DisplayText;

            internal Entry(string requirement, string type, string method, string digest, params int[] displayText)
            {
                Requirement = requirement;
                Type = type;
                Method = method;
                Digest = digest;
                DisplayText = displayText;
            }
        }

        private static readonly Entry[] Entries =
        {
            new Entry(RaceCheck, "ZFavoredClass.NewMechanics.PrerequisiteRace", "Check",
                "abda61c6b590b4c335afaf98006fc20b23dba3f2ae59edc7fc260945b39e2127"),
            new Entry(CoreInitialization, "ZFavoredClass.Core", "get_library",
                "5c1d86b7380024d1f0e98f01f9a4b627a8644a03442aa9061f2fe38dcd6f337a"),
            new Entry(CoreInitialization, "CallOfTheWild.ExtensionMethods", "Get",
                "817294ddddc84a9b654b11c4c80c671ebc83680b4941017017dffb2b3529d464"),
            new Entry(CoreInitialization, "CallOfTheWild.ExtensionMethods", "TryGet",
                "a63a7f4688eb86edd322023bcb2fea9b83a3a40eb5c431ad14a65defb5ef1119"),
            new Entry(CoreInitialization, "ZFavoredClass.Core", ".cctor",
                "4d1dbb0162ead3827f25cd4185883759060a3b51fc01069b1bc53b535c182757"),
            new Entry(FullRankCheck, "CallOfTheWild.NewMechanics.PrerequisiteFeatureFullRank", "Check",
                "6e78b641f11cefcbc75f8c22254dd1ae5f6fda0a4b6a5d8d7fc987df5b6d9be8"),
            new Entry(AddBonus, "ZFavoredClass.Core", "addFavoredClassBonus",
                "d0c4f1fe143827f17a8a35334d1572474704929c4099eeb28b60143e6a57388a", 1),
            new Entry(AddBonus, "ZFavoredClass.Core", "addFavoredClassBonus",
                "c3309c78cc86c062e9dbb71c177ef7eef256e68fb34152ca76b9d32dd3f008e2"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "MergeIds",
                "f92077bf3e8a0a63474cbb8ca3881bc35f3ad071dc28df6eed21d16c2569e3b2"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "CreateFeature",
                "6dd670b00d88ed9d328976574c2b9c2eca2595bc3716653942a819642e2f99d0"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "Create",
                "1d865f0ab56ece4c5e9181d48d00e1ab9f1cf5ad338260bf34833401e196f67f"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddComponent",
                "c3403b40a901a04b50fc8a8dc28fffe7a251bfe3ea1365bcad697e70b52b3e25"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddComponents",
                "3d8826b26afbb1cf639edc4b4032457b4f4b50368bae79ab012fe12d7affdb3f"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddComponents",
                "90203ce54d5022b06cb06e8f22ff593db883b02fadef19baec87893dd293c10c"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddToArray",
                "31a52d1623b2bb8eef5d61451fd77e127080ee81cac1edcffa7c6503a0420c36"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddToArray",
                "87c5dd42450967be645ebc4d6c654fe0d0b9d671e72f90f3c0b2b71e1e14f2c4"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddToArray",
                "72d72a048d39261bd84e7b7e22144a39fb2d3a61b1c60f0e0c7c2467a2012209"),
            new Entry(AddBonus, "ZFavoredClass.Core+FavoredClassFeature", ".ctor",
                "9eea35b370561702257a25020d74850144cac8791883df9158fe13386dc7ef88"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "ParseGuidLow",
                "e84f1b997e192251fcfa5e37819b9089f54e68dfdec5a11b5eccb3cc87e00eea"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "ParseGuidHigh",
                "63bb1f6ea3f4def09ad4962974d4fe5b232ab9cae7864c77040ee056d5b2f42c"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "SetFeatureInfo",
                "c6bc07b2f7e63c13a8a918f8e3ce0037e08776a7062a66ca376de16a2612baf1"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetComponents",
                "8bb8659f33be53425102f6694f3422b6a8ecbb970c3597a7ba02c67d02eee2fe"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetComponents",
                "a08ce9770873654ecf98d4e41236b8f8c93fd8f5d45c25d058bdd1fed6d7805d"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetNameDescriptionIcon",
                "844553f3374cdff8852c64af68ea4c00d04e62a996e3799fc78764534a43f7bb"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetNameDescriptionIcon",
                "ea670bed39b50e23a3d4727319e27cf4e74977e1247e5c6f799dae5a8d69bd5e"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddAsset",
                "c992b887d0631f370cda10dc8b5d1b71432a02cc922564fa217a2767cd94967c", 1, 2, 3, 4, 6, 7, 8),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "AddAsset",
                "146b9f0b1f54c78eefe3201dce54cec2687452b6cb21e8ddece77530c15d0e3b"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetNameDescription",
                "f867f22dfdf66b36f286e1b0dd0c62667bb4b989f66973423fd99f82e94b0fe5"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetNameDescription",
                "39b6dca58423a5edcbe6cca3d471aa378852969d4f393b3e67f9a452839405f2"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetIcon",
                "20312223c83579507c5a608d1f61579e4977e25aa2494e52c37074a41f95bb73"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetIcon",
                "de38f681e9f176b33d92fe996289ca6413a86c00a305c3ee2b07c71e979d195c"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetIcon",
                "1d6d6e59380f7ca697b51df42fa97f4f79d91c8aa471902cf4697c45ae5c2494"),
            new Entry(AddBonus, "CallOfTheWild.Helpers+GuidStorage", "getGuid",
                "1eb68ce7f280eab0935b4087ababe3eafcf89d90cc8d6172a01018a75b6e8ef0", 1),
            new Entry(AddBonus, "CallOfTheWild.Helpers+GuidStorage", "maybeGetGuid",
                "c9b0426e48f59523e189fa0138d32231867abc7bcd682c93da1d6fd3cf8bf91d"),
            new Entry(AddBonus, "CallOfTheWild.Helpers+GuidStorage", "maybeGetGuid",
                "c24f59165f30e352060eba793af5818abbd04a3583ec98b4bd38e477d613bb98"),
            new Entry(AddBonus, "CallOfTheWild.Helpers+GuidStorage", "addEntry",
                "731cabfa6f9991d45bcf33a5ddd50d79f5718079a6be70104829cb0786855821", 0, 1),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetName",
                "2461627a790e5f1329322549213e31e5f5c1fa0b2eb97ff2043538a6976ae3c0"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetName",
                "29848922dcb4d55ee8e9881be2fc285ccec09ac8222faf14a51fa79f9068cbb5"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetDescription",
                "f034dd52411ec97f7964eb1cb5f9f8350c5cf55950f4b8bf2328feca52b972c1"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetDescription",
                "2b97f316a0bbc054e14a3ddfa4ac93e7c7d02db72d95ddeea10e15bbf39a7c9f"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "SetDescription",
                "34320181119b5ae4e8ad7b4af2931b33ed655a744c34824e4df3d9e88273bd37"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "GetName",
                "19fdfdf351ace390e41f0846aefa1769ce09713f091aba49453633a29e55f3b5"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", "GetDescription",
                "b4c83cad91c857c8b7adefa80f6717b44861283c97f38a6b222da97ebc495ebf"),
            new Entry(AddBonus, "CallOfTheWild.Helpers+GuidStorage", "getGuidFromString",
                "a5db6c00ee7a3e5bda44690099ac8ee006796372a2f1cd0027c9b5cb4d7ddf60"),
            new Entry(AddBonus, "CallOfTheWild.ExtensionMethods", ".cctor",
                "cb185fd134b543b43315a310e1833011d0e5e90cd3169678c1eb6dbf28bfc0ed"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "CreateFieldSetter",
                "f695529398f13fb93b4ed54834dd2251b343e8eeaaa09a21726a12e77e926408"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "CreateFieldSetter",
                "37b91095fa8855279239d349886b740c7524ffeca09c2fd6394aaffacd7097ce"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "CreateFieldGetter",
                "82b7c3163a7c4ee4f7ced722e564212f06ad6c498700c45d34203fe3752cbcf3"),
            new Entry(AddBonus, "CallOfTheWild.Helpers", "CreateFieldGetter",
                "6a57ae04864c6d26251685a9a293320cabac0c8a35f38be070ee7d398bfc3e5c"),
            new Entry(AddBonus, "CallOfTheWild.Helpers+GuidStorage", ".cctor",
                "786e8e4709215661fbd79661d1a4489474cedbb6abc23399cd8de84aff1d2e92"),
            new Entry(CustomBonus, "ZFavoredClass.Core", "loadCustomFeature",
                "4c475db80ae762ab30a9b68d80ab7d0425c3d2c26d5c06c2939817540205480a", 0, 7, 8),
            new Entry(CoreLoad, "ZFavoredClass.Core", "load",
                "da5b383fed789b2e0c15356c888d098296811054e25198b08716a06c68e8fa57", 1, 2, 5, 6, 10, 12, 13, 20, 24, 25, 29, 30, 34, 35),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "CreateFeatureSelection",
                "e782ea158d46d574e0675620d9e7b817cbbee3588e1502ad8eff2eb9a5762fd6"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "PrerequisiteNoFeature",
                "cde5f8891584a1619e64fd30878de031590195215b811d7778e8f0b36f357133"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "AddFeats",
                "5bdfba5c4f08acbabdd945416a5325804607051a7fb809cb5b04d4f9aa52d320"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "AddFeats",
                "930911334ab8cc7772993b8f5a89718cf47709da67c1892d348df92617416bf7"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "CreateProgression",
                "afd407327b0d232e378e3377b29b91f353918b6d3e70be8e86f7fbe765efce5c"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "LevelEntry",
                "03f8ce2181f4f3122a043ccee513765ee9486e8bb8e5465fc59240a3ba648dd3"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "LevelEntry",
                "fd95dc44c9266b00081f01e4a42d361a739755645af806bf356b6309a768e872"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "LevelEntry",
                "2a01bf5dda8bf32ca1148fd6fb0dd3b040c8fcef85aa1cb7cb20090d94a82712"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "CreateAddContextStatBonus",
                "84df539b245766bb4ddbd22ce84bcc0a98b93f92e6ee6986e4f72b4124ae8d8d"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "CreateContextRankConfig",
                "1a923bcf9a5e3f01be3094ba09383ec5bdede4c375494b5bf819ade6cbd775e4"),
            new Entry(CoreLoad, "ZFavoredClass.Core", "loadCustomFavoredClassBonuses",
                "fcd13741b9f6096e5db71342844c36be48c7fc6eac55b14ba997e911a53c6bc4"),
            new Entry(CoreLoad, "ZFavoredClass.Core", "createPrestigiousSpellcaster",
                "16f51b20de4a14c3209de0234e53cdb8bbd22e34ee0a021f68cbdd2657176046", 1, 2),
            new Entry(CoreLoad, "CallOfTheWild.ExtensionMethods", "SetFeatures",
                "c7e2fd272c8f5072a9c04ea619fdb8761a24b7f364b9d063b9b396762dd8eb2e"),
            new Entry(CoreLoad, "CallOfTheWild.ExtensionMethods", "SetFeatures",
                "1dc91e6e7c688a7a0d3b67972ab8601116707f238302769bfca7d7f94d1f61fb"),
            new Entry(CoreLoad, "CallOfTheWild.Helpers", "SetField",
                "e437adcdfed61e05624fa024d1998072ab56083b916cd296ffea73b45093ed19"),
            new Entry(LoadPostfix, "ZFavoredClass.Main+LibraryScriptableObject_LoadDictionary_Patch", "Postfix",
                "fcbbbb41322f71a87dbc6208acbb973e3b760f94879d5ae78e758e432360372d", 1),
            new Entry(LoadPostfix, "CallOfTheWild.Helpers+GuidStorage", "load",
                "455c8a2b9c4ad7b58c183d9ee0a24467de99ffde3f7d2c20e4dbc296784d5f35"),
            new Entry(LoadPostfix, "CallOfTheWild.Helpers+GuidStorage", "load",
                "b0b9139e9b6b0f3f526115c20fba58000b767fd153bc872ebf933713c368e02a"),
            new Entry(LoadPostfix, "ZFavoredClass.Main+Settings", "get_deity_for_everyone",
                "1ccb65135b60ecbbc3bac4450151c7c6d59f184efbe50c1eb17a88c1c703e577"),
            new Entry(LoadPostfix, "ZFavoredClass.Main+Settings", "get_enable_traits",
                "bc92434bf0e84b9427db7c0330149a9ada4ce5bbb6fa0c9d0bf790901a9c9309"),
            new Entry(StackLookup, "ZFavoredClass.StackingArchetypes", ".cctor",
                "9e56834d241bd2e316fe6788ae4b3ad0ac975723691e8695742155ed2f856250"),
            new Entry(StackPredicate, "ZFavoredClass.StackingArchetypes", "canCombineArchetypes",
                "8f5b2b961243d2d05983fe2b006769e3ffb5e31deb142e053eb84f2eb6b4df90"),
            new Entry(StackHook, "ZFavoredClass.StackingArchetypes+ProgressionData__AddArchetype__Patch", "Postfix",
                "ca7c7593cd3b99c843ef26a7ce1673d46745c245b3730132b4927024fe486632"),
            new Entry(SlotConversion, "CallOfTheWild.SpellManipulationMechanics.ActionBarGroupSlot__SetToggleAdditionalSpells__Patch", "getAdditionalToggleSpells",
                "bd2014fd33da13fbe49be673358a221b28c93eae1f11d2c17cd5d6cc06dc7948"),
            new Entry(SlotConversion, "CallOfTheWild.Main+Settings", "get_metamagic_for_spontaneous_spell_conversion",
                "fffa21503a8b5ed117b5b748b8fe4b3d1575c9242cf783252f43a47842538735"),
            new Entry(SlotConversion, "CallOfTheWild.SpellManipulationMechanics.ActionBarGroupSlot__SetToggleAdditionalSpells__Patch", "getMetamagicSpontaneousConversionSpells",
                "4c8c5f44901c9ee60ebbe4809b8100a586127e37be021cdbd4feab90231690ca"),
            new Entry(SlotConversion, "CallOfTheWild.SpellManipulationMechanics.AbilityConvertSpell", "canBeUsedOn",
                "10e291386d872290764c416a9f701432b21b80d5166276defb22a6bcd43b1311"),
            new Entry(SlotConversion, "CallOfTheWild.SpellManipulationMechanics.ActionBarGroupSlot__SetToggleAdditionalSpells__Patch", "getMetamagicCombinationForGivenLevel",
                "733af4e383f8b7c31d583f6bb17f6223ba913886ae659df7250e7010f8737f27"),
            new Entry(SlotConversion, "CallOfTheWild.SpellManipulationMechanics.AbilityConvertSpell", "getSpellOrVariant",
                "4f4a50b3da9b37797c06cedf5df0d05a37f2a3d7c492e605aaa2050806e55c26"),
            new Entry(SlotConversion, "CallOfTheWild.SpellManipulationMechanics.ActionBarGroupSlot__SetToggleAdditionalSpells__Patch", "getMetamagicDataForSpecifiedCost",
                "c3656e6e4bbee59028611f248e1b1d8c8144f06c77878caafb7f9cd4f1db3b7c"),
            new Entry(RageRouting, "CallOfTheWild.NewMechanics.FactCollection__HasFact__Patch", "Postfix",
                "2ec2350a7dada46d80da4c5020f25239c4a0fce2e6fec998cea992fccd0efed8"),
            new Entry(RageEnding, "CallOfTheWild.NewMechanics.ContextActionRemoveBuffFromCaster", "RunAction",
                "0fdda49cf11217a5f9a6486934c7300afe7dcc29638e4583b9f63f34a7273920")
        };

        private static readonly object Gate = new object();
        private static readonly List<ProviderContract> Known = new List<ProviderContract>();

        private readonly Assembly _favoredClass, _callOfTheWild;
        private readonly Dictionary<string, Assembly> _providers = new Dictionary<string, Assembly>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _problems = new Dictionary<string, string>(StringComparer.Ordinal);

        private ProviderContract(Assembly favoredClass, Assembly callOfTheWild)
        {
            _favoredClass = favoredClass;
            _callOfTheWild = callOfTheWild;
            if (favoredClass != null) _providers.Add(ProviderBuild.FavoredClass, favoredClass);
            if (callOfTheWild != null) _providers.Add(ProviderBuild.CallOfTheWild, callOfTheWild);
        }

        /// <summary>The one inspected assembly per provider name.</summary>
        internal IDictionary<string, Assembly> Providers { get { return _providers; } }

        /// <summary>
        /// The contract of these loaded assemblies. Loaded code does not change, so each requirement is read once for
        /// a pair. Either may be null when no requirement asked for concerns it.
        /// </summary>
        internal static ProviderContract Of(Assembly favoredClass, Assembly callOfTheWild)
        {
            lock (Gate)
            {
                ProviderContract known = Known.FirstOrDefault(value => ReferenceEquals(value._favoredClass, favoredClass) &&
                    ReferenceEquals(value._callOfTheWild, callOfTheWild));
                if (known == null) Known.Add(known = new ProviderContract(favoredClass, callOfTheWild));
                return known;
            }
        }

        /// <summary>Null when the requirement is met, otherwise the methods that are not the reviewed ones.</summary>
        internal string Problem(string requirement)
        {
            lock (_problems)
            {
                string problem;
                if (!_problems.TryGetValue(requirement, out problem))
                    _problems.Add(requirement, problem = Read(requirement));
                return problem;
            }
        }

        private string Read(string requirement)
        {
            Entry[] entries = Entries.Where(value => value.Requirement == requirement).ToArray();
            if (entries.Length == 0) return "no-such-requirement";
            string[] failed = entries.Where(value => !IsMet(value)).Select(value => value.Type + "." + value.Method)
                .Distinct().ToArray();
            return failed.Length == 0 ? null : string.Join(",", failed.Take(3).ToArray()) +
                (failed.Length > 3 ? ",and-" + (failed.Length - 3) + "-more" : string.Empty);
        }

        /// <summary>
        /// The live method a requirement names first, when it is the reviewed one. A hook is only as good as this very
        /// method being the registered one, which <see cref="EffectiveHook"/> answers.
        /// </summary>
        internal MethodInfo Reviewed(string requirement)
        {
            Entry entry = Entries.FirstOrDefault(value => value.Requirement == requirement);
            return entry == null ? null : Find(entry) as MethodInfo;
        }

        private bool IsMet(Entry entry)
        {
            return Find(entry) != null;
        }

        /// <summary>The one method of that name with the reviewed instructions, or null.</summary>
        private MethodBase Find(Entry entry)
        {
            Assembly assembly;
            if (!_providers.TryGetValue(entry.Type.Substring(0, entry.Type.IndexOf('.')), out assembly)) return null;
            Type type = assembly.GetType(entry.Type, false, false);
            MethodBase[] found = type == null ? new MethodBase[0] : type.GetMembers(Declared).OfType<MethodBase>()
                .Where(value => value.Name == entry.Method &&
                    ResolvedMethodText.Read(value, _providers, entry.DisplayText).Digest == entry.Digest).ToArray();
            return found.Length == 1 ? found[0] : null;
        }
    }
}
