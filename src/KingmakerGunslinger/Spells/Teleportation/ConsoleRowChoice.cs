using System;

namespace KingmakerGunslinger.Spells.Teleportation
{
    /// <summary>
    /// When the slow search of every loaded dialog view is due, for spell rows that are on screen. The game's own view is read
    /// directly in every frame. A dialog in any other view is found through the clock: every gamepad dialog stops the interface's
    /// time as it is made, whichever view shows it, so while that time does not run normally the search runs in every frame. It
    /// also runs twice a second, in case something else has set the clock going again beneath a dialog.
    /// </summary>
    internal sealed class ConsoleDialogWatch
    {
        internal const float SearchSeconds = 0.5f;
        private float _next;

        internal bool Covers(bool ownViewShown, float interfaceTimeScale, float now, Func<bool> searchAll)
        {
            if (ownViewShown) return true;
            if (interfaceTimeScale == 1f && now < _next && _next - now <= SearchSeconds) return false;
            _next = now + SearchSeconds;
            return searchAll();
        }
    }

    /// <summary>What a chosen gamepad row asks of the game and does to it.</summary>
    internal interface IConsoleRowChoice
    {
        /// <summary>The gamepad is still in use, and the destination on screen is the one these rows were made for.</summary>
        bool ViewIsCurrent { get; }
        /// <summary>Another dialog is shown in any view. Always the complete search.</summary>
        bool DialogShown { get; }
        /// <summary>Reads the spell anew. False when it is gone, which has been dealt with.</summary>
        bool Prepare();
        bool CanExecute { get; }
        /// <summary>Takes these rows away, and touches nothing else.</summary>
        void Withdraw();
        void CloseDestination();
        void Begin();
    }

    /// <summary>
    /// A row can still be chosen in the frame in which a dialog, another destination or the mouse has replaced it. Everything that
    /// could refuse the spell is therefore asked before the destination is closed. Refused, only the rows go.
    /// </summary>
    internal static class ConsoleRowChoice
    {
        internal static void Run(IConsoleRowChoice row)
        {
            if (!row.ViewIsCurrent || row.DialogShown) { row.Withdraw(); return; }
            if (!row.Prepare() || !row.CanExecute) return;
            row.CloseDestination();
            row.Begin();
        }
    }
}
