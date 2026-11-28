using System;
using UnityEngine;
using Zenject;

namespace SongRequestNotifier.Services
{
    /// <summary>
    /// Lives in the gameplay (Player) container: created when a map starts, disposed when
    /// you leave it. Tells <see cref="NotifierPlayer"/> whether we are in a map right now.
    /// </summary>
    internal class GameplayTracker : IInitializable, IDisposable
    {
        public static bool InGameplay { get; private set; }

        /// <summary>Time.realtimeSinceStartup when the last map ended.</summary>
        public static float LastGameplayEnd { get; private set; } = -1000f;

        public void Initialize()
        {
            InGameplay = true;
        }

        public void Dispose()
        {
            InGameplay = false;
            LastGameplayEnd = Time.realtimeSinceStartup;
        }
    }
}
