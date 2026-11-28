using SongRequestNotifier.Configuration;
using UnityEngine;

namespace SongRequestNotifier.Services
{
    /// <summary>
    /// Runs on the main thread: picks up added songs from <see cref="RequestEvents"/> and plays one
    /// sound per request, spaced out so they never overlap. With "Menus only", requests during a
    /// map are held and give one sound once you are back in the menu.
    /// </summary>
    internal class NotifierPlayer : MonoBehaviour
    {
        /// <summary>Minimum seconds from the start of one request sound to the next.</summary>
        private const float GapBetweenSounds = 2.5f;

        /// <summary>Extra pause after a sound that is longer than the gap.</summary>
        private const float PauseAfterLongSound = 0.25f;

        /// <summary>Seconds to wait after leaving a map, so the sound doesn't play during the fade.</summary>
        private const float MenuReturnDelay = 1.5f;

        /// <summary>Don't queue more than this many sounds (e.g. a moderator adding a whole list).</summary>
        private const int MaxQueued = 10;

        public static NotifierPlayer Instance { get; private set; }

        private AudioSource m_Source;
        private bool m_HeldForMenu;
        private int m_Queued;
        private float m_NextAllowedTime;

        private void Awake()
        {
            Instance = this;

            m_Source = gameObject.AddComponent<AudioSource>();
            m_Source.playOnAwake = false;
            m_Source.spatialBlend = 0f;
            m_Source.bypassEffects = true;
            m_Source.bypassListenerEffects = true;
            m_Source.bypassReverbZones = true;
            m_Source.ignoreListenerPause = true;
            m_Source.ignoreListenerVolume = false;
            m_Source.priority = 0;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            var l_Config = PluginConfig.Instance;
            if (l_Config == null)
                return;

            DelayedSave.Tick();

            var l_Added = RequestEvents.TakePending();

            if (SoundLibrary.IsOff)
            {
                m_Queued = 0;
                m_HeldForMenu = false;
                return;
            }

            if (l_Added > 0)
            {
                if (l_Config.MenusOnly && GameplayTracker.InGameplay)
                    m_HeldForMenu = true; /// several requests in one map still give one sound
                else
                    m_Queued = Mathf.Min(m_Queued + l_Added, MaxQueued);
            }

            if (m_HeldForMenu
                && !GameplayTracker.InGameplay
                && Time.realtimeSinceStartup - GameplayTracker.LastGameplayEnd >= MenuReturnDelay)
            {
                m_HeldForMenu = false;
                m_Queued = Mathf.Max(m_Queued, 1);
            }

            /// "Menus only" switched on while sounds were waiting: hold them for the menu
            if (m_Queued > 0 && l_Config.MenusOnly && GameplayTracker.InGameplay)
            {
                m_Queued = 0;
                m_HeldForMenu = true;
            }

            if (m_Queued > 0 && Time.realtimeSinceStartup >= m_NextAllowedTime)
            {
                m_Queued--;
                PlayRequestSound();
            }
        }

        private void PlayRequestSound()
        {
            var l_Clip = SoundLibrary.Instance?.PickClip();
            if (l_Clip == null)
                return;

            Play(l_Clip);
            m_NextAllowedTime = Time.realtimeSinceStartup + Mathf.Max(GapBetweenSounds, l_Clip.length + PauseAfterLongSound);
        }

        /// <summary>Play a clip at the saved volume.</summary>
        public void Play(AudioClip clip)
            => Play(clip, PluginConfig.Instance.Volume);

        /// <summary>Play a clip at a given volume (0 - 100); the Test button uses the unsaved page volume.</summary>
        public void Play(AudioClip clip, int volume)
        {
            if (clip == null)
                return;

            m_Source.PlayOneShot(clip, Mathf.Clamp01(volume / 100f));
        }
    }
}
