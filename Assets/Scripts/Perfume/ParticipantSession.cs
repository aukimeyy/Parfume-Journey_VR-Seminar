using System;
using System.Text.RegularExpressions;

namespace Perfume
{
    /// <summary>
    /// The participant number of this run of the app (P01, P02, ...). The researcher gives it to the
    /// participant, who enters the same number in the Qualtrics pre-survey and on the start panel, so
    /// the headset's log and the survey can be matched without a name.
    /// </summary>
    public static class ParticipantSession
    {
        /// <summary>
        /// Exactly 1 letter and 2 digits: P01 ... P99 for participants, T01 for test runs (so their
        /// data never enters the results).
        /// </summary>
        static readonly Regex k_Pattern = new Regex(@"^[A-Z][0-9]{2}$");

        public static string Id { get; private set; } = string.Empty;
        public static bool HasId => Id.Length > 0;

        /// <summary>Raised once the ID is confirmed on the start panel.</summary>
        public static event Action<string> Started;

        public static bool IsValid(string id) => id != null && k_Pattern.IsMatch(id);

        /// <summary>Sets the ID for this run. Returns false (and changes nothing) for an invalid ID.</summary>
        public static bool Begin(string id)
        {
            id = id?.Trim().ToUpperInvariant();
            if (!IsValid(id))
                return false;
            Id = id;
            Started?.Invoke(Id);
            return true;
        }

        /// <summary>Clears the ID, for the next participant or a test.</summary>
        public static void Reset() => Id = string.Empty;
    }
}
