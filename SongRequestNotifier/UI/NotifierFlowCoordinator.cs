using BeatSaberMarkupLanguage;
using HMUI;

namespace SongRequestNotifier.UI
{
    internal class NotifierFlowCoordinator : FlowCoordinator
    {
        private SettingsViewController m_SettingsView;
        private FlowCoordinator m_Parent;

        public void SetParent(FlowCoordinator parent)
            => m_Parent = parent;

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
            {
                SetTitle("Song Request Notifier", ViewController.AnimationType.In);
                showBackButton = true;
            }

            if (addedToHierarchy)
            {
                if (m_SettingsView == null)
                    m_SettingsView = BeatSaberUI.CreateViewController<SettingsViewController>();

                ProvideInitialViewControllers(m_SettingsView, null, null, null, null);
            }
        }

        protected override void BackButtonWasPressed(ViewController topViewController)
        {
            m_Parent?.DismissFlowCoordinator(this, ViewController.AnimationDirection.Horizontal, null, false);
        }
    }
}
