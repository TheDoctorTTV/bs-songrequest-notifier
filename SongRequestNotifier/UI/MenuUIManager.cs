using System;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.MenuButtons;
using HMUI;
using Zenject;

namespace SongRequestNotifier.UI
{
    /// <summary>
    /// Puts the settings in two places: the main menu "Mods" list (its own screen) and the
    /// "Mods" tab next to the song list. Each page has a Save button and reloads from the
    /// config whenever it opens.
    /// </summary>
    internal class MenuUIManager : IInitializable, IDisposable
    {
        private const string DisplayName = "Song Request Notifier";

        private readonly MainFlowCoordinator m_MainFlowCoordinator;
        private readonly MenuButtons m_MenuButtons;
        private readonly GameplaySetup m_GameplaySetup;
        private readonly GameplaySetupViewController m_GameplaySetupViewController;

        private MenuButton m_MenuButton;
        private SettingsHost m_TabHost;
        private NotifierFlowCoordinator m_FlowCoordinator;

        public MenuUIManager(MainFlowCoordinator mainFlowCoordinator, MenuButtons menuButtons, GameplaySetup gameplaySetup, GameplaySetupViewController gameplaySetupViewController)
        {
            m_MainFlowCoordinator = mainFlowCoordinator;
            m_MenuButtons = menuButtons;
            m_GameplaySetup = gameplaySetup;
            m_GameplaySetupViewController = gameplaySetupViewController;
        }

        public void Initialize()
        {
            m_MenuButton = new MenuButton(DisplayName, "Song request sound settings", OpenSettings, true);
            m_MenuButtons.RegisterButton(m_MenuButton);

            m_TabHost = new SettingsHost();
            m_GameplaySetup.AddTab(DisplayName, SettingsHost.ResourceName, m_TabHost);

            /// The song list panel opens: reload the tab from the saved config
            m_GameplaySetupViewController.didActivateEvent += OnGameplaySetupActivated;
        }

        public void Dispose()
        {
            if (m_GameplaySetupViewController != null)
                m_GameplaySetupViewController.didActivateEvent -= OnGameplaySetupActivated;

            /// BSML's own services may already be torn down when the menu reloads
            Try(() => { if (m_MenuButton != null) m_MenuButtons.UnregisterButton(m_MenuButton); });
            Try(() => m_GameplaySetup.RemoveTab(DisplayName));

            m_TabHost?.Dispose();
        }

        private void OnGameplaySetupActivated(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            Try(() => m_TabHost?.Reload());
        }

        private void OpenSettings()
        {
            if (m_FlowCoordinator == null)
                m_FlowCoordinator = BeatSaberUI.CreateFlowCoordinator<NotifierFlowCoordinator>();

            m_FlowCoordinator.SetParent(m_MainFlowCoordinator);
            m_MainFlowCoordinator.PresentFlowCoordinator(m_FlowCoordinator, null, ViewController.AnimationDirection.Horizontal, false, false);
        }

        private static void Try(Action action)
        {
            try { action(); }
            catch (Exception l_Exception) { Plugin.Log.Debug($"Menu UI: {l_Exception.Message}"); }
        }
    }
}
