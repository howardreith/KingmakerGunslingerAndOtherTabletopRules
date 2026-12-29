using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Compatibility
{
    // CotW's 1.14.4c spontaneous prefix accepts the unrelated memorized-slot
    // class. Correct only its three reads; retain its complete conversion helper,
    // settings, variants, native patch ownership and ordering. A rebuilt CotW is
    // recognized by what the prefix and its helpers do, never by its file.
    internal static class CotwSpontaneousSlotCompatibility
    {
        private const string GameMvid = "07fa1e4d-8618-41b3-9b8d-faa17d3b26f7";
        private const string PrefixType = "CallOfTheWild.SpellManipulationMechanics." +
            "MechanicActionBarSlotSpontaneusSpell__GetConvertedAbilityData__Patch";

        // Reviewed from the reference build: the whole prefix, and its instructions alone.
        private const string DefectivePrefix = "12bb0b4b692984fc12d09f6c156374301c03bd3aff5eedfbc74c4b98f8da453a";
        private const string DefectiveSteps = "9e7bd758c99aedfad4831aa467dcb0502215c4d77dcebb7b20023110cd28b478";

        // The same prefix with the spontaneous slot as its parameter and that slot's own Spell field in all three places.
        private const string CorrectPrefix = "2ddc88cd0b5f4eb60c28f560e8626f901aa73661f26fe3cbce10931c57c02e9a";

        private const string LeftAlone = "Call of the Wild's spontaneous spell conversions are unchanged. ";

        private static ModContext _context;
        private static MethodInfo _patched;
        private static IDictionary<string, Assembly> _providers;
        private static string _build;
        private static string _drift;
        // What the log said last, so that a state is reported when it changes and not at every rebuild.
        private static string _reported;
        private static bool _installing;
        private static bool _waiting;
        private static int _observations;
        private static int _pendingObservations;

        /// <summary>A build whose prefix may not be touched. Expected, so it is a warning and not an error.</summary>
        private sealed class Unverified : Exception
        {
            internal Unverified(string reason) : base(reason) { }
        }

        /// <summary>Our transpiler is on Call of the Wild's prefix now. That alone does not say that it takes effect.</summary>
        internal static bool Registered
        {
            get { return _patched != null && _context != null && HasOwn(_context.Harmony, _patched); }
        }

        /// <summary>
        /// Whether the prefix the game runs is corrected, and not merely whether our transpiler is registered on it: a
        /// registered transpiler steps aside when another mod changed the instructions first, and a corrected prefix does
        /// nothing once it is off the game's method. "effective" is the only answer that means repaired; the others are
        /// "not-installed", "removed", "prefix-" with what is wrong with its own registration, "inactive:" with the reason,
        /// and "followed-by:" when another mod's transpiler runs after ours, whose result we do not see.
        /// </summary>
        internal static string Repair
        {
            get
            {
                if (_patched == null) return "not-installed";
                Patches patches = _context == null ? null : EffectiveHook.On(_context.Harmony, _patched);
                Patch own = patches == null ? null : patches.Transpilers.FirstOrDefault(value => value.patch == OwnTranspiler);
                if (own == null) return "removed";
                string hook = EffectiveHook.Problem(_context.Harmony, Native, _patched, true, ProviderBuild.CallOfTheWild);
                if (hook != null) return "prefix-" + hook;
                if (_drift != null) return "inactive:" + _drift;
                Patch later = patches.Transpilers.FirstOrDefault(value => value.patch != OwnTranspiler && !EffectiveHook.Precedes(value, own));
                return later == null ? "effective" : "followed-by:" + later.owner;
            }
        }

        internal static void Install(ModContext context)
        {
            _context = context;
            // One installation, however often it is asked for: also while Call of the Wild has not started yet.
            if (_patched != null || _waiting) return;
            _waiting = true;
            OptionalProvider.WhenStarted(context.ModEntry, ProviderBuild.CallOfTheWild, provider =>
            {
                _waiting = false;
                if (_patched == null) Install(context, provider);
            });
        }

        private static MethodInfo Native
        {
            get { return typeof(MechanicActionBarSlotSpontaneusSpell).GetMethod("GetConvertedAbilityData"); }
        }

        private static void Install(ModContext context, LiveProvider provider)
        {
            if (provider.State == LiveProviderState.Absent || provider.State == LiveProviderState.Disabled)
            {
                Log("contract.not-needed", "Call of the Wild is not running. reason=" + provider.Problem);
                return;
            }
            MethodInfo prefix = null;
            string build = provider.Build == null ? "not-read" : provider.Build.ToString();
            try
            {
                if (!provider.IsReady) throw new Unverified("provider-" + provider.Problem);
                bool alreadyCorrect;
                MethodInfo verified = VerifyContract(provider.Assembly, out alreadyCorrect);
                MethodInfo native = Native;
                string hook = EffectiveHook.Problem(context.Harmony, native, verified, true, ProviderBuild.CallOfTheWild);
                if (hook != null) throw new Unverified("prefix-" + hook);
                if (alreadyCorrect)
                {
                    Log("contract.already-correct", "This build of Call of the Wild reads the right slot. No repair is needed. " + build);
                    return;
                }
                // The installed Harmony12 facade throws when GetPatchInfo is
                // called for an unpatched method. A diagnostic must never consume
                // this adapter's only installation opportunity.
                Diagnostic("patches.before", () => Describe(context.Harmony, native));
                Diagnostic("prefix-patches.before", () => Describe(context.Harmony, verified));
                Diagnostic("assemblies", () => "cotw=" + build + ";game=" +
                    ProviderBuild.Of(native.Module.Assembly) + ";kmg=" + ProviderBuild.Of(context.Assembly));
                _providers = ProviderContract.Of(null, provider.Assembly).Providers;
                _build = build;
                _drift = _reported = null;
                _installing = true;
                prefix = verified;
                context.Harmony.Patch(prefix, null, null, new HarmonyMethod(OwnTranspiler));
                if (_drift != null) throw new Unverified(_drift);
                _patched = prefix;
                Log("installed", "cotw=" + build + ";gameMvid=" + GameMvid + ";correctedReads=3;nativeOwnersUnchanged=true");
            }
            catch (Unverified refusal)
            {
                if (prefix != null) Remove(context, prefix);
                context.Logger.Warning("cotw-actionbar", "contract.refused", "The action bar repair for spontaneous spells was not installed. " +
                    LeftAlone + "reason=" + refusal.Message + ";cotw=" + build);
            }
            catch (Exception exception)
            {
                if (prefix != null) Remove(context, prefix);
                context.Logger.Failure("cotw-actionbar", "install.failed",
                    "The action bar repair for spontaneous spells could not be installed. cotw=" + build, exception);
            }
            finally { _installing = false; }
        }

        private static MethodInfo OwnTranspiler
        {
            get
            {
                return typeof(CotwSpontaneousSlotCompatibility).GetMethod("Transpile",
                    BindingFlags.Static | BindingFlags.NonPublic);
            }
        }

        /// <summary>Takes back only this adapter's own transpiler, and says so if it is still there.</summary>
        private static void Remove(ModContext context, MethodInfo prefix)
        {
            _patched = null;
            _drift = _reported = null;
            try
            {
                if (HasOwn(context.Harmony, prefix)) context.Harmony.Unpatch(prefix, OwnTranspiler);
                if (HasOwn(context.Harmony, prefix)) throw new InvalidOperationException("The transpiler is still registered.");
            }
            catch (Exception exception)
            {
                context.Logger.Failure("cotw-actionbar", "cleanup.failed",
                    "The partly installed action bar repair could not be removed.", exception);
            }
        }

        private static bool HasOwn(HarmonyInstance harmony, MethodBase prefix)
        {
            if (!harmony.GetPatchedMethods().Contains(prefix)) return false;
            Patches patches = harmony.GetPatchInfo(prefix);
            return patches != null && patches.Transpilers.Any(value => value.patch == OwnTranspiler);
        }

        /// <summary>
        /// The one prefix this repair understands, from this assembly, with the reviewed conversions behind it.
        /// <paramref name="alreadyCorrect"/> means that the build has the same prefix with the right slot. Anything else
        /// throws and is left alone.
        /// </summary>
        internal static MethodInfo VerifyContract(Assembly cotw, out bool alreadyCorrect)
        {
            string game = typeof(MechanicActionBarSlotSpontaneusSpell).Module.ModuleVersionId.ToString();
            if (game != GameMvid) throw new Unverified("game-build=" + game);
            if (typeof(MechanicActionBarSlotMemorizedSpell).IsAssignableFrom(typeof(MechanicActionBarSlotSpontaneusSpell)))
                throw new Unverified("game-slot-types");
            Type type = cotw.GetType(PrefixType, false, false);
            MethodInfo[] named = type == null ? new MethodInfo[0] : type.GetMethods(BindingFlags.Static | BindingFlags.Instance |
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(value => value.Name == "Prefix").ToArray();
            if (named.Length != 1) throw new Unverified("prefix-count=" + named.Length);
            if (!Targets(type)) throw new Unverified("prefix-target");
            ProviderContract contract = ProviderContract.Of(null, cotw);
            ResolvedMethodText text = ResolvedMethodText.Read(named[0], contract.Providers);
            alreadyCorrect = text.Digest == CorrectPrefix;
            if (!alreadyCorrect && text.Digest != DefectivePrefix) throw new Unverified("unverified-prefix:" + (text.Problem ?? text.Digest));
            string problem = contract.Problem(ProviderContract.SlotConversion);
            if (problem != null) throw new Unverified("unverified-conversion:" + problem);
            return named[0];
        }

        /// <summary>The patch class names the native method this repair is about, and nothing else.</summary>
        private static bool Targets(Type type)
        {
            object[] named = CustomAttributeData.GetCustomAttributes(type)
                .Where(value => value.Constructor.DeclaringType.Name == "HarmonyPatch")
                .SelectMany(value => value.ConstructorArguments).Select(value => value.Value)
                .Where(value => value is Type || value is string).ToArray();
            return named.Length == 2 && named.Contains(typeof(MechanicActionBarSlotSpontaneusSpell)) &&
                named.Contains("GetConvertedAbilityData");
        }

        private static IEnumerable<CodeInstruction> Transpile(
            IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            List<CodeInstruction> body = instructions.ToList();
            // Another mod's transpiler may run first, now or when it patches this prefix later.
            string actual = ResolvedMethodText.DigestOf(Steps(body), _providers);
            if (actual != DefectiveSteps || body.Any(value => value.blocks.Count != 0))
            {
                _drift = "changed-instructions:" + (actual ?? "unreadable");
                if (!_installing && _context != null && _reported != _drift)
                    _context.Logger.Warning("cotw-actionbar", "repair.inactive", "Another mod changed the prefix this repair corrects, so the repair is no longer applied. " +
                        LeftAlone + "reason=" + _drift + ";cotw=" + _build);
                _reported = _drift;
                return body;
            }
            MethodInfo wrongGetter = typeof(MechanicActionBarSlotMemorizedSpell)
                .GetProperty("Spell").GetGetMethod();
            CodeInstruction[] reads = body.Where(value =>
                (value.opcode == OpCodes.Call || value.opcode == OpCodes.Callvirt) &&
                Equals(value.operand, wrongGetter)).ToArray();
            if (reads.Length != 3)
                throw new InvalidOperationException("Expected exactly three CotW memorized-slot reads.");
            MethodInfo correctGetter = typeof(CotwSpontaneousSlotCompatibility)
                .GetMethod("ReadSpell", BindingFlags.Static | BindingFlags.NonPublic);
            Label ready = generator.DefineLabel();
            foreach (CodeInstruction read in reads)
            {
                read.opcode = OpCodes.Call;
                read.operand = correctGetter;
            }
            // Harmony rebuilds the prefix whenever a patch on it comes or goes, so an earlier refusal ends here.
            if (_reported != null && !_installing && _context != null)
                _context.Logger.Info("cotw-actionbar", "repair.active", "The prefix has its reviewed instructions again, and the repair is applied. earlier=" +
                    _reported + ";cotw=" + _build);
            _drift = _reported = null;
            body[0].labels.Add(ready);
            var result = new List<CodeInstruction> {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call, typeof(CotwSpontaneousSlotCompatibility)
                    .GetMethod("Ready", BindingFlags.Static | BindingFlags.NonPublic)),
                new CodeInstruction(OpCodes.Brtrue, ready),
                new CodeInstruction(OpCodes.Ldc_I4_0),
                new CodeInstruction(OpCodes.Ret)
            };
            result.AddRange(body);
            return result;
        }

        /// <summary>Harmony's list in the form the reviewed instructions were read in.</summary>
        private static IList<ResolvedStep> Steps(IList<CodeInstruction> body)
        {
            var targets = new Dictionary<Label, int>();
            for (int index = 0; index < body.Count; index++)
                foreach (Label label in body[index].labels) targets[label] = index;
            // A label without an instruction points past the end, which no reviewed method does.
            Func<Label, int> target = label => { int index; return targets.TryGetValue(label, out index) ? index : body.Count; };
            return body.Select(value =>
            {
                object operand = value.operand;
                if (operand is Label) operand = target((Label)operand);
                else if (operand is Label[]) operand = ((Label[])operand).Select(target).ToArray();
                else if (operand is LocalVariableInfo) operand = ((LocalVariableInfo)operand).LocalIndex;
                return new ResolvedStep(value.opcode, operand);
            }).ToArray();
        }

        private static AbilityData ReadSpell(object value)
        {
            var slot = value as MechanicActionBarSlotSpontaneusSpell;
            return slot == null ? null : slot.Spell;
        }

        private static bool Ready(object value, ref List<AbilityData> result)
        {
            AbilityData spell = ReadSpell(value);
            // Do not obtain a book from another unit/book or construct substitute
            // AbilityData. An empty presentation has no conversion options. A later
            // native page/unit rebind calls this again against current context.
            bool ready = spell != null && spell.Blueprint != null && spell.Caster != null &&
                spell.Caster.Progression != null && spell.Caster.Progression.Features != null &&
                spell.Caster.Abilities != null;
            var book = ready ? spell.Spellbook : null;
            ready = ready && book != null && ReferenceEquals(book.Owner, spell.Caster);
            if ((ready && _observations++ < 12) || (!ready && _pendingObservations++ < 8))
                Observe(value, spell, book, ready);
            if (!ready) result = new List<AbilityData>();
            return ready;
        }

        private static void Observe(object slot, AbilityData spell,
            Kingmaker.UnitLogic.Spellbook book, bool ready)
        {
            if (_context == null) return;
            // Diagnostics must not turn an incomplete UI context into an exception.
            try
            {
                var cached = spell == null ? null : typeof(AbilityData).GetField(
                    "m_CachedSpellbook", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(spell)
                    as Kingmaker.UnitLogic.Spellbook;
                Log("slot.observed", "stage=GetConvertedAbilityData;slot=" + Identity(slot) +
                    ";spell=" + Identity(spell) + ";blueprint=" +
                    (spell == null || spell.Blueprint == null ? "<null>" : spell.Blueprint.AssetGuid) +
                    ";caster=" + Identity(spell == null ? null : spell.Caster) +
                    ";book=" + Identity(book) + ";owner=" + Identity(book == null ? null : book.Owner) +
                    ";cachedBook=" + Identity(cached) + ";cachedOwner=" + Identity(cached == null ? null : cached.Owner) +
                    ";progression=" + Identity(spell == null || spell.Caster == null ? null : spell.Caster.Progression) +
                    ";ready=" + ready + ";input=" + (Game.Instance == null ? "unavailable" :
                        (Game.Instance.IsControllerGamepad ? "controller" : "mouse-keyboard")));
            }
            catch (Exception exception) { Log("diagnostic.unavailable", exception.GetType().Name); }
        }

        private static string Identity(object value)
        {
            return value == null ? "<null>" : value.GetType().FullName + "#" +
                RuntimeHelpers.GetHashCode(value).ToString("X8");
        }

        private static string Describe(Patches patches)
        {
            if (patches == null) return "none";
            return "prefixes=" + Describe(patches.Prefixes) + ";postfixes=" +
                Describe(patches.Postfixes) + ";transpilers=" + Describe(patches.Transpilers);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string Describe(HarmonyInstance harmony, MethodBase target)
        {
            // Verified shim GetPatchedMethods delegates to Harmony's global
            // GetAllPatchedMethods, so foreign owners are not omitted here.
            return Describe(EffectiveHook.On(harmony, target));
        }

        private static void Diagnostic(string name, Func<string> read)
        {
            try { Log(name, read()); }
            catch (Exception exception)
            {
                // Only optional inspection is isolated, never contract checks,
                // transpilation, CotW conversion execution or game loading.
                Log("diagnostic.unavailable", "event=" + name + ";exception=" + exception.GetType().Name);
            }
        }

        private static string Describe(IEnumerable<Patch> patches)
        {
            return string.Join("|", patches.Select(value => value.index + ":" + value.owner +
                "/" + value.priority + "/before=" + string.Join(",", value.before) +
                "/after=" + string.Join(",", value.after) + "/" + value.patch.DeclaringType.FullName +
                "." + value.patch.Name).ToArray());
        }

        private static void Log(string name, string message)
        {
            if (_context != null) _context.Logger.Info("cotw-actionbar", name, message);
        }
    }
}
