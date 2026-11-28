using System.Reflection;
using HarmonyLib;
using IPA;
using IPA.Config.Stores;
using SiraUtil.Zenject;
using SongRequestNotifier.Configuration;
using SongRequestNotifier.Installers;
using SongRequestNotifier.Services;
using UnityEngine;
using IPALogger = IPA.Logging.Logger;
using IPAConfig = IPA.Config.Config;

namespace SongRequestNotifier
{
    [Plugin(RuntimeOptions.SingleStartInit), NoEnableDisable]
    public class Plugin
    {
        public const string HarmonyId = "com.thedoctorttv.songrequestnotifier";

        internal static IPALogger Log { get; private set; }

        private Harmony m_Harmony;
        private GameObject m_ServicesObject;

        [Init]
        public Plugin(IPALogger logger, [IPAConfig.Name("SongRequestNotifier")] IPAConfig config, Zenjector zenjector)
        {
            Log = logger;
            PluginConfig.Instance = config.Generated<PluginConfig>();

            zenjector.UseLogger(logger);
            zenjector.Install<MenuInstaller>(Location.Menu);
            zenjector.Install<GameplayInstaller>(Location.Player | Location.Tutorial);
        }

        [OnStart]
        public void OnStart()
        {
            m_Harmony = new Harmony(HarmonyId);
            m_Harmony.PatchAll(Assembly.GetExecutingAssembly());

            m_ServicesObject = new GameObject("SongRequestNotifier");
            Object.DontDestroyOnLoad(m_ServicesObject);
            m_ServicesObject.AddComponent<SoundLibrary>();
            m_ServicesObject.AddComponent<NotifierPlayer>();
        }

        [OnExit]
        public void OnExit()
        {
            DelayedSave.Flush();
            m_Harmony?.UnpatchSelf();
            if (m_ServicesObject != null)
                Object.Destroy(m_ServicesObject);
        }
    }
}
