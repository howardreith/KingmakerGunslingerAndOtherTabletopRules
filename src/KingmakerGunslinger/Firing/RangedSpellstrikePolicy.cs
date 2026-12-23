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
        NoStandardAction = 6,
        ActionUnavailable = 7,
        SpellstrikeOff = 8,
        HeldAfterMisfire = 9
    }

    internal enum SpellstrikeFirearm
    {
        /// <summary>The weapon that would deliver the spell is not a firearm.</summary>
        None = 0,
        Ready = 1,
        Empty = 2,
        /// <summary>Wrecked, held after a misfire, restricted or otherwise refused; a reload does not help.</summary>
        Blocked = 3,
        /// <summary>Broken by a misfire: only an ordinary attack order fires it before it is repaired.</summary>
        Held = 4
    }

    /// <summary>
    /// The decision for one Ranged Spellstrike cast. The native game spends the slot, stores the pending spell and builds
    /// its attack directly, so an ordinary attack order's empty-firearm rules never see it. This is asked when the cast is
    /// submitted, each time it leaves the queue, and once more immediately before the slot is spent.
    /// </summary>
    internal static class RangedSpellstrikePolicy
    {
        internal static SpellstrikeStep Submit(SpellstrikeFirearm firearm, bool reloadRequested, bool sameWeapon,
            bool reloadRunning, bool reloadAvailable, bool targetValid, bool actionLeft, out SpellstrikeRefusal refusal)
        {
            refusal = SpellstrikeRefusal.None;
            if (!reloadRequested)
            {
                if (firearm == SpellstrikeFirearm.None || firearm == SpellstrikeFirearm.Ready) return SpellstrikeStep.Native;
                if (firearm == SpellstrikeFirearm.Blocked) return Refuse(SpellstrikeRefusal.CannotFire, out refusal);
                if (firearm == SpellstrikeFirearm.Held) return Refuse(SpellstrikeRefusal.HeldAfterMisfire, out refusal);
                // Never buy a reload for a cast whose own action is already gone.
                if (!actionLeft) return Refuse(SpellstrikeRefusal.ActionUnavailable, out refusal);
                if (reloadRunning) return SpellstrikeStep.Wait;
                return reloadAvailable ? SpellstrikeStep.Reload : Refuse(SpellstrikeRefusal.Unloaded, out refusal);
            }
            // One reload is requested for a cast, never a second: whatever is true now decides it.
            if (firearm == SpellstrikeFirearm.None && sameWeapon) return Refuse(SpellstrikeRefusal.SpellstrikeOff, out refusal);
            if (firearm == SpellstrikeFirearm.None || !sameWeapon) return Refuse(SpellstrikeRefusal.WeaponChanged, out refusal);
            if (!targetValid) return Refuse(SpellstrikeRefusal.TargetLost, out refusal);
            if (firearm == SpellstrikeFirearm.Blocked) return Refuse(SpellstrikeRefusal.CannotFire, out refusal);
            if (firearm == SpellstrikeFirearm.Held) return Refuse(SpellstrikeRefusal.HeldAfterMisfire, out refusal);
            if (reloadRunning) return SpellstrikeStep.Wait;
            if (firearm == SpellstrikeFirearm.Empty) return Refuse(SpellstrikeRefusal.ReloadDidNotLoad, out refusal);
            return actionLeft ? SpellstrikeStep.Native : Refuse(SpellstrikeRefusal.NoStandardAction, out refusal);
        }

        /// <summary>
        /// In real time a spent action returns within seconds, so a reload that lacks nothing else waits for it. In turn-based
        /// combat it is gone for the turn, and the cast is refused.
        /// </summary>
        internal static bool ReloadMayWait(bool turnBasedCombat, bool actionCoolingDown, bool otherwiseAvailable)
        {
            return !turnBasedCombat && actionCoolingDown && otherwiseAvailable;
        }

        /// <summary>The last check, immediately before the native cast spends its slot.</summary>
        internal static bool MayCommit(SpellstrikeFirearm firearm, bool sameWeapon, out SpellstrikeRefusal refusal)
        {
            refusal = !sameWeapon || firearm == SpellstrikeFirearm.None ? SpellstrikeRefusal.WeaponChanged
                : firearm == SpellstrikeFirearm.Empty ? SpellstrikeRefusal.Unloaded
                : firearm == SpellstrikeFirearm.Blocked ? SpellstrikeRefusal.CannotFire
                : firearm == SpellstrikeFirearm.Held ? SpellstrikeRefusal.HeldAfterMisfire
                : SpellstrikeRefusal.None;
            return refusal == SpellstrikeRefusal.None;
        }

        /// <summary>
        /// While a cast waits for its reload, the companion AI may not replace it: native submission clears the whole queue,
        /// which would drop the player's cast without a word. The player's own orders replace it, except as HeldCastStays says.
        /// </summary>
        internal static bool MayReplaceHeldCast(bool heldCast, bool fromAi, bool isHeldCastOrItsReload)
        {
            return !heldCast || !fromAi || isHeldCastOrItsReload;
        }

        /// <summary>
        /// A swift or free action does not replace a cast that waits in its own slot, so it does not replace one that waits
        /// for its reload either. A reload ordered by hand is a new order for the same firearm and does replace it.
        /// </summary>
        internal static bool HeldCastStays(bool heldCast, bool isHeldCastOrAReload, bool swiftOrFreeAction)
        {
            return heldCast && !isHeldCastOrAReload && swiftOrFreeAction;
        }

        /// <summary>The AI reissues an automatic cast several times a second; the same refusal is reported once.</summary>
        internal static bool Announce(bool fromAi, bool sameAsLastAiRefusal)
        {
            return !fromAi || !sameAsLastAiRefusal;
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
                    return chinese ? weapon + "已装填，但剩余动作不足，未施放" + spell + "。"
                        : weapon + " is reloaded, but too few actions are left. " + spell + " was not cast.";
                case SpellstrikeRefusal.ActionUnavailable:
                    return chinese ? "剩余动作不足，未施放" + spell + "。"
                        : "Too few actions are left. " + spell + " was not cast.";
                case SpellstrikeRefusal.SpellstrikeOff:
                    return chinese ? "远程法术打击已关闭，未施放" + spell + "。"
                        : "Ranged Spellstrike is off. " + spell + " was not cast.";
                case SpellstrikeRefusal.HeldAfterMisfire:
                    return chinese ? weapon + "哑火后已停止射击，未施放" + spell + "。请先修理枪械。"
                        : weapon + " is held after a misfire. " + spell + " was not cast; repair the firearm first.";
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
