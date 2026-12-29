using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Controllers.Projectiles;
using UnityEngine;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// VIS-05: the Dust Mephit breath keeps the shared native cold cone for
    /// delivery, area, orientation and timing; only the cone the owned Dust
    /// breath itself launches is presented as dust. The visible cone is the
    /// projectile blueprint's cast effect, which native
    /// <c>ProjectileController.CreateView</c> spawns with its one call to
    /// <c>FxHelper.SpawnFxOnPoint(GameObject, Vector3)</c>. The executing
    /// ability is read from the native <c>AbilityExecutionProcess.Tick</c>
    /// that delivers the projectile (the launch, CreateView and the spawn run
    /// synchronously inside it), so the recolour requires the owned Dust
    /// breath execution, not merely the Dust unit.
    ///
    /// Ownership is bound to the native spawn invocation itself: that one call
    /// site in CreateView is made through <see cref="DustMephitBreathPresentation.SpawnCastFx"/>,
    /// which makes the same native call and, for the creation's own projectile
    /// only, adopts the instance it returns. Nothing is left pending between
    /// calls, so a creation that throws, before or after its spawn, cannot lend
    /// its identity to any later spawn, and a spawn made anywhere else (another
    /// caller of the same prefab at the same point) never passes through it.
    /// The adopted instance gets an owned component which clones its materials
    /// and recolours the clones and its particle colours from ice to dust; when
    /// the instance is released to the native pool or destroyed, the component
    /// restores the originals, destroys its clones and removes itself. No shared
    /// prefab, projectile blueprint or material is written, and nothing is
    /// spawned here that native code would not spawn.
    /// </summary>
    [HarmonyPatch(typeof(Kingmaker.Controllers.AbilityExecutionProcess), "Tick")]
    internal static class DustMephitBreathExecutionScope
    {
        internal static Kingmaker.Controllers.AbilityExecutionProcess Current;
        internal static int Frame = -1;

        internal struct Saved { internal bool Entered; internal Kingmaker.Controllers.AbilityExecutionProcess Process; internal int Frame; }

        // A nested execution tick restores the enclosing one when it returns.
        // The native tick catches every exception its delivery raises, so the
        // postfix always runs.
        private static void Prefix(Kingmaker.Controllers.AbilityExecutionProcess __instance, out Saved __state)
        {
            __state = new Saved { Entered = true, Process = Current, Frame = Frame };
            Current = __instance; Frame = Time.frameCount;
        }

        private static void Postfix(Saved __state)
        {
            // Another mod's prefix can skip ours; then there is nothing to restore.
            if (!__state.Entered) return;
            Current = __state.Process; Frame = __state.Frame;
        }

        /// <summary>The ability blueprint executing this frame for this launcher, if any.</summary>
        internal static string ExecutingAbility(Kingmaker.EntitySystem.Entities.UnitEntityData launcher)
        {
            var process = Current;
            if (process == null || Frame != Time.frameCount || process.Context == null ||
                !ReferenceEquals(process.Context.MaybeCaster, launcher) || process.Context.AbilityBlueprint == null)
                return null;
            return process.Context.AbilityBlueprint.AssetGuid;
        }
    }

    [HarmonyPatch(typeof(ProjectileController), "CreateView", new[] { typeof(Projectile), typeof(Vector3?) })]
    internal static class DustMephitBreathPresentation
    {
        /// <summary>Whether CreateView's one cast-effect spawn is made through <see cref="SpawnCastFx"/>.</summary>
        internal static bool Installed;

        private static readonly MethodInfo NativeSpawn = typeof(Kingmaker.Visual.Particles.FxHelper).GetMethod("SpawnFxOnPoint",
            BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(GameObject), typeof(Vector3) }, null);
        private static readonly MethodInfo OwnedSpawn = typeof(DustMephitBreathPresentation).GetMethod("SpawnCastFx",
            BindingFlags.Static | BindingFlags.NonPublic);

        // The one native call is replaced by the same call with the creation's
        // projectile (argument 1) passed along. Unless that call is found exactly
        // once, outside any exception-block boundary, CreateView is left
        // untouched and no cone is recoloured.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> original = instructions.ToList();
            int index = -1;
            for (int position = 0; position < original.Count; position++)
            {
                CodeInstruction value = original[position];
                if ((value.opcode != OpCodes.Call && value.opcode != OpCodes.Callvirt) || !Equals(value.operand, NativeSpawn)) continue;
                if (index >= 0) { Installed = false; return original; }
                index = position;
            }
            if (NativeSpawn == null || OwnedSpawn == null || index < 0 || original[index].blocks.Count != 0) { Installed = false; return original; }
            var values = new List<CodeInstruction>(original);
            // A branch to the call lands on the pushed projectile instead.
            var projectile = new CodeInstruction(OpCodes.Ldarg_1);
            projectile.labels.AddRange(original[index].labels);
            values[index] = new CodeInstruction(OpCodes.Call, OwnedSpawn);
            values.Insert(index, projectile);
            Installed = true;
            return values;
        }

        /// <summary>
        /// CreateView's cast-effect spawn: the native call, then the adoption of
        /// the returned instance when this creation is the owned Dust breath's.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static GameObject SpawnCastFx(GameObject prefab, Vector3 point, Projectile projectile)
        {
            return CastEffectAdoption.Spawn(
                () => Kingmaker.Visual.Particles.FxHelper.SpawnFxOnPoint(prefab, point),
                () => Owns(projectile, prefab, point),
                instance => DustMephitBreathTint.Adopt(instance, projectile.Launcher.UniqueId),
                // Presentation only: the breath and its mechanics are unaffected.
                Debug.LogException);
        }

        private static bool Owns(Projectile projectile, GameObject prefab, Vector3 point)
        {
            return projectile != null && projectile.Launcher != null && projectile.Launcher.Blueprint != null && projectile.Blueprint != null &&
                MephitBreathPolicy.PresentsDustBreath(projectile.Launcher.Blueprint.AssetGuid,
                    DustMephitBreathExecutionScope.ExecutingAbility(projectile.Launcher), projectile.Blueprint.AssetGuid) &&
                ReferenceEquals(prefab, projectile.Blueprint.CastFx.Load()) && point == projectile.LaunchPosition;
        }
    }

    /// <summary>The owned recolour of one Dust Mephit cone instance.</summary>
    internal sealed class DustMephitBreathTint : MonoBehaviour
    {
        private static readonly string[] ColourProperties =
            { "_TintColor", "_Color", "_MainColor", "_ColorTint", "_EmissionColor" };

        // The product builds without UnityEngine.ParticleSystemModule, so the
        // installed particle API is reached by reflection, as the favored
        // class performance ring does.
        private static readonly Type ParticleSystemType = FindType("UnityEngine.ParticleSystem");
        private static readonly PropertyInfo MainProperty = ParticleSystemType == null ? null : ParticleSystemType.GetProperty("main");
        private static readonly PropertyInfo LifetimeProperty = ParticleSystemType == null ? null : ParticleSystemType.GetProperty("colorOverLifetime");
        private static readonly string[] ColourMembers = { "color", "colorMin", "colorMax" };
        private static readonly string[] GradientMembers = { "gradient", "gradientMin", "gradientMax" };

        private sealed class RendererState
        {
            internal Renderer Renderer;
            internal Material[] Original;
            internal Material[] Clones;
        }

        private sealed class ParticleState
        {
            internal object Module;       // boxed MainModule or ColorOverLifetimeModule
            internal PropertyInfo Colour; // startColor or color
            internal object Original;     // boxed MinMaxGradient copy
        }

        private readonly List<RendererState> _renderers = new List<RendererState>();
        private readonly List<ParticleState> _particles = new List<ParticleState>();
        private readonly HashSet<int> _seenRenderers = new HashSet<int>();
        private readonly HashSet<int> _seenSystems = new HashSet<int>();
        private bool _restored;

        // Evidence counters for the native observer: the last restored
        // instance's recolour totals and the renderers it covered.
        internal static int Applied, Restored, Live, LastMaterials, LastParticleColours;
        internal static string LastLauncher;
        internal static string[] LastRenderers = new string[0];
        internal int RecolouredMaterials, RecolouredParticleColours;

        internal static void Adopt(GameObject instance, string launcher)
        {
            DustMephitBreathTint existing = instance.GetComponent<DustMephitBreathTint>();
            if (existing != null) existing.Restore();
            instance.AddComponent<DustMephitBreathTint>().Apply(launcher);
        }

        internal void Apply(string launcher)
        {
            Applied++; Live++; LastLauncher = launcher;
            RecolourNew();
        }

        // The native cone attaches its effect children after the view is
        // created, so new renderers and particle systems are recoloured as
        // they appear, for as long as this instance is active.
        private void LateUpdate()
        {
            if (!_restored) RecolourNew();
        }

        private void RecolourNew()
        {
            if (ParticleSystemType != null && MainProperty != null)
                foreach (Component system in GetComponentsInChildren(ParticleSystemType, true))
                {
                    if (system == null || !_seenSystems.Add(system.GetInstanceID())) continue;
                    Renderer drawn = system.GetComponent<Renderer>();
                    bool subtractive = drawn != null && drawn.sharedMaterial != null &&
                        MephitBreathPolicy.IsSubtractiveMaterial(drawn.sharedMaterial.name);
                    TintModule(MainProperty.GetValue(system, null), "startColor", false, subtractive);
                    if (LifetimeProperty != null) TintModule(LifetimeProperty.GetValue(system, null), "color", true, subtractive);
                }
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || !_seenRenderers.Add(renderer.GetInstanceID())) continue;
                Material[] original = renderer.sharedMaterials;
                var clones = new Material[original.Length];
                for (int index = 0; index < original.Length; index++)
                {
                    if (original[index] == null) continue;
                    clones[index] = new Material(original[index]) { name = original[index].name + "_KMG_Dust" };
                    bool subtractive = MephitBreathPolicy.IsSubtractiveMaterial(original[index].name);
                    foreach (string property in ColourProperties)
                        if (clones[index].HasProperty(property))
                            clones[index].SetColor(property, Tint(clones[index].GetColor(property), subtractive));
                    RecolouredMaterials++;
                }
                renderer.sharedMaterials = clones;
                _renderers.Add(new RendererState { Renderer = renderer, Original = original, Clones = clones });
            }
        }

        // The module structs write through to their particle system, so a
        // boxed copy is enough to read and assign the colour.
        private void TintModule(object module, string member, bool onlyIfEnabled, bool subtractive)
        {
            if (module == null) return;
            Type type = module.GetType();
            if (onlyIfEnabled)
            {
                PropertyInfo enabled = type.GetProperty("enabled");
                if (enabled == null || !(bool)enabled.GetValue(module, null)) return;
            }
            PropertyInfo colour = type.GetProperty(member);
            if (colour == null || !colour.CanRead || !colour.CanWrite) return;
            object original = colour.GetValue(module, null);
            object tinted = colour.GetValue(module, null); // a separate boxed copy
            if (original == null || tinted == null) return;
            Type gradientType = tinted.GetType();
            foreach (string name in ColourMembers)
            {
                PropertyInfo value = gradientType.GetProperty(name);
                if (value != null && value.CanWrite && value.PropertyType == typeof(Color))
                    value.SetValue(tinted, Tint((Color)value.GetValue(tinted, null), subtractive), null);
            }
            foreach (string name in GradientMembers)
            {
                PropertyInfo value = gradientType.GetProperty(name);
                if (value != null && value.CanWrite && value.PropertyType == typeof(Gradient))
                    value.SetValue(tinted, Tint((Gradient)value.GetValue(tinted, null), subtractive), null);
            }
            _particles.Add(new ParticleState { Module = module, Colour = colour, Original = original });
            colour.SetValue(module, tinted, null);
            RecolouredParticleColours++;
        }

        internal void Restore()
        {
            if (_restored) return;
            _restored = true; Restored++; Live--;
            LastMaterials = RecolouredMaterials; LastParticleColours = RecolouredParticleColours;
            var names = new List<string>();
            foreach (RendererState state in _renderers)
                if (state.Renderer != null) names.Add(state.Renderer.GetType().Name + ":" + state.Renderer.name);
            LastRenderers = names.ToArray();
            foreach (ParticleState state in _particles)
                try { state.Colour.SetValue(state.Module, state.Original, null); }
                catch (Exception) { /* the system was destroyed with its object */ }
            foreach (RendererState state in _renderers)
            {
                if (state.Renderer != null) state.Renderer.sharedMaterials = state.Original;
                foreach (Material clone in state.Clones)
                    if (clone != null) Destroy(clone);
            }
            _particles.Clear(); _renderers.Clear();
            Destroy(this);
        }

        // The native pool deactivates a released instance; a destroyed one
        // is disabled first as well.
        private void OnDisable() { Restore(); }
        private void OnDestroy() { Restore(); }

        private static Color Tint(Color value, bool subtractive)
        {
            float[] dust = subtractive ? MephitBreathPolicy.DustTintSubtractive(value.r, value.g, value.b, value.a)
                : MephitBreathPolicy.DustTint(value.r, value.g, value.b, value.a);
            return new Color(dust[0], dust[1], dust[2], dust[3]);
        }

        private static Gradient Tint(Gradient value, bool subtractive)
        {
            if (value == null) return null;
            GradientColorKey[] keys = value.colorKeys;
            for (int index = 0; index < keys.Length; index++) keys[index].color = Tint(keys[index].color, subtractive);
            var tinted = new Gradient { mode = value.mode };
            tinted.SetKeys(keys, value.alphaKeys);
            return tinted;
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }
    }
}
