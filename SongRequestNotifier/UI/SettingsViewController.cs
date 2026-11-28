using System.Reflection;
using BeatSaberMarkupLanguage;
using HMUI;

namespace SongRequestNotifier.UI
{
    /// <summary>The settings screen opened from the main menu "Mods" button.</summary>
    internal class SettingsViewController : ViewController
    {
        private SettingsHost m_Host;

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);

            if (firstActivation)
            {
                m_Host = new SettingsHost();
                var l_Content = Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), SettingsHost.ResourceName);
                BSMLParser.Instance.Parse(l_Content, gameObject, m_Host);
            }

            /// Always start from what is saved
            m_Host.Reload();
        }

        protected override void OnDestroy()
        {
            m_Host?.Dispose();
            m_Host = null;
            base.OnDestroy();
        }
    }
}
