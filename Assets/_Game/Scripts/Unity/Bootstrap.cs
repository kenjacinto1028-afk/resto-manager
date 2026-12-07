using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Makes "press Play" work from a completely empty scene. When the game starts it looks for a
    /// GameRunner; if there is none it builds everything in code: the GameRoot object (runner, HUD),
    /// the street, the stand with its table and seats, a sun, and the isometric camera. All the boxes
    /// and capsules come from <see cref="PlaceholderFactory"/>. If you later build a real scene that
    /// already contains a GameRunner, this script does nothing.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Object.FindFirstObjectByType<GameRunner>() != null) return;

            GameObject root = new GameObject("GameRoot");
            GameRunner runner = root.AddComponent<GameRunner>();

            GameObject world = new GameObject("World");
            world.transform.SetParent(root.transform, false);

            StreetView street = world.AddComponent<StreetView>();
            street.Build();

            GameObject standGo = new GameObject("Stand");
            standGo.transform.SetParent(world.transform, false);
            StandView stand = standGo.AddComponent<StandView>();
            stand.Bind(runner);
            stand.Build();

            GameObject guestsGo = new GameObject("Guests");
            guestsGo.transform.SetParent(world.transform, false);
            GuestView guests = guestsGo.AddComponent<GuestView>();
            guests.Bind(runner);

            DebugHud hud = root.AddComponent<DebugHud>();
            hud.Bind(runner, stand);

            EnsureLight();
            EnsureCamera();
        }

        private static void EnsureLight()
        {
            if (Object.FindFirstObjectByType<Light>() == null)
            {
                GameObject sun = new GameObject("Sun");
                Light l = sun.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.66f);
        }

        private static void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.80f, 0.93f);
            cam.orthographic = true;
            if (cam.GetComponent<IsoCameraRig>() == null) cam.gameObject.AddComponent<IsoCameraRig>();
        }
    }
}
