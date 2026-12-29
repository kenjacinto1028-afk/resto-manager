using System;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Start the app with -mute and it stays silent, for test runs. The sound settings in the game are not touched.
    /// </summary>
    public static class MuteSwitch
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mute") >= 0) AudioListener.volume = 0f;
        }
    }
}
