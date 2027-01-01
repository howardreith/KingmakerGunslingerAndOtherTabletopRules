using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Spells.Teleportation;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Spell rows in the gamepad destination window, and whatever may cover or replace that window while they are shown.</summary>
    internal static class ConsoleRowChoiceTests
    {
        private sealed class Dialog { internal bool Shown; }

        // The interface as far as the rows can see it: the game's own dialog view, views that something else has made, the clock
        // that every dialog stops, the destination window and the device in use.
        private sealed class Screen : IConsoleRowChoice
        {
            internal readonly Dialog Own = new Dialog();
            internal readonly List<Dialog> Others = new List<Dialog>();
            internal bool ClockRuns = true;
            internal bool Rows = true, Gamepad = true, SourceLeft = true, Executable = true;
            internal object Made = new object(), Model;
            internal int Closed, Cast;
            internal Action WhileClosing = () => { };
            internal Screen() { Model = Made; }

            internal Dialog Open(bool own)
            {
                Dialog dialog = own ? Own : new Dialog();
                if (!own) Others.Add(dialog);
                dialog.Shown = true;
                ClockRuns = false;
                return dialog;
            }
            internal bool AnyDialog() { return Own.Shown || Others.Any(dialog => dialog.Shown); }

            /// <summary>The rows' own update, once in every frame.</summary>
            internal void Update()
            {
                if (Rows && !ConsoleRowChoice.MayStay(ViewIsCurrent, AnyDialog)) Withdraw();
            }
            internal void Choose() { if (Rows) ConsoleRowChoice.Run(this); }

            public bool ViewIsCurrent { get { return Gamepad && ReferenceEquals(Model, Made); } }
            public bool DialogShown { get { return AnyDialog(); } }
            public bool Prepare() { if (!SourceLeft) Withdraw(); return SourceLeft; }
            public bool CanExecute { get { return Executable; } }
            public void Withdraw() { Rows = false; }
            public void CloseDestination() { Closed++; Rows = false; Model = null; WhileClosing(); }
            public void Begin() { if (!AnyDialog()) Cast++; }
        }

        private static Screen Settled()
        {
            var screen = new Screen();
            for (int frame = 0; frame < 5; frame++) screen.Update();
            Assertions.True(screen.Rows, "the rows stay while nothing covers them");
            return screen;
        }

        internal static void ACoveredRowGoesAtTheNextUpdate()
        {
            // The clock that a dialog stops may have been set going again beneath it. That makes no difference.
            foreach (bool own in new[] { true, false })
                foreach (bool clockRuns in new[] { false, true })
                {
                    Screen screen = Settled();
                    screen.Open(own);
                    screen.ClockRuns = clockRuns;
                    screen.Update();
                    Assertions.False(screen.Rows, (own ? "the game's own view" : "a second view") + ", clock running " + clockRuns + ": gone at the next update");
                }

            foreach (Action<Screen> replaced in new Action<Screen>[] { value => value.Gamepad = false, value => value.Model = new object(), value => value.Model = null })
            {
                Screen screen = Settled();
                replaced(screen);
                screen.Update();
                Assertions.False(screen.Rows, "another device or destination: gone at the next update");
            }
        }

        internal static void AChoiceInTheSameFrameClosesNothing()
        {
            foreach (string change in new[] { "own dialog", "second dialog", "second dialog, clock running", "mouse", "another destination", "no destination" })
            {
                Screen screen = Settled();
                Dialog dialog = null;
                if (change.Contains("dialog")) dialog = screen.Open(change == "own dialog");
                if (change.Contains("clock")) screen.ClockRuns = true;
                if (change == "mouse") screen.Gamepad = false;
                if (change == "another destination") screen.Model = new object();
                if (change == "no destination") screen.Model = null;
                object model = screen.Model;
                screen.Choose();
                Assertions.Equal(0, screen.Closed, change + ": the destination stays as it is");
                Assertions.True(ReferenceEquals(model, screen.Model), change + ": whatever it shows now");
                Assertions.Equal(0, screen.Cast, change + ": nothing is cast");
                Assertions.False(screen.Rows, change + ": only the rows go");
                if (dialog != null) Assertions.True(dialog.Shown, change + ": the dialog is still open");
                screen.Choose();
                Assertions.Equal(0, screen.Closed + screen.Cast, change + ": a second press does nothing");
            }

            Screen gone = Settled();
            gone.SourceLeft = false;
            gone.Choose();
            Assertions.True(!gone.Rows && gone.Closed == 0 && gone.Cast == 0, "the spell is gone: the rows go, the destination stays");
            Screen busy = Settled();
            busy.Executable = false;
            busy.Choose();
            Assertions.True(busy.Rows && busy.Closed == 0 && busy.Cast == 0, "no confirmation or no certain reader: nothing happens, and it can be chosen again");
            busy.Executable = true;
            busy.Choose();
            Assertions.True(busy.Closed == 1 && busy.Cast == 1, "as here");

            Screen plain = Settled();
            plain.Choose();
            plain.Choose();
            Assertions.True(plain.Closed == 1 && plain.Cast == 1, "an undisturbed choice closes the destination and casts, once");
            Screen inside = Settled();
            inside.WhileClosing = () => inside.Open(false);
            inside.Choose();
            Assertions.Equal(0, inside.Cast, "a dialog that the closing itself opens still stops the spell");
        }
    }
}
