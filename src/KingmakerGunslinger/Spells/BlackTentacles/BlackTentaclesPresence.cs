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
        private static readonly Color Quiet = new Color(0.42f, 0.22f, 0.55f, 0.42f), Chosen = new Color(0.86f, 0.6f, 1f, 0.95f);
        public override DecalType Type { get { return DecalType.GUI; } }

        internal static BlackTentaclesEdge Attach(Transform field, float radius)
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
            // The extra height only lets the ring reach every step of a staircase. Width and depth are the spell's own.
            root.transform.localScale = new Vector3(radius * 2, 12f, radius * 2);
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

        internal static AreaEffectEntityData Chosen
        {
            get
            {
                if (s_frame == Time.frameCount) return s_chosen;
                s_frame = Time.frameCount;
                s_chosen = null;
                AbilityData ability = Game.Instance == null || Game.Instance.SelectedAbilityHandler == null ? null : Game.Instance.SelectedAbilityHandler.Ability;
                if (ability != null && BlackTentaclesRuntime.Blueprints != null && ReferenceEquals(ability.Blueprint, BlackTentaclesRuntime.Blueprints.Dismiss))
                    s_chosen = BlackTentaclesControl.DismissalAt(ability.Caster.Unit, Game.Instance.DefaultPointerController.WorldPosition);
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
