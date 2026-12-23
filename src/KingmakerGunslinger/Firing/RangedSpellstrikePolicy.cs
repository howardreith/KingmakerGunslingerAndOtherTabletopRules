namespace KingmakerGunslinger.Firing
{
    internal enum SpellstrikeStep
    {
        /// <summary>The native command proceeds unchanged.</summary>
        Native = 0,
        /// <summary>The normal reload runs first; the same cast is held in the native queue.</summary>
        Reload = 1,
        /// <summary>A reload of this firearm is still running; the same cast stays queued.</summary>
        Wait = 2,
        /// <summary>The cast is dropped with feedback. No spell slot is spent and no spell is left pending.</summary>
        Refuse = 3
    }

    internal enum SpellstrikeRefusal
    {
        None = 0,
        Unloaded = 1,
        CannotFire = 2,
        ReloadDidNotLoad = 3,
        WeaponChanged = 4,
        TargetLost = 5,
        NoStandardAction = 6
    }

    internal enum SpellstrikeFirearm
    {
        /// <summary>The weapon that would deliver the spell is not a firearm.</summary>
        None = 0,
        Ready = 1,
        Empty = 2,
        /// <summary>Wrecked, held after a misfire, restricted or otherwise refused; a reload does not help.</summary>
        Blocked = 3
    }

    /// <summary>
    /// The decision for one Ranged Spellstrike cast. The native game spends the slot, stores the pending spell and builds
    /// its attack directly, so an ordinary attack order's empty-firearm rules never see it. This is asked when the cast is
    /// submitted, each time it leaves the queue, and once more immediately before the slot is spent.
    /// </summary>
    internal static class RangedSpellstrikePolicy
    {
        internal static SpellstrikeStep Submit(SpellstrikeFirearm firearm, bool reloadRequested, bool sameWeapon,
            bool reloadRunning, bool reloadAvailable, bool targetValid, bool standardAction, out SpellstrikeRefusal refusal)
        {
            refusal = SpellstrikeRefusal.None;
            if (!reloadRequested)
            {
                if (firearm == SpellstrikeFirearm.None || firearm == SpellstrikeFirearm.Ready) return SpellstrikeStep.Native;
                if (firearm == SpellstrikeFirearm.Blocked) return Refuse(SpellstrikeRefusal.CannotFire, out refusal);
                if (reloadRunning) return SpellstrikeStep.Wait;
                return reloadAvailable ? SpellstrikeStep.Reload : Refuse(SpellstrikeRefusal.Unloaded, out refusal);
            }
            // One reload is requested for a cast, never a second: whatever is true now decides it.
            if (firearm == SpellstrikeFirearm.None || !sameWeapon) return Refuse(SpellstrikeRefusal.WeaponChanged, out refusal);
            if (!targetValid) return Refuse(SpellstrikeRefusal.TargetLost, out refusal);
            if (firearm == SpellstrikeFirearm.Blocked) return Refuse(SpellstrikeRefusal.CannotFire, out refusal);
            if (reloadRunning) return SpellstrikeStep.Wait;
            if (firearm == SpellstrikeFirearm.Empty) return Refuse(SpellstrikeRefusal.ReloadDidNotLoad, out refusal);
            return standardAction ? SpellstrikeStep.Native : Refuse(SpellstrikeRefusal.NoStandardAction, out refusal);
        }

        /// <summary>The last check, immediately before the native cast spends its slot.</summary>
        internal static bool MayCommit(SpellstrikeFirearm firearm, bool sameWeapon, out SpellstrikeRefusal refusal)
        {
            refusal = !sameWeapon || firearm == SpellstrikeFirearm.None ? SpellstrikeRefusal.WeaponChanged
                : firearm == SpellstrikeFirearm.Empty ? SpellstrikeRefusal.Unloaded
                : firearm == SpellstrikeFirearm.Blocked ? SpellstrikeRefusal.CannotFire
                : SpellstrikeRefusal.None;
            return refusal == SpellstrikeRefusal.None;
        }

        internal static string Message(SpellstrikeRefusal refusal, string weapon, string spell, bool chinese)
        {
            switch (refusal)
            {
                case SpellstrikeRefusal.Unloaded:
                    return chinese ? weapon + "未装填，未施放" + spell + "。请先装填。"
                        : weapon + " is unloaded. " + spell + " was not cast; reload first.";
                case SpellstrikeRefusal.CannotFire:
                    return chinese ? weapon + "现在无法射击，未施放" + spell + "。"
                        : weapon + " cannot fire now. " + spell + " was not cast.";
                case SpellstrikeRefusal.ReloadDidNotLoad:
                    return chinese ? weapon + "未能完成装填，未施放" + spell + "。"
                        : weapon + " was not reloaded. " + spell + " was not cast.";
                case SpellstrikeRefusal.WeaponChanged:
                    return chinese ? "武器已更换，未施放" + spell + "。"
                        : "The weapon changed. " + spell + " was not cast.";
                case SpellstrikeRefusal.TargetLost:
                    return chinese ? "目标已失效，未施放" + spell + "。"
                        : "The target is no longer valid. " + spell + " was not cast.";
                case SpellstrikeRefusal.NoStandardAction:
                    return chinese ? weapon + "已装填，但没有剩余的标准动作，未施放" + spell + "。"
                        : weapon + " is reloaded, but no standard action is left. " + spell + " was not cast.";
                default:
                    return null;
            }
        }

        private static SpellstrikeStep Refuse(SpellstrikeRefusal reason, out SpellstrikeRefusal refusal)
        {
            refusal = reason;
            return SpellstrikeStep.Refuse;
        }
    }
}
