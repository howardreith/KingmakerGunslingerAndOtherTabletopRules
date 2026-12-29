using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Spells.Teleportation;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Spell rows in the gamepad destination window, and whatever may cover or replace that window while they are shown.</summary>
    internal static class ConsoleDialogWatchTests
    {
        private sealed class Dialog { internal bool Shown; }

        // The interface as far as the rows can see it: the game's own dialog view, views that something else has made, the clock
        // that every dialog stops, the destination window and the device in use.
        private sealed class Screen : IConsoleRowChoice
        {
            private readonly ConsoleDialogWatch _watch = new ConsoleDialogWatch();
            internal readonly Dialog Own = new Dialog();
            internal readonly List<Dialog> Others = new List<Dialog>();
            internal float TimeScale = 1f, Now = 100f;
            internal bool Rows = true, Gamepad = true, SourceLeft = true, PresenterFree = true;
            internal object Made = new object(), Model;
            internal int Searches, Closed, Cast;
            internal Action WhileClosing = () => { };
            internal Screen() { Model = Made; }

            internal Dialog Open(bool own)
            {
                Dialog dialog = own ? Own : new Dialog();
                if (!own) Others.Add(dialog);
                dialog.Shown = true;
                TimeScale = 0f;
                return dialog;
            }
            internal bool AnyDialog() { Searches++; return Own.Shown || Others.Any(dialog => dialog.Shown); }

            /// <summary>The rows' own update, once in every frame.</summary>
            internal void Update()
            {
                Now += 0.02f;
                if (Rows && (_watch.Covers(Own.Shown, TimeScale, Now, AnyDialog) || !ViewIsCurrent)) Withdraw();
            }
            internal void Choose() { if (Rows) ConsoleRowChoice.Run(this); }

            public bool ViewIsCurrent { get { return Gamepad && ReferenceEquals(Model, Made); } }
            public bool DialogShown { get { return AnyDialog(); } }
            public bool Prepare() { if (!SourceLeft) Withdraw(); return SourceLeft; }
            public bool CanExecute { get { return PresenterFree; } }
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
            foreach (bool own in new[] { true, false })
            {
                Screen screen = Settled();
                screen.Open(own);
                screen.Update();
                Assertions.False(screen.Rows, (own ? "the game's own view" : "a second view") + ": gone at the next update");
            }
            // Something else has set the clock going again beneath a dialog in a second view. The regular search still finds it.
            Screen late = Settled();
            late.Open(false);
            late.TimeScale = 1f;
            int frames = 0;
            while (late.Rows && frames < 1000) { late.Update(); frames++; }
            Assertions.True(frames * 0.02f <= ConsoleDialogWatch.SearchSeconds + 0.02f, "found after " + frames + " frames");

            // What it is for: nothing searches every frame while nothing is shown.
            Screen idle = Settled();
            idle.Searches = 0;
            for (int frame = 0; frame < 500; frame++) idle.Update();
            Assertions.True(idle.Rows && idle.Searches >= 18 && idle.Searches <= 22, "ten seconds, " + idle.Searches + " searches");
            idle.Now = 3f;
            idle.Searches = 0;
            idle.Update();
            Assertions.Equal(1, idle.Searches, "a clock that starts again does not put the search off");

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
                if (change.Contains("clock")) screen.TimeScale = 1f;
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
            busy.PresenterFree = false;
            busy.Choose();
            Assertions.True(busy.Rows && busy.Closed == 0 && busy.Cast == 0, "no room for its confirmation: nothing happens, and it can be chosen again");
            busy.PresenterFree = true;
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
