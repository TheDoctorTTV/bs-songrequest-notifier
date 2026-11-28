using System;
using System.Collections.Generic;
using System.ComponentModel;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.Parser;
using SongRequestNotifier.Configuration;
using SongRequestNotifier.Services;

namespace SongRequestNotifier.UI
{
    /// <summary>
    /// Backs one settings page (the main menu screen or the Mods tab next to the song list).
    /// Every change is applied right away on the page and saved to the config 0.5 s after the
    /// last change (<see cref="DelayedSave"/>). <see cref="Reload"/> refills the page from the
    /// config whenever it opens, so both pages always show what is saved.
    /// </summary>
    internal class SettingsHost : INotifyPropertyChanged
    {
        public const string ResourceName = "SongRequestNotifier.UI.Settings.bsml";

        /// <summary>Longest sound name shown in the dropdown before it's cut off with "...".</summary>
        private const int MaxSoundNameLength = 17;

        private const string PlayAlways = "Always";
        private const string PlayMenusOnly = "Menus only";

        public event PropertyChangedEventHandler PropertyChanged;

        [UIParams]
        private BSMLParserParams m_ParserParams = null;

        [UIComponent("sound-dropdown")]
        private DropDownListSetting m_SoundDropdown = null;

        /// <summary>What this page shows; copied into the config by the delayed save.</summary>
        private string m_Sound;
        private bool m_Randomize;
        private bool m_MenusOnly;
        private int m_Volume;

        public SettingsHost()
        {
            SoundLibrary.SoundsChanged += OnSoundsChanged;
            LoadFromConfig();
        }

        public void Dispose()
        {
            SoundLibrary.SoundsChanged -= OnSoundsChanged;
        }

        private static PluginConfig Config => PluginConfig.Instance;

        ////////////////////////////////////////////////////////////////////////////

        [UIValue("sound-choices")]
        public List<object> SoundChoices { get; } = new List<object>(SoundLibrary.Instance?.DropdownChoices ?? new List<object> { SoundLibrary.OffName, SoundLibrary.BuiltInSoundName });

        [UIValue("sound")]
        public string Sound
        {
            get => m_Sound;
            set
            {
                m_Sound = value;
                NotifyInteractable();
                ScheduleSave();
            }
        }

        [UIValue("sound-interactable")]
        public bool SoundInteractable => !m_Randomize;

        /// <summary>
        /// False when this page has the mod turned off (Sound is Off and Randomize is off):
        /// everything but the Sound dropdown and Rescan is grayed out then. Randomize stays
        /// usable if it's already on, so an old config with both set can't lock the page.
        /// </summary>
        [UIValue("others-interactable")]
        public bool OthersInteractable => m_Randomize || m_Sound != SoundLibrary.OffName;

        [UIValue("randomize")]
        public bool Randomize
        {
            get => m_Randomize;
            set
            {
                m_Randomize = value;
                NotifyInteractable();
                ScheduleSave();
            }
        }

        [UIValue("play-mode-choices")]
        public List<object> PlayModeChoices { get; } = new List<object> { PlayAlways, PlayMenusOnly };

        [UIValue("play-mode")]
        public string PlayMode
        {
            get => m_MenusOnly ? PlayMenusOnly : PlayAlways;
            set { m_MenusOnly = value == PlayMenusOnly; ScheduleSave(); }
        }

        [UIValue("volume")]
        public int Volume
        {
            get => m_Volume;
            set { m_Volume = value; ScheduleSave(); }
        }

        [UIValue("status-text")]
        public string StatusText
        {
            get
            {
                var l_Library = SoundLibrary.Instance;
                if (l_Library == null)
                    return string.Empty;
                if (l_Library.IsLoading)
                    return "Loading sounds...";

                var l_Count = l_Library.UserSoundNames.Count;
                return l_Count == 0
                    ? "No sound files found in UserData/SongRequestNotifier/Sounds"
                    : $"{l_Count} sound file{(l_Count == 1 ? "" : "s")} loaded";
            }
        }

        /// <summary>
        /// How a sound shows in the dropdown: without its extension (unless two files share a
        /// name), and cut off with "..." if it's too long for the box. The saved value is
        /// always the full file name.
        /// </summary>
        [UIAction("format-sound")]
        private string FormatSound(object value)
        {
            var l_Name = value as string ?? string.Empty;
            if (l_Name == SoundLibrary.OffName || l_Name == SoundLibrary.BuiltInSoundName)
                return l_Name;

            var l_Base = System.IO.Path.GetFileNameWithoutExtension(l_Name);
            var l_BaseIsUnique = true;
            foreach (var l_Other in SoundChoices)
            {
                if (l_Other is string l_OtherName && l_OtherName != l_Name
                    && string.Equals(System.IO.Path.GetFileNameWithoutExtension(l_OtherName), l_Base, StringComparison.OrdinalIgnoreCase))
                {
                    l_BaseIsUnique = false;
                    break;
                }
            }

            var l_Shown = l_BaseIsUnique ? l_Base : l_Name;
            return l_Shown.Length <= MaxSoundNameLength
                ? l_Shown
                : l_Shown.Substring(0, MaxSoundNameLength - 2).TrimEnd() + "...";
        }

        [UIAction("format-percent")]
        private string FormatPercent(object value) => $"{Convert.ToInt32(value)}%";

        ////////////////////////////////////////////////////////////////////////////

        [UIAction("test-sound")]
        private void TestSound()
        {
            var l_Library = SoundLibrary.Instance;
            if (l_Library == null || NotifierPlayer.Instance == null)
                return;

            var l_Clip = m_Randomize ? l_Library.PickRandomClip() : l_Library.GetClip(m_Sound);
            NotifierPlayer.Instance.Play(l_Clip, m_Volume); /// nothing plays when Sound is Off
        }

        [UIAction("rescan")]
        private void Rescan()
        {
            SoundLibrary.Instance?.Rescan();
            Notify(nameof(StatusText));
        }

        ////////////////////////////////////////////////////////////////////////////

        /// <summary>Show what is saved in the config (saving any change still waiting first).</summary>
        public void Reload()
        {
            DelayedSave.Flush();

            RefreshSoundChoices();
            LoadFromConfig();

            m_ParserParams?.EmitEvent("cancel");
            NotifyInteractable();
            Notify(nameof(StatusText));
        }

        private void LoadFromConfig()
        {
            m_Sound = ValidSound(Config.SelectedSound);
            m_Randomize = Config.Randomize;
            m_MenusOnly = Config.MenusOnly;
            m_Volume = Config.Volume;
        }

        private void ScheduleSave()
        {
            /// Capture the values now; the save runs 0.5 s after the last change
            var l_Sound = m_Sound;
            var l_Randomize = m_Randomize;
            var l_MenusOnly = m_MenusOnly;
            var l_Volume = m_Volume;

            DelayedSave.Request(() =>
            {
                Config.SelectedSound = l_Sound;
                Config.Randomize = l_Randomize;
                Config.MenusOnly = l_MenusOnly;
                Config.Volume = l_Volume;
            });
        }

        private string ValidSound(string name)
            => SoundChoices.Contains(name) ? name : SoundLibrary.BuiltInSoundName;

        private void OnSoundsChanged()
        {
            RefreshSoundChoices();

            /// Keep the page's current pick if that file still exists
            var l_Valid = ValidSound(m_Sound);
            if (l_Valid != m_Sound)
            {
                m_Sound = l_Valid;
                NotifyInteractable();
                ScheduleSave();
            }

            if (m_SoundDropdown != null)
            {
                try { m_SoundDropdown.Value = m_Sound; }
                catch (Exception l_Exception) { Plugin.Log.Debug($"Sound dropdown refresh failed: {l_Exception.Message}"); }
            }

            Notify(nameof(StatusText));
        }

        private void RefreshSoundChoices()
        {
            SoundChoices.Clear();
            SoundChoices.AddRange(SoundLibrary.Instance?.DropdownChoices ?? new List<object> { SoundLibrary.OffName, SoundLibrary.BuiltInSoundName });

            if (m_SoundDropdown == null)
                return;

            try
            {
                m_SoundDropdown.Values = SoundChoices;
                m_SoundDropdown.UpdateChoices();
            }
            catch (Exception l_Exception)
            {
                Plugin.Log.Debug($"Sound dropdown refresh failed: {l_Exception.Message}");
            }
        }

        private void NotifyInteractable()
        {
            Notify(nameof(SoundInteractable));
            Notify(nameof(OthersInteractable));
        }

        private void Notify(string propertyName)
        {
            try
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
            catch (Exception l_Exception)
            {
                Plugin.Log.Debug($"Settings refresh failed for {propertyName}: {l_Exception.Message}");
            }
        }
    }
}
