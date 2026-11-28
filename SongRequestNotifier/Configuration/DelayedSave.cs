using System;
using UnityEngine;

namespace SongRequestNotifier.Configuration
{
    /// <summary>
    /// Saves settings a short moment after the last change, so dragging a slider writes the
    /// config once instead of on every step. Ticked from <see cref="Services.NotifierPlayer"/>.
    /// </summary>
    internal static class DelayedSave
    {
        public const float Delay = 0.5f;

        private static Action s_PendingApply;
        private static float s_SaveAt;

        /// <summary>
        /// Schedule <paramref name="apply"/> (which copies a page's values into the config) to run
        /// after <see cref="Delay"/>. A newer request replaces an older one and restarts the timer.
        /// </summary>
        public static void Request(Action apply)
        {
            s_PendingApply = apply;
            s_SaveAt = Time.realtimeSinceStartup + Delay;
        }

        public static void Tick()
        {
            if (s_PendingApply != null && Time.realtimeSinceStartup >= s_SaveAt)
                Flush();
        }

        /// <summary>Save right now if anything is waiting (a page opening, or the game closing).</summary>
        public static void Flush()
        {
            var l_Apply = s_PendingApply;
            s_PendingApply = null;
            if (l_Apply == null)
                return;

            try
            {
                l_Apply();
                PluginConfig.Instance.Changed();
                var l_Config = PluginConfig.Instance;
                Plugin.Log.Info($"Settings saved: Sound={l_Config.SelectedSound}, Randomize={l_Config.Randomize}, "
                    + $"MenusOnly={l_Config.MenusOnly}, Volume={l_Config.Volume}");
            }
            catch (Exception l_Exception)
            {
                Plugin.Log.Error($"Saving settings failed: {l_Exception}");
            }
        }
    }
}
