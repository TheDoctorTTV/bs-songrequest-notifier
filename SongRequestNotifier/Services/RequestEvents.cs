using System.Threading;

namespace SongRequestNotifier.Services
{
    /// <summary>
    /// Thread-safe hand-off from the BeatSaberPlus callback (which may run on a web-request
    /// thread) to the Unity main thread, where <see cref="NotifierPlayer"/> picks it up.
    /// </summary>
    internal static class RequestEvents
    {
        private static int s_Pending;

        public static void NotifySongAdded()
            => Interlocked.Increment(ref s_Pending);

        /// <summary>Returns how many songs were added since the last call, and resets the count.</summary>
        public static int TakePending()
            => Interlocked.Exchange(ref s_Pending, 0);
    }
}
