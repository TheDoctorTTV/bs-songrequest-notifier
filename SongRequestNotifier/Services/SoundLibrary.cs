using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IPA.Utilities;
using SongRequestNotifier.Configuration;
using UnityEngine;
using UnityEngine.Networking;

namespace SongRequestNotifier.Services
{
    /// <summary>
    /// Scans UserData/SongRequestNotifier/Sounds for .mp3/.ogg/.wav files, loads them into
    /// AudioClips and picks which one to play. Also provides a built-in chime so the mod
    /// works before you add any files.
    /// </summary>
    internal class SoundLibrary : MonoBehaviour
    {
        public const string OffName = "Off";
        public const string BuiltInSoundName = "Built-in chime";

        private static readonly Dictionary<string, AudioType> s_Extensions = new Dictionary<string, AudioType>(StringComparer.OrdinalIgnoreCase)
        {
            { ".mp3", AudioType.MPEG },
            { ".ogg", AudioType.OGGVORBIS },
            { ".wav", AudioType.WAV },
        };

        public static SoundLibrary Instance { get; private set; }

        /// <summary>Raised on the main thread after a scan finishes.</summary>
        public static event Action SoundsChanged;

        public static string SoundsDirectory => Path.Combine(UnityGame.UserDataPath, "SongRequestNotifier", "Sounds");

        public bool IsLoading { get; private set; }

        private readonly Dictionary<string, AudioClip> m_Clips = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private AudioClip m_BuiltIn;
        private readonly System.Random m_Random = new System.Random();
        private string m_LastRandom;

        /// <summary>File names of loaded user sounds, sorted.</summary>
        public IReadOnlyList<string> UserSoundNames => m_Clips.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>Choices for the Sound dropdown: Off, the built-in chime, then the user files.</summary>
        public List<object> DropdownChoices
        {
            get
            {
                var l_List = new List<object> { OffName, BuiltInSoundName };
                l_List.AddRange(UserSoundNames);
                return l_List;
            }
        }

        private void Awake()
        {
            Instance = this;
            m_BuiltIn = CreateChime();
            Rescan();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Rescan()
        {
            if (IsLoading)
                return;
            StartCoroutine(Coroutine_Scan());
        }

        /// <summary>True when the saved settings say no sound should play (Sound is Off and Randomize is off).</summary>
        public static bool IsOff
            => !PluginConfig.Instance.Randomize && PluginConfig.Instance.SelectedSound == OffName;

        /// <summary>The clip to play right now, following the Sound / Randomize settings. Null when Off.</summary>
        public AudioClip PickClip()
        {
            var l_Config = PluginConfig.Instance;
            return l_Config.Randomize ? PickRandomClip() : GetClip(l_Config.SelectedSound);
        }

        /// <summary>A random file from the Sounds folder (never the same one twice in a row), or the chime if there are none.</summary>
        public AudioClip PickRandomClip()
        {
            var l_Names = UserSoundNames;
            if (l_Names.Count == 0)
                return m_BuiltIn;
            if (l_Names.Count == 1)
                return m_Clips[l_Names[0]];

            string l_Pick;
            do { l_Pick = l_Names[m_Random.Next(l_Names.Count)]; } while (l_Pick == m_LastRandom);
            m_LastRandom = l_Pick;
            return m_Clips[l_Pick];
        }

        /// <summary>The clip for a dropdown name: null for Off, the built-in chime if the file is missing.</summary>
        public AudioClip GetClip(string name)
        {
            if (name == OffName)
                return null;
            if (!string.IsNullOrEmpty(name) && m_Clips.TryGetValue(name, out var l_Clip))
                return l_Clip;
            return m_BuiltIn;
        }

        public bool HasSound(string name)
            => name == OffName || name == BuiltInSoundName || (name != null && m_Clips.ContainsKey(name));

        private IEnumerator Coroutine_Scan()
        {
            IsLoading = true;

            var l_Directory = SoundsDirectory;
            string[] l_Files = Array.Empty<string>();
            try
            {
                Directory.CreateDirectory(l_Directory);
                l_Files = Directory.GetFiles(l_Directory)
                    .Where(x => s_Extensions.ContainsKey(Path.GetExtension(x)))
                    .ToArray();
            }
            catch (Exception l_Exception)
            {
                Plugin.Log.Error($"Could not read sounds folder \"{l_Directory}\": {l_Exception.Message}");
            }

            var l_Loaded = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
            foreach (var l_File in l_Files)
            {
                var l_Name = Path.GetFileName(l_File);
                var l_Type = s_Extensions[Path.GetExtension(l_File)];

                using (var l_Request = UnityWebRequestMultimedia.GetAudioClip(new Uri(l_File).AbsoluteUri, l_Type))
                {
                    if (l_Request.downloadHandler is DownloadHandlerAudioClip l_Handler)
                        l_Handler.streamAudio = false;

                    yield return l_Request.SendWebRequest();

                    if (l_Request.result != UnityWebRequest.Result.Success)
                    {
                        Plugin.Log.Warn($"Could not load sound \"{l_Name}\": {l_Request.error}");
                        continue;
                    }

                    AudioClip l_Clip = null;
                    try
                    {
                        l_Clip = DownloadHandlerAudioClip.GetContent(l_Request);
                    }
                    catch (Exception l_Exception)
                    {
                        Plugin.Log.Warn($"Could not decode sound \"{l_Name}\": {l_Exception.Message}");
                    }

                    if (l_Clip == null || l_Clip.length <= 0f)
                    {
                        Plugin.Log.Warn($"Sound \"{l_Name}\" is empty or unsupported, skipping it.");
                        continue;
                    }

                    l_Clip.name = l_Name;
                    l_Loaded[l_Name] = l_Clip;
                }
            }

            /// Swap in the new set and free clips that are gone
            foreach (var l_Old in m_Clips)
            {
                if (!l_Loaded.TryGetValue(l_Old.Key, out var l_New) || l_New != l_Old.Value)
                    Destroy(l_Old.Value);
            }
            m_Clips.Clear();
            foreach (var l_Pair in l_Loaded)
                m_Clips[l_Pair.Key] = l_Pair.Value;

            Plugin.Log.Info($"Loaded {m_Clips.Count} sound(s) from \"{l_Directory}\".");

            IsLoading = false;
            SoundsChanged?.Invoke();
        }

        /// <summary>A short two-note chime, generated so we don't need to ship an audio file.</summary>
        private static AudioClip CreateChime()
        {
            const int SampleRate = 44100;
            const float NoteLength = 0.35f;
            float[] l_Notes = { 880f, 1318.51f }; /// A5, E6

            var l_NoteSamples = (int)(SampleRate * NoteLength);
            var l_Data = new float[l_NoteSamples * l_Notes.Length];

            for (var l_N = 0; l_N < l_Notes.Length; l_N++)
            {
                for (var l_I = 0; l_I < l_NoteSamples; l_I++)
                {
                    var l_T = (float)l_I / SampleRate;
                    var l_Attack = Mathf.Clamp01(l_I / (SampleRate * 0.005f));
                    var l_Decay = Mathf.Exp(-6f * l_T);
                    var l_Wave = Mathf.Sin(2f * Mathf.PI * l_Notes[l_N] * l_T)
                               + 0.3f * Mathf.Sin(4f * Mathf.PI * l_Notes[l_N] * l_T);
                    l_Data[l_N * l_NoteSamples + l_I] = 0.4f * l_Attack * l_Decay * l_Wave;
                }
            }

            var l_Clip = AudioClip.Create(BuiltInSoundName, l_Data.Length, 1, SampleRate, false);
            l_Clip.SetData(l_Data, 0);
            return l_Clip;
        }
    }
}
