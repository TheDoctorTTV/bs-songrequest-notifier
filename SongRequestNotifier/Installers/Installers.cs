using SongRequestNotifier.Services;
using SongRequestNotifier.UI;
using Zenject;

namespace SongRequestNotifier.Installers
{
    internal class MenuInstaller : Installer
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesTo<MenuUIManager>().AsSingle();
        }
    }

    internal class GameplayInstaller : Installer
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesTo<GameplayTracker>().AsSingle();
        }
    }
}
