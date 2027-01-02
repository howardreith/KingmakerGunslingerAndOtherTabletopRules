using System;
using System.Collections.Generic;
using Kingmaker.View.Animation;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Assets
{
    internal enum FirearmPresentationReadiness
    {
        NativeFallback = 0,
        AutonomousCandidate = 1,
        HumanAccepted = 2
    }

    internal enum FirearmHolsterPolicy
    {
        NativeFallback = 0,
        Custom = 1,
        Hidden = 2
    }

    /// <summary>
    /// Declares which custom presentation capabilities are trusted for each
    /// firearm. A disabled or unavailable capability preserves the cloned native
    /// Light/Heavy Crossbow presentation instead of replacing it with null.
    /// </summary>
    internal sealed class FirearmPresentationProfile
    {
        private static readonly Dictionary<FirearmKind, FirearmPresentationProfile>
            Profiles = new Dictionary<FirearmKind, FirearmPresentationProfile>
            {
                // Handguns use independently calibrated PiercingOneHanded held
                // frames. No compatible custom belt or sheath model exists, so
                // their stored world presentation is deliberately hidden while
                // the native inventory doll-room path remains available.
                { FirearmKind.Pistol, new FirearmPresentationProfile(
                    FirearmKind.Pistol, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Hidden,
                    WeaponAnimationStyle.PiercingOneHanded, false) },
                { FirearmKind.Revolver, new FirearmPresentationProfile(
                    FirearmKind.Revolver, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Hidden,
                    WeaponAnimationStyle.PiercingOneHanded, false) },

                { FirearmKind.DoubleBarreledPistol, new FirearmPresentationProfile(
                    FirearmKind.DoubleBarreledPistol, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Hidden,
                    WeaponAnimationStyle.PiercingOneHanded, false) },

                // All long guns use canonical project meshes with independent
                // Heavy-Crossbow-donor-calibrated back frames.
                { FirearmKind.Musket, new FirearmPresentationProfile(
                    FirearmKind.Musket, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Custom, null, false) },
                { FirearmKind.DoubleBarreledMusket, new FirearmPresentationProfile(
                    FirearmKind.DoubleBarreledMusket, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Custom, null, false) },
                { FirearmKind.Blunderbuss, new FirearmPresentationProfile(
                    FirearmKind.Blunderbuss, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Custom, null, false) },
                { FirearmKind.Rifle, new FirearmPresentationProfile(
                    FirearmKind.Rifle, FirearmPresentationReadiness.AutonomousCandidate,
                    FirearmHolsterPolicy.Custom, null, false) }
            };

        private FirearmPresentationProfile(FirearmKind kind,
            FirearmPresentationReadiness equippedReadiness,
            FirearmHolsterPolicy holsterPolicy,
            WeaponAnimationStyle? animation, bool overrideAttachSlots)
        {
            Kind = kind;
            EquippedReadiness = equippedReadiness;
            Holster = holsterPolicy;
            Animation = animation;
            OverrideAttachSlots = overrideAttachSlots;
        }

        internal FirearmKind Kind { get; private set; }
        internal FirearmPresentationReadiness EquippedReadiness { get; private set; }
        internal FirearmHolsterPolicy Holster { get; private set; }
        internal WeaponAnimationStyle? Animation { get; private set; }
        internal bool OverrideAttachSlots { get; private set; }
        internal string EquippedPolicy
        {
            get { return EquippedReadiness.ToString(); }
        }
        internal string HolsterPolicy
        {
            get
            {
                return Holster == FirearmHolsterPolicy.Hidden ? "hidden" :
                    Holster == FirearmHolsterPolicy.Custom ? "custom-belt/back" :
                    "native-fallback";
            }
        }
        internal bool HideHolsteredModel
        {
            get { return Holster == FirearmHolsterPolicy.Hidden; }
        }
        internal GameObject EquippedModel
        {
            get
            {
                if (EquippedReadiness ==
                    FirearmPresentationReadiness.NativeFallback) return null;
                return FirearmAssetRuntime.HasValidatedPrefab(Kind)
                    ? FirearmAssetRuntime.GetPrefab(Kind) : null;
            }
        }
        internal GameObject BeltModel
        {
            get
            {
                return Holster == FirearmHolsterPolicy.Custom
                    ? FirearmAssetRuntime.GetBeltPrefab(Kind)
                    : null;
            }
        }
        internal GameObject SheathModel { get { return null; } }

        internal bool IsLongGun
        {
            get { return FirearmHandednessPolicy.Matches(Kind, FirearmHandedness.TwoHanded); }
        }

        /// <summary>
        /// The held off-hand rotation of every one-handed firearm mesh (pistols and revolvers), applied by the native
        /// EquipmentOffsets m_OffHand: half a turn about the weapon bone's Z axis. Measured natively on the female Human
        /// and Small (halfling) rigs: the off-hand barrel then points forward like the main-hand barrel and the grip
        /// stays in the palm. The main hand keeps its calibrated identity frame.
        /// </summary>
        internal static readonly Vector3 OneHandedOffHandEuler = new Vector3(0f, 0f, 180f);

        internal static FirearmPresentationProfile Require(FirearmKind kind)
        {
            FirearmPresentationProfile result;
            if (!Profiles.TryGetValue(kind, out result))
                throw new InvalidOperationException("No firearm presentation profile: " + kind);
            return result;
        }
    }
}
