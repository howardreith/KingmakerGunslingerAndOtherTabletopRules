using System;

namespace KingmakerGunslinger.Spells.Teleportation
{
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
        /// <summary>Asked at every update of the rows: may they stay on screen?</summary>
        internal static bool MayStay(bool viewIsCurrent, Func<bool> dialogShown) { return viewIsCurrent && !dialogShown(); }

        internal static void Run(IConsoleRowChoice row)
        {
            if (!row.ViewIsCurrent || row.DialogShown) { row.Withdraw(); return; }
            if (!row.Prepare() || !row.CanExecute) return;
            row.CloseDestination();
            row.Begin();
        }
    }
}
