using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Drives the sun from the game clock: warm low sun in the morning and evening, white at midday, cool blue
    /// moonlight at night. The ambient light and the camera background follow, rain makes everything dimmer
    /// and greyer, and at night the street lamps get a warm point light each.
    /// Sunrise is about 06:00, sunset about 19:30.
    /// </summary>
    public sealed class DayNightLight : MonoBehaviour
    {
        private const float Sunrise = 6.0f;
        private const float Sunset = 19.5f;

        private GameRunner _runner;
        private Light _sun;
        private Camera _cam;
        private readonly List<Light> _lamps = new List<Light>();

        private static readonly Color SunLow = new Color(1.0f, 0.70f, 0.45f);
        private static readonly Color SunNoon = new Color(1.0f, 0.96f, 0.88f);
        private static readonly Color Moon = new Color(0.50f, 0.60f, 0.90f);
        private static readonly Color SkyDay = new Color(0.620f, 0.804f, 0.914f);     // #9ECDE9
        private static readonly Color SkyNight = new Color(0.114f, 0.141f, 0.251f);   // #1D2440
        private static readonly Color AmbientDay = new Color(0.55f, 0.58f, 0.66f);
        private static readonly Color AmbientNight = new Color(0.17f, 0.20f, 0.32f);
        private static readonly Color RainGrey = new Color(0.68f, 0.71f, 0.75f);
        private static readonly Color LampColour = new Color(1.0f, 0.847f, 0.627f);  // #FFD8A0

        /// <summary>Sets up the lights. lampHeads = where the street lamp lights go (may be empty).</summary>
        public void Bind(GameRunner runner, Light sun, Camera cam, IReadOnlyList<Vector3> lampHeads)
        {
            _runner = runner;
            _sun = sun;
            _cam = cam;
            QualitySettings.shadowDistance = 60f;
            if (lampHeads != null)
            {
                for (int i = 0; i < lampHeads.Count; i++)
                {
                    GameObject go = new GameObject("Lamp light " + i);
                    go.transform.SetParent(transform, false);
                    go.transform.position = lampHeads[i];
                    Light l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = LampColour;
                    l.range = 7f;
                    l.intensity = 1.4f;
                    l.shadows = LightShadows.None;
                    l.enabled = false;
                    _lamps.Add(l);
                }
            }
        }

        /// <summary>0 outside the window, 1 inside, with a soft edge of the given width (in hours).</summary>
        private static float Window(float h, float from, float to, float soft)
        {
            float up = Mathf.Clamp01((h - from) / soft);
            float down = Mathf.Clamp01((to - h) / soft);
            return Mathf.Min(up, down);
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null || _sun == null) return;
            Simulation sim = _runner.Sim;
            float h = (float)((sim.Clock.Minute % 1440.0) / 60.0);
            float rain = (float)sim.Weather.Intensity;

            // how much "day" there is (soft edges around sunrise and sunset)
            float day = Window(h, Sunrise - 0.5f, Sunset + 0.5f, 1.0f);
            day = Mathf.SmoothStep(0f, 1f, day);

            // sun path: rises in the east, high at midday, sets in the west
            float t = Mathf.Clamp01((h - Sunrise) / (Sunset - Sunrise));
            float high = Mathf.Sin(t * Mathf.PI);                       // 0 at the horizon, 1 at midday
            Quaternion sunRot = Quaternion.Euler(10f + 50f * high, Mathf.Lerp(-100f, -260f, t), 0f);
            Quaternion moonRot = Quaternion.Euler(45f, -140f, 0f);
            _sun.transform.rotation = Quaternion.Slerp(moonRot, sunRot, day);

            // colour: warm when low, white when high; cool blue at night
            Color sunColour = Color.Lerp(SunLow, SunNoon, Mathf.Clamp01(high * 2.2f));
            float sunPower = Mathf.Lerp(0.55f, 1.15f, Mathf.Clamp01(high * 2f));
            Color col = Color.Lerp(Moon, sunColour, day);
            float power = Mathf.Lerp(0.25f, sunPower, day);

            Color ambient = Color.Lerp(AmbientNight, AmbientDay, day);
            Color sky = Color.Lerp(SkyNight, SkyDay, day);

            // rain: dimmer (x0.6 at full rain) and greyer
            power *= 1f - 0.4f * rain;
            col = Color.Lerp(col, RainGrey * Mathf.Max(0.3f, power), 0.6f * rain);
            ambient = Color.Lerp(ambient, RainGrey * 0.7f, 0.4f * rain);
            sky = Color.Lerp(sky, RainGrey * Mathf.Lerp(0.35f, 1f, day), 0.5f * rain);

            _sun.color = col;
            _sun.intensity = power;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            if (_cam != null) _cam.backgroundColor = sky;

            // street lamps: on from 19:00 to 06:30 (they take 15 minutes to fade in or out)
            float lampAmount = h < 12f ? Mathf.Clamp01((6.5f - h) / 0.25f) : Mathf.Clamp01((h - 19.0f) / 0.25f);
            for (int i = 0; i < _lamps.Count; i++)
            {
                bool on = lampAmount > 0.01f;
                if (_lamps[i].enabled != on) _lamps[i].enabled = on;
                if (on) _lamps[i].intensity = 1.4f * lampAmount;
            }
        }
    }
}
