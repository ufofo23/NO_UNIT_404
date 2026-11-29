using System.Collections.Generic;

namespace NO404.Core
{
    /// <summary>
    /// The developer start's hand-picked random quests: one night whose randoms are chosen
    /// by a tester instead of drawn.
    ///
    /// The draw (v5.1 4.4) is what a player gets and it should stay untouched, but it makes
    /// one particular random a matter of luck to reach - N2-R07 might take twenty seeds. This
    /// lets the developer start name the randoms outright. The main and the story subquest are
    /// still placed by the pool as usual; only the random slots are replaced.
    ///
    /// Like <see cref="MainOnlyMode"/> it is a switch on the sitting, not a fact about the
    /// campaign: it is not saved, not mirrored, and <see cref="DevConsole.Enabled"/> keeps it
    /// out of a release build. It applies to the one night it was set for, so the nights after
    /// it are drawn normally from the campaign seed, which this never spends.
    /// </summary>
    public static class DevQuestPick
    {
        static int _night;
        static readonly List<string> _picks = new List<string>();

        /// <summary>True while a night has hand-picked randoms waiting for it.</summary>
        public static bool Active { get { return _night > 0 && DevConsole.Enabled; } }

        /// <summary>
        /// Sets the randoms for <paramref name="night"/>, in the order they should be handed
        /// out. Null or empty means that night is drawn normally.
        /// </summary>
        public static void Set(int night, IList<string> caseIds)
        {
            if (!DevConsole.Enabled) return;

            _picks.Clear();
            _night = 0;
            if (caseIds == null || caseIds.Count == 0 || night < 1) return;

            for (int i = 0; i < caseIds.Count; i++)
                if (!string.IsNullOrEmpty(caseIds[i]) && !_picks.Contains(caseIds[i])) _picks.Add(caseIds[i]);

            if (_picks.Count == 0) return;

            _night = night;
            Log.Info("Dev", "night " + night + " randoms picked by hand: " + string.Join(", ", _picks.ToArray()));
        }

        public static void Clear()
        {
            _picks.Clear();
            _night = 0;
        }

        /// <summary>The hand-picked randoms for this night, or false when it is drawn normally.</summary>
        public static bool TryGet(int night, out IReadOnlyList<string> caseIds)
        {
            caseIds = _picks;
            return Active && night == _night;
        }

        /// <summary>
        /// Where a case sits among the night's hand-picked randoms, or -1. The night's queue
        /// uses it so the first pick lands in slot A, the second in slot B and so on (v5.1 4.2).
        /// </summary>
        public static int OrderOf(int night, string caseId)
        {
            if (!Active || night != _night) return -1;
            return _picks.IndexOf(caseId);
        }
    }
}
