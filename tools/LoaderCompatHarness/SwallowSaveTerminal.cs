using System;

namespace KmgLoaderCompatHarness
{
    internal static class SwallowSaveTerminal
    {
        internal static bool Complete(bool callbackReceived, bool commitPending, bool loadPending)
        {
            return callbackReceived && !commitPending && !loadPending;
        }

        internal static Action RestoreTemporaryAbility(bool added, Action remove, Action restore)
        {
            return added ? remove : restore;
        }
    }
}
