using System.Runtime.CompilerServices;
using IPA.Config.Stores;

[assembly: InternalsVisibleTo(GeneratedStore.AssemblyVisibilityTarget)]

namespace SongRequestNotifier.Configuration
{
    /// <summary>
    /// Saved to UserData/SongRequestNotifier.json by BSIPA.
    /// </summary>
    internal class PluginConfig
    {
        public static PluginConfig Instance { get; set; }

        /// <summary>
        /// File name in the Sounds folder, <see cref="Services.SoundLibrary.BuiltInSoundName"/>,
        /// or <see cref="Services.SoundLibrary.OffName"/> to turn the mod off.
        /// </summary>
        public virtual string SelectedSound { get; set; } = Services.SoundLibrary.BuiltInSoundName;

        /// <summary>Play a random file from the Sounds folder instead of <see cref="SelectedSound"/>.</summary>
        public virtual bool Randomize { get; set; } = false;

        /// <summary>When true, requests during a map are held and played back in the menu.</summary>
        public virtual bool MenusOnly { get; set; } = false;

        /// <summary>0 - 100.</summary>
        public virtual int Volume { get; set; } = 80;

        /// <summary>Call after changing values to save them; BSIPA fills this in.</summary>
        public virtual void Changed() { }
    }
}
