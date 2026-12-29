using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using UnityModManagerNet;

public static class CotwSpontaneousSlotProbe
{
    private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
    private static int _passed;
    private static int _neighborCalls;
    private static void NeighborPostfix() { _neighborCalls++; }
    private sealed class References<T> : IEqualityComparer<T> where T : class
    {
        public bool Equals(T left,T right) {return ReferenceEquals(left,right);}
        public int GetHashCode(T value) {return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);}
    }
    private static readonly List<IntPtr> Blocks = new List<IntPtr>();
    private static T Raw<T>() { return (T)FormatterServices.GetUninitializedObject(typeof(T)); }
    private static void Set(object owner, string name, object value) { owner.GetType().GetField(name, Hidden).SetValue(owner, value); }
    private static T Blueprint<T>() where T : UnityEngine.Object
    {
        T value = Raw<T>();
        IntPtr block = Marshal.AllocHGlobal(64);
        Marshal.Copy(new byte[64], 0, block, 64);
        Blocks.Add(block);
        typeof(UnityEngine.Object).GetField("m_CachedPtr", Hidden).SetValue(value, block);
        return value;
    }
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception("FAIL " + name);
        _passed++; Console.WriteLine("PASS " + name);
    }
    private static UnitDescriptor Owner()
    {
        UnitDescriptor owner = Raw<UnitDescriptor>();
        UnitProgressionData progression = Raw<UnitProgressionData>();
        Set(progression, "Features", new FeatureCollection(owner));
        Set(owner, "Progression", progression);
        Set(owner, "Abilities", new AbilityCollection(owner));
        Set(owner, "m_Spellbooks", new Dictionary<BlueprintSpellbook,Spellbook>(new References<BlueprintSpellbook>()));
        return owner;
    }
    private static Spellbook Book(UnitDescriptor owner, BlueprintAbility source, BlueprintAbility conversion)
    {
        Spellbook book = Raw<Spellbook>();
        Set(book, "Owner", owner);
        BlueprintSpellbook bp = Blueprint<BlueprintSpellbook>();
        bp.Spontaneous = true;
        Set(book, "Blueprint", bp);
        ((Dictionary<BlueprintSpellbook,Spellbook>)typeof(UnitDescriptor).GetField("m_Spellbooks", Hidden).GetValue(owner)).Add(bp,book);
        Set(book, "m_KnownSpellLevels", new Dictionary<BlueprintAbility,int>(new References<BlueprintAbility>()) { {source, 1} });
        BlueprintAbility[] list = new BlueprintAbility[10]; list[1] = conversion;
        Set(book, "m_SpellConversionLists", new List<BlueprintAbility[]> { list });
        Set(book, "m_SpontaneousSlots", new[] {0, 3, 0, 0, 0, 0, 0, 0, 0, 0});
        return book;
    }
    private static AbilityData Spell(BlueprintAbility blueprint, UnitDescriptor owner, Spellbook book)
    {
        AbilityData spell = Raw<AbilityData>();
        Set(spell, "Blueprint", blueprint); Set(spell, "Caster", owner);
        Set(spell, "m_CachedSpellbook", book);
        return spell;
    }
    private static void CheckPendingStartupCallbacks(Assembly mod, object context)
    {
        Type contextType = context.GetType();
        Type entryType = contextType.GetProperty("ModEntry", Hidden).PropertyType;
        FieldInfo update = entryType.GetField("OnUpdate", Hidden);
        FieldInfo current = contextType.GetField("_current", Hidden);
        object previousCurrent = current.GetValue(null);
        object previousEntry = contextType.GetProperty("ModEntry", Hidden).GetValue(context,null);
        Type bootstrap = mod.GetType("KingmakerGunslinger.Bootstrap.BlueprintBootstrap",true);
        FieldInfo bootstrapState = bootstrap.GetField("_state",Hidden);
        object previousBootstrapState = bootstrapState.GetValue(null);
        Check(!(bool)bootstrap.GetProperty("IsInitialized",Hidden).GetValue(null,null), "startup fixture begins before blueprint registration");
        current.SetValue(null,context);
        try
        {
            foreach(string name in new[] {
                "Spells.ShieldOther.ShieldOtherFinalLiveReconciler",
                "Spells.Teleportation.TeleportationFinalLiveReconciler",
                "Compatibility.ClassCatalogDiagnostics",
                "EasternWeapons.EasternWeaponLatePublicationCoordinator",
                "FavoredClass.FavoredClassIntegrationCoordinator"})
            {
                Type owner = mod.GetType("KingmakerGunslinger."+name,true);
                object entry = FormatterServices.GetUninitializedObject(entryType);
                Set(context,"<ModEntry>k__BackingField",entry);
                FieldInfo contextField = owner.GetField("_context",Hidden);
                object previousContext = contextField == null ? null : contextField.GetValue(null);
                FieldInfo attached = owner.GetField(name.Contains("ClassCatalog") ? "_firstUpdatePending" : "_attached",Hidden);
                object previousAttached = attached.GetValue(null);
                if(contextField != null) contextField.SetValue(null,context);
                attached.SetValue(null,true);
                // The only stand-in is the external UMM dispatch boundary. Wire
                // the exact production callback, not unrelated settings/graph setup.
                Delegate callback = Delegate.CreateDelegate(update.FieldType, owner.GetMethod("FirstUpdate",Hidden));
                update.SetValue(entry,callback);
                FieldInfo retries = owner.GetField("_pendingRetries",Hidden);
                object retryBefore = retries == null ? null : retries.GetValue(null);
                try
                {
                    for(int frame=0;frame<3;frame++) callback.DynamicInvoke(entry,0.016f);
                    Check((bool)attached.GetValue(null), name+" retains pending state before library ready");
                    Delegate retained = (Delegate)update.GetValue(entry);
                    Check(retained != null && retained.GetInvocationList().Length == 1 && retained.Equals(callback),
                        name+" retains exactly one real UMM callback");
                    if(retries != null) Check(Equals(retryBefore,retries.GetValue(null)), "Favored Class dependency wait does not consume host retry budget");
                    // The native graph is deliberately absent here. A committed
                    // readiness signal must reach existing validation and detach
                    // on its real failure path, rather than wait forever. This
                    // does not claim optional publication succeeded headlessly.
                    bootstrapState.SetValue(null,Enum.Parse(bootstrapState.FieldType,"Initialized"));
                    callback.DynamicInvoke(entry,0.016f);
                    Check(!(bool)attached.GetValue(null) && update.GetValue(entry) == null,
                        name+" advances out of pending at committed readiness");
                }
                finally
                {
                    update.SetValue(entry,null);
                    bootstrapState.SetValue(null,previousBootstrapState);
                    attached.SetValue(null,previousAttached);
                    if(contextField != null) contextField.SetValue(null,previousContext);
                }
            }
        }
        finally
        {
            current.SetValue(null,previousCurrent);
            bootstrapState.SetValue(null,previousBootstrapState);
            Set(context,"<ModEntry>k__BackingField",previousEntry);
        }
    }
    /// <summary>Calls the product's check: the prefix, "already-correct", or the reason it refuses.</summary>
    private static object Verify(Type adapter, Assembly provider)
    {
        var arguments = new object[] {provider, false};
        try
        {
            object prefix = adapter.GetMethod("VerifyContract", Hidden).Invoke(null, arguments);
            return (bool)arguments[1] ? "already-correct" : prefix;
        }
        catch (TargetInvocationException exception)
        {
            if (exception.InnerException.GetType().Name != "Unverified") throw;
            return exception.InnerException.Message;
        }
    }
    /// <summary>One installed mod as the mod manager holds it after a normal start.</summary>
    private static UnityModManager.ModEntry Entry(string id, Assembly assembly)
    {
        var entry = Raw<UnityModManager.ModEntry>();
        var info = Raw<UnityModManager.ModInfo>();
        info.Id = id; info.Version = "1.0";
        Set(entry, "Info", info); Set(entry, "mAssembly", assembly); Set(entry, "Enabled", true);
        Set(entry, "mStarted", true); Set(entry, "mActive", assembly != null);
        return entry;
    }
    private const string Cotw = "CallOfTheWild";
    private static readonly List<string> Events = new List<string>();
    private static void Heard(string phase, string eventName, string message) { if (phase == "cotw-actionbar") Events.Add(eventName + "|" + message); }
    private static void Listen(Assembly mod, HarmonyInstance harmony)
    {
        Type logger = mod.GetType("KingmakerGunslinger.Bootstrap.ModLogger", true);
        foreach (string name in new[] {"Info", "Warning", "Failure"})
            harmony.Patch(logger.GetMethod(name, Hidden), new HarmonyMethod(typeof(CotwSpontaneousSlotProbe).GetMethod("Heard", Hidden)), null, null);
    }
    /// <summary>Everything Harmony holds for a method: role, owner, order, priority and constraints.</summary>
    private static string Held(HarmonyInstance harmony, MethodBase target)
    {
        if (!harmony.GetPatchedMethods().Contains(target)) return "none";
        Patches held = harmony.GetPatchInfo(target);
        Func<string, IEnumerable<Patch>, string> list = (role, patches) => string.Join(";", patches.OrderBy(value => value.index).Select(value =>
            role + ":" + value.owner + ":" + value.priority + ":" + string.Join(",", value.before) + ":" + string.Join(",", value.after) + ":" +
            value.patch.DeclaringType.FullName + "." + value.patch.Name).ToArray());
        return list("pre", held.Prefixes) + "/" + list("post", held.Postfixes) + "/" + list("trans", held.Transpilers);
    }
    private static object Context(Assembly mod, HarmonyInstance harmony)
    {
        object context = FormatterServices.GetUninitializedObject(mod.GetType("KingmakerGunslinger.Bootstrap.ModContext", true));
        Set(context, "_stateGate", new object());
        Set(context, "_harmony", harmony);
        Set(context, "<Assembly>k__BackingField", mod);
        // Substitute only the UMM log sink. Its production wrapper tolerates
        // the absent external logger; real installation/patching stays intact.
        Set(context, "<Logger>k__BackingField", FormatterServices.GetUninitializedObject(
            mod.GetType("KingmakerGunslinger.Bootstrap.ModLogger", true)));
        Set(context, "<ModEntry>k__BackingField", Entry("KingmakerGunslinger", mod));
        return context;
    }
    private static bool _diagnosticFails;
    private static void FailDiagnostic() { if (_diagnosticFails) throw new System.IO.IOException("owned diagnostic fixture"); }
    /// <summary>
    /// The real installer against each state of the provider and of its registration. It must install once where the
    /// reviewed prefix is what the game runs, and otherwise say why and leave every patch as it was.
    /// </summary>
    private static void CheckInstaller(Assembly mod, Type adapter, Assembly cotw, MethodInfo prefix, MethodInfo target, HarmonyInstance harmony, HarmonyInstance native)
    {
        FieldInfo patched = adapter.GetField("_patched", Hidden);
        MethodInfo own = adapter.GetMethod("Transpile", Hidden), install = adapter.GetMethod("Install", Hidden, null,
            new[] {mod.GetType("KingmakerGunslinger.Bootstrap.ModContext", true)}, null);
        List<UnityModManager.ModEntry> mods = UnityModManager.modEntries;
        Action<string, string, Action, Action> refused = (name, expected, arrange, restore) =>
        {
            arrange();
            string slot = Held(harmony, target), before = Held(harmony, prefix);
            Events.Clear();
            install.Invoke(null, new[] {Context(mod, harmony)});
            string said = string.Join(" & ", Events.ToArray());
            Check(patched.GetValue(null) == null && Held(harmony, target) == slot && Held(harmony, prefix) == before, name + ": nothing patched");
            Check((string)adapter.GetProperty("Repair", Hidden).GetValue(null, null) == "not-installed" && adapter.GetField("_drift", Hidden).GetValue(null) == null, name + ": reported as not installed");
            Check(Events.Count == 1 && said.Contains(expected), name + ": says " + expected + (said.Contains(expected) ? "" : " but said " + said));
            restore();
        };
        Action<string, Action<UnityModManager.ModEntry>, string> provider = (name, change, expected) =>
        {
            UnityModManager.ModEntry entry = Entry(Cotw, cotw);
            refused(name, expected, () => { change(entry); mods.Clear(); mods.Add(entry); }, () => { mods.Clear(); mods.Add(Entry(Cotw, cotw)); });
        };
        provider("provider switched off", value => value.Enabled = false, "contract.not-needed");
        provider("provider whose start failed", value => Set(value, "mErrorOnLoading", true), "reason=provider-load-failed");
        provider("another mod's assembly under the ID", value => Set(value, "mAssembly", mod), "reason=provider-assembly-name:KingmakerGunslinger");
        refused("provider without its mod", "reason=provider-assembly-without-mod:CallOfTheWild=1", mods.Clear, () => mods.Add(Entry(Cotw, cotw)));
        refused("provider installed twice", "reason=provider-mod-count:CallOfTheWild=2", () => mods.Add(Entry(Cotw, cotw)), () => mods.RemoveAt(1));

        // What the game really runs, whatever the patch class says.
        MethodInfo heard = typeof(CotwSpontaneousSlotProbe).GetMethod("NeighborPostfix", Hidden);
        Action again = () =>
        {
            harmony.Unpatch(target, prefix); harmony.Unpatch(target, heard);
            native.Patch(target, new HarmonyMethod(prefix), null, null);
            HarmonyInstance.Create("KMG.Tests.ForeignCotwOwner").Patch(target, null, new HarmonyMethod(heard), null);
        };
        MethodInfo sibling = cotw.GetType("CallOfTheWild.SpellManipulationMechanics.MechanicActionBarSlotMemorizedSpell__GetConvertedAbilityData__Patch", true).GetMethod("Prefix", Hidden);
        refused("prefix not registered", "reason=prefix-hook-not-installed", () => harmony.Unpatch(target, prefix), again);
        refused("another prefix of the provider in its place", "reason=prefix-hook-not-installed", () =>
            { harmony.Unpatch(target, prefix); native.Patch(target, new HarmonyMethod(sibling), null, null); }, () => { harmony.Unpatch(target, sibling); again(); });
        refused("prefix registered twice", "reason=prefix-hook-count=2", () => native.Patch(target, new HarmonyMethod(prefix), null, null), again);
        refused("prefix registered by another mod", "reason=prefix-hook-owner=KMG.Tests.CotwSpontaneousSlot", () =>
            { harmony.Unpatch(target, prefix); harmony.Patch(target, new HarmonyMethod(prefix), null, null); }, again);

        // A start that is spread over later updates.
        UnityModManager.ModEntry late = Entry(Cotw, null);
        Set(late, "mStarted", false);
        mods.Clear(); mods.Add(late);
        object context = Context(mod, harmony);
        var ours = (UnityModManager.ModEntry)context.GetType().GetProperty("ModEntry", Hidden).GetValue(context, null);
        string held = Held(harmony, target);
        Events.Clear();
        install.Invoke(null, new[] {context});
        Check(ours.OnUpdate != null && Events.Count == 0 && patched.GetValue(null) == null, "a provider that has not started is waited for");
        ours.OnUpdate(ours, 0.016f);
        Check(ours.OnUpdate != null && Events.Count == 0, "and still on the next update");
        Set(late, "mAssembly", cotw); Set(late, "mStarted", true); Set(late, "mActive", true);
        ours.OnUpdate(ours, 0.016f);
        Check(ours.OnUpdate == null && Equals(patched.GetValue(null), prefix) && Transpilers(harmony, prefix, adapter) == 1, "then repaired once, and no callback is left");
        harmony.Unpatch(prefix, own); patched.SetValue(null, null);
        late = Entry(Cotw, null); Set(late, "mStarted", false);
        mods.Clear(); mods.Add(late); context = Context(mod, harmony);
        ours = (UnityModManager.ModEntry)context.GetType().GetProperty("ModEntry", Hidden).GetValue(context, null);
        Events.Clear();
        install.Invoke(null, new[] {context});
        int updates = 0;
        while (ours.OnUpdate != null && updates < 1000) { ours.OnUpdate(ours, 0.016f); updates++; }
        Check(updates > 0 && updates < 1000 && Events.Count == 1 && Events[0].Contains("reason=provider-not-loaded"), "a provider that never starts is given up after " + updates + " updates");
        mods.Clear(); mods.Add(Entry(Cotw, cotw));

        // A diagnostic that throws while the repair is being installed.
        MethodInfo describe = adapter.GetMethod("Describe", Hidden, null, new[] {typeof(HarmonyInstance), typeof(MethodBase)}, null);
        HarmonyInstance reader = HarmonyInstance.Create("KMG.Tests.Diagnostics");
        reader.Patch(describe, new HarmonyMethod(typeof(CotwSpontaneousSlotProbe).GetMethod("FailDiagnostic", Hidden)), null, null);
        _diagnosticFails = true;
        Events.Clear();
        install.Invoke(null, new[] {Context(mod, harmony)});
        _diagnosticFails = false;
        Check(Events.Count(value => value.StartsWith("diagnostic.unavailable|", StringComparison.Ordinal) && value.Contains("IOException")) == 2, "both failing diagnostics are reported");
        Check(Equals(patched.GetValue(null), prefix) && Transpilers(harmony, prefix, adapter) == 1, "and the repair is installed all the same");
        string installed = Events.Single(value => value.StartsWith("installed|", StringComparison.Ordinal));
        Check(installed.Contains(cotw.ManifestModule.ModuleVersionId.ToString()) && installed.Contains(target.Module.ModuleVersionId.ToString()), "the report names both real builds");
        Check(Held(harmony, target) == held, "the native method keeps every patch, owner and order");
        harmony.Unpatch(prefix, own); patched.SetValue(null, null);
        reader.UnpatchAll(reader.Id);
        Check(Held(harmony, prefix) == "none//" || Held(harmony, prefix) == "none" || Held(harmony, prefix) == "//", "the fixture is clean again");
    }
    /// <summary>Providers that need a process of their own: a second copy in memory, and one without a readable file.</summary>
    public static void RunProvider(Assembly mod, string state)
    {
        HarmonyInstance harmony = HarmonyInstance.Create("KMG.Tests.CotwSpontaneousSlot");
        Type adapter = mod.GetType("KingmakerGunslinger.Compatibility.CotwSpontaneousSlotCompatibility", true);
        Assembly file = typeof(CallOfTheWild.Main).Assembly;
        Listen(mod, harmony);
        UnityModManager.modEntries.Clear();
        UnityModManager.modEntries.Add(Entry(Cotw, file));
        if (state == "twice") Assembly.Load(System.IO.File.ReadAllBytes(file.Location));
        int before = harmony.GetPatchedMethods().Count();
        adapter.GetMethod("Install", Hidden, null, new[] {mod.GetType("KingmakerGunslinger.Bootstrap.ModContext", true)}, null).Invoke(null, new[] {Context(mod, harmony)});
        Console.WriteLine("ANSWER " + string.Join(" & ", Events.ToArray()));
        Check(Events.Count == 1 && Events[0].Contains(state == "twice" ? "reason=provider-assembly-count:CallOfTheWild=2" : "reason=provider-file-unreadable"), "a provider that is " + state + " is refused");
        Check(adapter.GetField("_patched", Hidden).GetValue(null) == null && harmony.GetPatchedMethods().Count() == before, "nothing is patched");
        Console.WriteLine("Provider assertions: PASS=" + _passed + ";FAIL=0");
    }
    private static bool _harmless, _changing, _throwing;
    private static IEnumerable<CodeInstruction> ForeignTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        if (_throwing) throw new InvalidOperationException("owned installer fixture");
        List<CodeInstruction> body = instructions.ToList();
        if (_harmless) body.Insert(1, new CodeInstruction(OpCodes.Nop));
        // Answers "run the original too" where the reviewed prefix answers "do not".
        if (_changing) body[body.Count - 2].opcode = OpCodes.Ldc_I4_1;
        return body;
    }
    private static int _correctedReads = -1;
    /// <summary>Changes nothing. Registered last, it sees the instructions the game will really run.</summary>
    private static IEnumerable<CodeInstruction> Look(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> body = instructions.ToList();
        _correctedReads = body.Count(value => value.operand is MethodInfo && ((MethodInfo)value.operand).Name == "ReadSpell");
        return body;
    }
    /// <summary>
    /// Being registered is not being in effect: another mod changes the prefix after the repair, and later takes that back.
    /// The defective prefix itself is never called; it would read the slot as another class.
    /// </summary>
    private static void CheckLaterConflict(Type adapter, MethodInfo prefix, HarmonyInstance harmony, HarmonyInstance foreign, Action<string> converts)
    {
        MethodInfo other = typeof(CotwSpontaneousSlotProbe).GetMethod("ForeignTranspiler", Hidden), look = typeof(CotwSpontaneousSlotProbe).GetMethod("Look", Hidden);
        FieldInfo patched = adapter.GetField("_patched", Hidden), drift = adapter.GetField("_drift", Hidden);
        HarmonyInstance viewer = HarmonyInstance.Create("KMG.Tests.Viewer");
        Func<string> repair = () => (string)adapter.GetProperty("Repair", Hidden).GetValue(null, null);
        Func<int> corrected = () =>
        {
            _correctedReads = -1;
            viewer.Patch(prefix, null, null, new HarmonyMethod(look) {prioritiy = Priority.Last});
            string seen = repair();
            Check(seen.StartsWith("inactive:", StringComparison.Ordinal) || seen == "followed-by:" + viewer.Id, "a transpiler after ours is not vouched for: " + seen);
            viewer.Unpatch(prefix, look);
            return _correctedReads;
        };
        Func<string, int> said = name => Events.Count(value => value.StartsWith(name + "|", StringComparison.Ordinal));
        Check(repair() == "effective" && corrected() == 3, "conflict 1: installed and in effect, three corrected reads");
        converts("conflict 1: before the conflict");
        for (int round = 1; round <= 2; round++)
        {
            string at = "conflict round " + round + ": ";
            Events.Clear();
            _changing = true;
            foreign.Patch(prefix, null, null, new HarmonyMethod(other) {prioritiy = Priority.First});
            Check(repair().StartsWith("inactive:changed-instructions:", StringComparison.Ordinal), at + "reported as " + repair());
            Check(patched.GetValue(null) != null && Transpilers(harmony, prefix, adapter) == 1, at + "still registered, which proves nothing");
            Check(said("repair.inactive") == 1 && said("repair.active") == 0, at + "the log says once that the repair is not applied");
            Check(corrected() == 0, at + "no corrected read is left in the running prefix");
            Events.Clear();
            foreign.Unpatch(prefix, other);
            _changing = false;
            Check(repair() == "effective" && drift.GetValue(null) == null, at + "in effect again, and the old reason is gone");
            Check(said("repair.active") == 1 && said("repair.inactive") == 0, at + "the log says once that it is applied again");
            Check(corrected() == 3 && Transpilers(harmony, prefix, adapter) == 1 && Transpilers(harmony, prefix, typeof(CotwSpontaneousSlotProbe)) == 0,
                at + "three corrected reads, and exactly one transpiler, ours");
            converts(at + "after the conflict");
        }
        MethodInfo own = adapter.GetMethod("Transpile", Hidden);
        harmony.Unpatch(prefix, own);
        Check(repair() == "removed" && patched.GetValue(null) != null, "taken off by somebody else: reported as removed");
        harmony.Patch(prefix, null, null, new HarmonyMethod(own));
        Check(repair() == "effective" && Transpilers(harmony, prefix, adapter) == 1, "and in effect once it is back");
    }
    private static int Transpilers(HarmonyInstance harmony, MethodBase prefix, Type owner)
    {
        return !harmony.GetPatchedMethods().Contains(prefix) ? 0 :
            harmony.GetPatchInfo(prefix).Transpilers.Count(value => value.patch.DeclaringType == owner);
    }
    /// <summary>
    /// For a build this repair must not touch. The caller states the expected answer; the real installer then runs and
    /// must leave the prefix and every owner as they were.
    /// </summary>
    public static void RunUntouched(Assembly mod, string expected)
    {
        HarmonyInstance harmony = HarmonyInstance.Create("KMG.Tests.CotwSpontaneousSlot");
        Type adapter = mod.GetType("KingmakerGunslinger.Compatibility.CotwSpontaneousSlotCompatibility", true);
        object answer = Verify(adapter, typeof(CallOfTheWild.Main).Assembly);
        Console.WriteLine("ANSWER " + answer);
        Check(answer is string && ((string)answer).StartsWith(expected, StringComparison.Ordinal), "the build is answered with " + expected);
        Listen(mod, harmony);
        Assembly cotw = typeof(CallOfTheWild.Main).Assembly;
        UnityModManager.modEntries.Clear();
        UnityModManager.modEntries.Add(Entry(Cotw, cotw));
        MethodInfo target = typeof(MechanicActionBarSlotSpontaneusSpell).GetMethod("GetConvertedAbilityData");
        MethodInfo prefix = cotw.GetType("CallOfTheWild.SpellManipulationMechanics.MechanicActionBarSlotSpontaneusSpell__GetConvertedAbilityData__Patch", true).GetMethod("Prefix", Hidden);
        HarmonyInstance.Create(Cotw).Patch(target, new HarmonyMethod(prefix), null, null);
        int before = harmony.GetPatchedMethods().Count();
        string slot = Held(harmony, target);
        adapter.GetMethod("Install", Hidden, null, new[] {mod.GetType("KingmakerGunslinger.Bootstrap.ModContext", true)}, null).Invoke(null, new[] {Context(mod, harmony)});
        Check(adapter.GetField("_patched", Hidden).GetValue(null) == null, "nothing is recorded as installed");
        Check(harmony.GetPatchedMethods().Count() == before && Held(harmony, target) == slot, "no method was patched");
        string wanted = expected == "already-correct" ? "contract.already-correct|" : "contract.refused|";
        Check(Events.Count == 1 && Events[0].StartsWith(wanted, StringComparison.Ordinal) && (expected == "already-correct" || Events[0].Contains("reason=" + expected)),
            "the report gives this answer once: " + string.Join(" & ", Events.ToArray()));
        Console.WriteLine("Untouched-build assertions: PASS=" + _passed + ";FAIL=0");
    }
    private static void CheckForeignTranspilers(Assembly mod, Type adapter, MethodInfo prefix, HarmonyInstance harmony, HarmonyInstance foreign)
    {
        MethodInfo other = typeof(CotwSpontaneousSlotProbe).GetMethod("ForeignTranspiler", Hidden);
        FieldInfo patched = adapter.GetField("_patched", Hidden);
        MethodInfo install = adapter.GetMethod("Install", Hidden, null, new[] {mod.GetType("KingmakerGunslinger.Bootstrap.ModContext", true)}, null);
        var context = new[] {Context(mod, harmony)};
        foreach (string state in new[] {"changed", "failing", "harmless"})
        {
            _harmless = _changing = _throwing = false;
            foreign.Patch(prefix, null, null, new HarmonyMethod(other));
            _changing = state == "changed"; _throwing = state == "failing"; _harmless = state == "harmless";
            install.Invoke(null, context);
            bool expected = state == "harmless";
            Check((patched.GetValue(null) != null) == expected, state + " neighbor: installed=" + expected);
            Check(Transpilers(harmony, prefix, adapter) == (expected ? 1 : 0), state + " neighbor: own transpilers are exact");
            Check((string)adapter.GetProperty("Repair", Hidden).GetValue(null, null) == (expected ? "effective" : "not-installed"), state + " neighbor: the reported state");
            Check(Transpilers(harmony, prefix, typeof(CotwSpontaneousSlotProbe)) == 1, state + " neighbor stays registered");
            _harmless = _changing = _throwing = false;
            if (expected) harmony.Unpatch(prefix, adapter.GetMethod("Transpile", Hidden));
            foreign.Unpatch(prefix, other);
            patched.SetValue(null, null);
            Check(Transpilers(harmony, prefix, adapter) == 0, state + " fixture is clean again");
        }
    }
    public static void Run(Assembly mod)
    {
        HarmonyInstance harmony = HarmonyInstance.Create("KMG.Tests.CotwSpontaneousSlot");
        HarmonyInstance foreign = HarmonyInstance.Create("KMG.Tests.ForeignCotwOwner");
        Type adapter = mod.GetType("KingmakerGunslinger.Compatibility.CotwSpontaneousSlotCompatibility", true);
        Assembly cotw = typeof(CallOfTheWild.Main).Assembly;
        var brokenPrefix = Verify(adapter, cotw) as MethodInfo;
        Check(brokenPrefix != null, "this build's prefix is the reviewed defective one");
        MethodInfo target = typeof(MechanicActionBarSlotSpontaneusSpell).GetMethod("GetConvertedAbilityData");
        try
        {
            UnitDescriptor owner = Owner();
            BlueprintAbility source = Blueprint<BlueprintAbility>(); source.ComponentsArray = new BlueprintComponent[0];
            BlueprintAbility conversion = Blueprint<BlueprintAbility>(); conversion.ComponentsArray = new BlueprintComponent[0];
            Spellbook book = Book(owner, source, conversion);
            AbilityData spell = Spell(source, owner, book);
            var slot = Raw<MechanicActionBarSlotSpontaneusSpell>(); slot.Spell = spell;
            Check(!typeof(MechanicActionBarSlotMemorizedSpell).IsInstanceOfType(slot), "native slot classes are siblings");

            // Same unchecked receiver shape as the installed prefix. Return object
            // before dereferencing a possibly bogus AbilityData; report its type.
            var read = new DynamicMethod("ProbeWrongCotwRead", typeof(object), new[] {typeof(object)}, typeof(CotwSpontaneousSlotProbe), true);
            ILGenerator il = read.GetILGenerator(); il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(MechanicActionBarSlotMemorizedSpell).GetProperty("Spell").GetGetMethod()); il.Emit(OpCodes.Ret);
            object wrong = ((Func<object,object>)read.CreateDelegate(typeof(Func<object,object>)))(slot);
            Console.WriteLine("BASELINE wrongRead=" + (wrong == null ? "null" : wrong.GetType().FullName));
            Check(!ReferenceEquals(wrong, spell), "installed wrong getter does not return spontaneous AbilityData");
            Check(ReferenceEquals(adapter.GetMethod("ReadSpell", Hidden).Invoke(null, new object[] {slot}), spell), "correct read preserves exact spell reference");

            FieldInfo settingsField = typeof(CallOfTheWild.Main).GetField("settings", Hidden);
            object settings = FormatterServices.GetUninitializedObject(settingsField.FieldType);
            settingsField.SetValue(null, settings);
            FieldInfo meta = settings.GetType().GetField("<metamagic_for_spontaneous_spell_conversion>k__BackingField", Hidden);
            HarmonyInstance provider = HarmonyInstance.Create(Cotw);
            provider.Patch(target, new HarmonyMethod(brokenPrefix), null, null);
            foreign.Patch(target, null, new HarmonyMethod(typeof(CotwSpontaneousSlotProbe).GetMethod("NeighborPostfix", Hidden)), null);
            Listen(mod, foreign);
            UnityModManager.modEntries.Clear();
            UnityModManager.modEntries.Add(Entry(Cotw, cotw));
            MethodInfo install = adapter.GetMethod("Install", Hidden, null, new[] {mod.GetType("KingmakerGunslinger.Bootstrap.ModContext", true)}, null);
            Patches before = harmony.GetPatchInfo(target);
            // Match production order: CotW already patched the native method
            // before KMG instruments the existing prefix itself.
            bool nullMetadata = false;
            try { nullMetadata = harmony.GetPatchInfo(brokenPrefix) == null; }
            catch (NullReferenceException) { nullMetadata = true;
                Console.WriteLine("BASELINE installed Harmony12 GetPatchInfo(unpatched) throws NullReferenceException"); }
            Check(nullMetadata, "unpatched prefix has no metadata before real installer");
            CheckForeignTranspilers(mod, adapter, brokenPrefix, harmony, foreign);
            CheckInstaller(mod, adapter, cotw, brokenPrefix, target, harmony, provider);
            object context = Context(mod, harmony);
            install.Invoke(null, new[] {context});
            Check(Equals(adapter.GetField("_patched", Hidden).GetValue(null), brokenPrefix), "real installer reaches patch completion on an unpatched CotW prefix");
            string owners = (string)adapter.GetMethod("Describe", Hidden, null,
                new[] {typeof(HarmonyInstance),typeof(MethodBase)}, null).Invoke(null,new object[] {harmony,target});
            Check(owners.Contains(foreign.Id) && owners.Contains(Cotw) && owners.Contains("NeighborPostfix"), "metadata inspection includes foreign owners and neighbors");
            Check(harmony.GetPatchInfo(brokenPrefix).Transpilers.Count == 1, "real installer registers exactly one correction");
            install.Invoke(null, new[] {context});
            Check(harmony.GetPatchInfo(brokenPrefix).Transpilers.Count == 1, "repeated real installation is idempotent");
            Func<string> failDiagnostic = () => { throw new System.IO.IOException("owned diagnostic fixture"); };
            adapter.GetMethod("Diagnostic", Hidden).Invoke(null, new object[] {"fixture-read-failure", failDiagnostic});
            Check(harmony.GetPatchInfo(brokenPrefix).Transpilers.Count == 1, "diagnostic read failure does not remove or duplicate the correction");
            Patches after = harmony.GetPatchInfo(target);
            Check(before.Prefixes.Count == after.Prefixes.Count &&
                before.Prefixes.Zip(after.Prefixes,(left,right)=>left.owner == right.owner &&
                    left.index == right.index && left.patch == right.patch && left.priority == right.priority).All(value=>value),
                "native prefix ownership/order unchanged");
            Check(before.Postfixes.Count == after.Postfixes.Count &&
                before.Postfixes.Zip(after.Postfixes,(left,right)=>left.owner == right.owner &&
                    left.patch == right.patch && left.index == right.index).All(value=>value),
                "foreign native postfix remains installed unchanged");
            foreach (bool enabled in new[] {false, true})
            {
                meta.SetValue(settings, enabled);
                List<AbilityData> result = slot.GetConvertedAbilityData();
                Check(result.Count == 1 && ReferenceEquals(result[0].Blueprint, conversion), "actual CotW conversion retained; metamagic=" + enabled);
                Check(ReferenceEquals(result[0].ConvertedFrom, spell) && ReferenceEquals(result[0].Spellbook, book) &&
                    ReferenceEquals(result[0].Caster, owner), "conversion preserves exact owner/book/source; metamagic=" + enabled);
            }
            BlueprintAbility variant = Blueprint<BlueprintAbility>(); variant.ComponentsArray = new BlueprintComponent[0];
            AbilityVariants variants = Blueprint<AbilityVariants>(); variants.Variants = new[] {variant};
            BlueprintAbility variantSource = Blueprint<BlueprintAbility>();
            variantSource.ComponentsArray = new BlueprintComponent[] {variants};
            Spellbook variantBook = Book(owner, variantSource, conversion);
            AbilityData variantSpell = Spell(variantSource, owner, variantBook);
            slot.Spell = variantSpell;
            List<AbilityData> withVariants = slot.GetConvertedAbilityData();
            Check(withVariants.Count == 2 && ReferenceEquals(withVariants[1].Blueprint, variant), "CotW variant option retained alongside conversion");
            Check(ReferenceEquals(withVariants[1].ConvertedFrom, variantSpell) && ReferenceEquals(withVariants[1].Spellbook, variantBook), "variant retains exact source/book");
            slot.Spell = spell;
            var memorized = Raw<MechanicActionBarSlotMemorizedSpell>();
            memorized.SpellSlot = new SpellSlot(1, SpellSlotType.Common, 0); memorized.SpellSlot.Spell = spell;
            Check(ReferenceEquals(memorized.Spell, spell), "memorized getter remains unchanged");
            Type memoryPatch = cotw.GetType("CallOfTheWild.SpellManipulationMechanics.MechanicActionBarSlotMemorizedSpell__GetConvertedAbilityData__Patch", true);
            harmony.Patch(typeof(MechanicActionBarSlotMemorizedSpell).GetMethod("GetConvertedAbilityData"),
                new HarmonyMethod(memoryPatch.GetMethod("Prefix", Hidden)), null, null);
            Check(memorized.GetConvertedAbilityData().Any(value => ReferenceEquals(value.Blueprint, conversion)), "valid memorized CotW conversion retained");
            slot.Spell = null;
            Check(slot.GetConvertedAbilityData().Count == 0, "empty native slot is safe");
            slot.Spell = Spell(source, null, book);
            Check(slot.GetConvertedAbilityData().Count == 0, "unbound caster is safe");
            slot.Spell = spell;
            Check(slot.GetConvertedAbilityData().Count == 1, "later native rebind reads ready context without cached empty list");
            Spellbook other = Book(Owner(), source, conversion);
            slot.Spell = Spell(source, owner, other);
            Check(slot.GetConvertedAbilityData().Count == 0, "wrong owner is not substituted");
            Spellbook second = Book(owner, source, conversion);
            slot.Spell = Spell(source, owner, second);
            Check(ReferenceEquals(slot.GetConvertedAbilityData()[0].Spellbook, second), "second spellbook retains its own identity");
            slot.Spell = spell;
            for(int i=0;i<20;i++) Check(slot.GetConvertedAbilityData().Count == 1, "repeated binding " + i);
            Check(((int[])typeof(Spellbook).GetField("m_SpontaneousSlots", Hidden).GetValue(book))[1] == 3, "presentation does not spend slots");
            Check(Equals(Verify(adapter, mod), "prefix-count=0"), "an assembly without the prefix is refused");
            // A neighbor that changes the prefix later, and before our turn, makes the repair step aside.
            CheckLaterConflict(adapter, brokenPrefix, harmony, foreign, when =>
            {
                List<AbilityData> options = slot.GetConvertedAbilityData();
                Check(options.Count == 1 && ReferenceEquals(options[0].Blueprint, conversion) && ReferenceEquals(options[0].ConvertedFrom, spell) &&
                    ReferenceEquals(options[0].Spellbook, book) && ReferenceEquals(options[0].Caster, owner), when + ": an eligible conversion with the right spell, source, book and caster");
                Check(((int[])typeof(Spellbook).GetField("m_SpontaneousSlots", Hidden).GetValue(book))[1] == 3, when + ": no spell slot spent");
            });
            Check(_neighborCalls > 0, "foreign native postfix actually executes after correction");
            CheckPendingStartupCallbacks(mod,context);
            Console.WriteLine("Native-contract adapter assertions: PASS=" + _passed + ";FAIL=0;saveLoad=NOT_RUN");
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            foreign.UnpatchAll(foreign.Id);
            harmony.UnpatchAll(Cotw);
            UnityModManager.modEntries.Clear();
            adapter.GetField("_context", Hidden).SetValue(null,null);
            adapter.GetField("_patched", Hidden).SetValue(null,null);
            _harmless = _changing = _throwing = false;
            foreach(IntPtr block in Blocks) Marshal.FreeHGlobal(block);
        }
    }
}
