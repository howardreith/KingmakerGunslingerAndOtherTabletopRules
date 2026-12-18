using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.AbilityTarget;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.Visual.Decals;
using UnityEngine;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>
    /// The field's edge on the ground, drawn with the game's own area-target decal so that it follows slopes and stairs.
    /// Faint while the field lasts; bright while a dismissal would end this field.
    /// </summary>
    internal sealed class BlackTentaclesEdge : ScreenSpaceDecal
    {
        private static readonly Color Quiet = new Color(0.6f, 0.34f, 0.78f, 0.62f), Chosen = new Color(0.86f, 0.6f, 1f, 0.95f);
        public override DecalType Type { get { return DecalType.GUI; } }

        /// <param name="rise">How far the field's own floor leaves the level of its centre. The ring is not drawn on other storeys.</param>
        internal static BlackTentaclesEdge Attach(Transform field, float radius, float rise)
        {
            AbilityAoERange range = Game.Instance == null || Game.Instance.UI == null || Game.Instance.UI.AbilityTargetSelection == null ? null
                : Game.Instance.UI.AbilityTargetSelection.GetComponent<AbilityAoERange>();
            GUIDecal template = range == null || range.Range == null ? null : range.Range.GetComponent<GUIDecal>();
            Material source = template == null ? null : template.SharedMaterial;
            if (source == null || source.shader.name != "PF/Decals/GUIDecal" || !source.shader.isSupported || !source.IsKeywordEnabled("CIRCLE_ON"))
                throw new InvalidOperationException("The native circular area decal is unavailable.");
            var root = new GameObject("KMG_BlackTentacles_Edge");
            root.SetActive(false);
            root.transform.SetParent(field, false);
            BlackTentaclesEdge edge = root.AddComponent<BlackTentaclesEdge>();
            edge.m_Material = new Material(source) { name = "KMG_BlackTentacles_Edge_Material" };
            edge.Layer = template.Layer;
            edge.SetValidateHeight(false);
            edge.Show(false);
            // The height only lets the ring reach every step of the field's own stairs. Width and depth are the spell's own.
            root.transform.localScale = new Vector3(radius * 2, 2 * (rise + 0.8f), radius * 2);
            root.SetActive(true);
            return edge;
        }

        internal void Show(bool chosen) { MaterialProperties.SetColor("_Color", chosen ? Chosen : Quiet); }

        private void OnDestroy() { if (m_Material != null) Destroy(m_Material); }
    }

    /// <summary>Which field the player is pointing a dismissal at, worked out once per frame for all views.</summary>
    internal static class BlackTentaclesPointer
    {
        private static int s_frame = -1;
        private static AreaEffectEntityData s_chosen;
        private static DismissalCandidate s_candidate;

        /// <summary>The chosen field's place among fields on the same spot, or null when it lies there alone.</summary>
        internal static string Share { get { return Chosen == null || s_candidate == null || s_candidate.Sharing < 2 ? null : s_candidate.Place + " of " + s_candidate.Sharing; } }

        internal static AreaEffectEntityData Chosen
        {
            get
            {
                if (s_frame == Time.frameCount) return s_chosen;
                s_frame = Time.frameCount;
                s_chosen = null;
                AbilityData ability = Game.Instance == null || Game.Instance.SelectedAbilityHandler == null ? null : Game.Instance.SelectedAbilityHandler.Ability;
                if (ability != null && BlackTentaclesRuntime.Blueprints != null)
                    s_chosen = BlackTentaclesControl.AimedAt(ability, ability.Caster.Unit, Game.Instance.DefaultPointerController.WorldPosition, out s_candidate);
                return s_chosen;
            }
        }
    }

    /// <summary>
    /// Two native sounds from the effects bank: the ground breaking open on the cast, and one wet impact when something is
    /// caught, however many are caught at once. A restored field is silent. Whatever still plays stops with the view.
    /// </summary>
    internal sealed class BlackTentaclesSound : MonoBehaviour
    {
        internal const string Bank = "VFX", Erupt = "Vinetrap", Catch = "Hits_Mud_Med";
        private const float QuietSeconds = 0.5f;
        private static bool s_bankRequested;
        private readonly List<uint> _playing = new List<uint>();
        private float _lastCatch = -10;

        internal static int Played { get; private set; }

        internal void PlayErupt() { Post(Erupt); }

        internal void PlayCatch()
        {
            if (Time.unscaledTime - _lastCatch < QuietSeconds) return;
            _lastCatch = Time.unscaledTime;
            Post(Catch);
        }

        private void Post(string name)
        {
            if (!AkSoundEngine.IsInitialized()) return;
            if (!s_bankRequested) { s_bankRequested = true; AkBankManager.LoadBank(Bank, false, false); }
            uint id = AkSoundEngine.PostEvent(name, gameObject);
            if (id == 0) return;
            Played++;
            _playing.Add(id);
        }

        private void OnDestroy()
        {
            if (!AkSoundEngine.IsInitialized()) return;
            foreach (uint id in _playing) AkSoundEngine.StopPlayingID(id);
        }
    }
}
