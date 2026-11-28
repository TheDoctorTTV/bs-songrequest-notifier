using System;
using System.Reflection;
using BeatSaberPlus_ChatRequest;
using BeatSaberPlus_ChatRequest.Models;
using HarmonyLib;
using SongRequestNotifier.Services;

namespace SongRequestNotifier.Patches
{
    /// <summary>
    /// Every way a song gets into the BeatSaberPlus queue (viewer !bsr, moderator adds,
    /// adds from the in-game manager) ends in the private ChatRequest.AddToQueueFinal, which
    /// reports the outcome through its callback. We wrap that callback and raise our own
    /// event when the result is OK, meaning the song really was added.
    /// </summary>
    [HarmonyPatch]
    internal static class AddToQueueFinalPatch
    {
        private const string TargetName = "AddToQueueFinal";

        private static MethodBase TargetMethod()
            => AccessTools.Method(typeof(ChatRequest), TargetName);

        private static bool Prepare()
        {
            var l_Method = TargetMethod();
            if (l_Method == null)
            {
                Plugin.Log.Warn($"Could not find BeatSaberPlus ChatRequest.{TargetName}. "
                    + "Your BeatSaberPlus version is not supported; song request sounds are disabled.");
                return false;
            }

            if (Array.FindIndex(l_Method.GetParameters(), x => x.Name == "callback" && x.ParameterType == typeof(Action<AddToQueueResult>)) < 0)
            {
                Plugin.Log.Warn($"BeatSaberPlus ChatRequest.{TargetName} has an unexpected signature; song request sounds are disabled.");
                return false;
            }

            return true;
        }

        private static void Prefix(ref Action<AddToQueueResult> callback)
        {
            var l_Original = callback;
            callback = (p_Result) =>
            {
                try
                {
                    l_Original?.Invoke(p_Result);
                }
                finally
                {
                    if (p_Result != null && p_Result.Result == EAddToQueueResult.OK)
                        RequestEvents.NotifySongAdded();
                }
            };
        }
    }
}
