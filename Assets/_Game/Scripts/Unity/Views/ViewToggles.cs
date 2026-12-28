using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 4.7c: the two view switches, roofs (X) and walls (V), one setting for the whole world so you can see inside buildings.
    /// Looks only: nothing goes in the game save. Remembered on this computer in PlayerPrefs, like the sound volumes. The views poll it.
    /// </summary>
    public static class ViewToggles
    {
        private static bool _loaded, _roof, _walls;

        public static bool RoofOn { get { Load(); return _roof; } }
        public static bool WallsOn { get { Load(); return _walls; } }

        public static void ToggleRoof()
        {
            Load();
            _roof = !_roof;
            PlayerPrefs.SetInt("view_roof", _roof ? 1 : 0);
        }

        public static void ToggleWalls()
        {
            Load();
            _walls = !_walls;
            PlayerPrefs.SetInt("view_walls", _walls ? 1 : 0);
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _roof = PlayerPrefs.GetInt("view_roof", 1) != 0;
            _walls = PlayerPrefs.GetInt("view_walls", 1) != 0;
        }
    }
}
