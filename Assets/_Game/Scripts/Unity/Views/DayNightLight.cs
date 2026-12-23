using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Drives the light from the game clock: pink sunrise, golden morning, clear midday, honey afternoon, orange sunset, blue evening
    /// and moonlit night (the table <see cref="Day"/>). The soft light in the shade and the sky colour follow, rain makes everything dimmer
    /// and greyer, and after dark the street lamps and the stalls get a warm light. Fog and shadow distance belong to the camera.
    /// </summary>
    public sealed class DayNightLight : MonoBehaviour
    {
        /// <summary>0 by day, 1 while the lamps are on.</summary>
        public static float NightAmount { get; private set; }

        private GameRunner _runner;
        private Light _sun;
        private Camera _cam;
        private PictureLook _look;
        private readonly List<Light> _lamps = new List<Light>();
        private Light _stall, _marco;   // the warm lamps under the cloth roofs

        /// <summary>The light at one moment of the day. Between two moments everything glides.</summary>
        private struct Moment
        {
            public float Hour, Power, Shadow;          // Power: sun or moon. Shadow: how dark its shadows are
            public Color Sun, Above, Side, Below, Sky; // Above, Side, Below: the soft light that reaches the shade from there
            public Moment(float hour, int sun, float power, float shadow, int above, int side, int below, int sky)
            {
                Hour = hour; Power = power; Shadow = shadow; Sun = CharacterLook.Hex(sun);
                Above = CharacterLook.Hex(above); Side = CharacterLook.Hex(side); Below = CharacterLook.Hex(below); Sky = CharacterLook.Hex(sky);
            }
        }

        // The approved look (step 6.4), with a mood for every part of the day. Sun + shade together never pass 1, so light ground keeps its colour.
        // At 05:30 and 19:45 the light and its shadows are out: there the sun and the moon change places without a jump.
        private const float SunUp = 5.5f, SunDown = 19.75f;
        private static readonly Moment[] Day =
        {
            //          hour      sun      power  shadow  above     side      below     sky
            new Moment( 0.0f, 0x98A4F4, 0.56f, 0.55f, 0x6A66A0, 0x605A8C, 0x443A58, 0x1A2140),   // night
            new Moment( 4.5f, 0x98A4F4, 0.54f, 0.55f, 0x6A66A0, 0x605A8C, 0x443A58, 0x1D2446),
            new Moment( 5.5f, 0xC0A0D8, 0.00f, 0.00f, 0x8A82B0, 0x847296, 0x584A60, 0x6A5C8A),   // first light
            new Moment( 6.5f, 0xFFB488, 0.92f, 0.52f, 0x9A92B4, 0x988294, 0x6E5C64, 0xF2B8A0),   // sunrise, pink
            new Moment( 8.0f, 0xFFCF98, 0.96f, 0.64f, 0x9A9EBA, 0x928C94, 0x746860, 0xC4D6E2),   // golden morning
            new Moment(10.0f, 0xFFEBC6, 0.90f, 0.72f, 0x9CA8BE, 0x8E8E96, 0x766E62, 0xA2D0EA),
            new Moment(12.5f, 0xFFF6E0, 0.92f, 0.74f, 0x9EAABF, 0x909298, 0x787062, 0x96CDEE),   // clear midday
            new Moment(15.5f, 0xFFE8BE, 0.91f, 0.72f, 0x9CA4BC, 0x908C92, 0x786C5E, 0xA0CEE8),
            new Moment(17.5f, 0xFFC884, 1.00f, 0.62f, 0x9C98B4, 0x9A8890, 0x786258, 0xE8CFA8),   // late sun, honey
            new Moment(18.8f, 0xFFA468, 1.02f, 0.55f, 0x968CB2, 0x9C7E90, 0x705860, 0xF6A67E),   // sunset, orange and rose
            new Moment(19.75f, 0xE08098, 0.00f, 0.00f, 0x9488B8, 0x907698, 0x604E66, 0x9A6E92),   // the sun is gone
            new Moment(21.0f, 0x98A4F4, 0.54f, 0.55f, 0x726CA8, 0x665E94, 0x483E5C, 0x2A2C56),   // blue evening
            new Moment(24.0f, 0x98A4F4, 0.56f, 0.55f, 0x6A66A0, 0x605A8C, 0x443A58, 0x1A2140),
        };
        private static readonly Color RainGrey = new Color(0.68f, 0.71f, 0.75f);
        private static readonly Color LampColour = new Color(1.0f, 0.80f, 0.54f);
        private const float LampRange = 9.5f, LampPower = 1.9f, StallPower = 1.35f;

        /// <summary>Sets up the lights. lampHeads = where the street lamp lights go (may be empty).</summary>
        public void Bind(GameRunner runner, Light sun, Camera cam, IReadOnlyList<Vector3> lampHeads)
        {
            _runner = runner;
            _sun = sun;
            _cam = cam;
            QualitySettings.shadowDistance = 75f;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;
            RenderSettings.reflectionIntensity = 0f;   // Unity's own blue sky was mirrored in everything and made the colours pale
            if (cam != null) { _look = cam.GetComponent<PictureLook>(); if (_look == null) _look = cam.gameObject.AddComponent<PictureLook>(); }
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 10);   // the lamps at night
            if (_sun != null) { _sun.shadows = LightShadows.Soft; _sun.shadowBias = 0.04f; _sun.shadowNormalBias = 0.3f; }
            _stall = StallLamp("Stall light", new Vector3(0f, 1.95f, 1.2f));
            _marco = StallLamp("Marco light", new Vector3((float)Balance.Layout.RivalX, 1.95f, 17.8f));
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
                    l.range = LampRange;
                    l.intensity = LampPower;
                    l.shadows = LightShadows.None;
                    l.enabled = false;
                    _lamps.Add(l);
                }
            }
        }

        private Light StallLamp(string name, Vector3 at)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = LampColour;
            l.range = 5.5f;
            l.shadows = LightShadows.None;
            l.enabled = false;
            return l;
        }

        private static void Shine(Light l, float power)
        {
            bool on = power > 0.01f;
            if (l.enabled != on) l.enabled = on;
            if (on) l.intensity = power;
        }

        /// <summary>The light at this hour (0 to 24), between the two nearest moments.</summary>
        private static Moment At(float h)
        {
            int i = 0;
            while (i < Day.Length - 2 && h >= Day[i + 1].Hour) i++;
            Moment a = Day[i], b = Day[i + 1];
            float t = Mathf.Clamp01((h - a.Hour) / (b.Hour - a.Hour));
            Moment m = a;
            m.Power = Mathf.Lerp(a.Power, b.Power, t);
            m.Shadow = Mathf.Lerp(a.Shadow, b.Shadow, t);
            m.Sun = Color.Lerp(a.Sun, b.Sun, t);
            m.Above = Color.Lerp(a.Above, b.Above, t);
            m.Side = Color.Lerp(a.Side, b.Side, t);
            m.Below = Color.Lerp(a.Below, b.Below, t);
            m.Sky = Color.Lerp(a.Sky, b.Sky, t);
            return m;
        }

        /// <summary>The older colour setting (Gamma) adds light up more steeply. This gives the light that looks the same there: exact for ground in full sun.</summary>
        private static float Steep(float sun, float shade)
        {
            return Mathf.Max(0f, Mathf.Pow(Mathf.Pow(shade, 2.2f) + Mathf.Pow(sun, 2.2f), 1f / 2.2f) - shade);
        }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null || _sun == null) return;
            Simulation sim = _runner.Sim;
            float h = (float)((sim.Clock.Minute % 1440.0) / 60.0);
            float rain = (float)sim.Weather.Intensity;
            Moment m = At(h);
            bool sunUp = h >= SunUp && h < SunDown;

            // sun path: rises in the east, high at midday, sets in the west. The moon stands still.
            float t = Mathf.Clamp01((h - SunUp) / (SunDown - SunUp));
            _sun.transform.rotation = sunUp ? Quaternion.Euler(12f + 46f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(-100f, -260f, t), 0f) : Quaternion.Euler(48f, -140f, 0f);

            // rain: dimmer, greyer, softer shadows
            float bright = Mathf.Clamp01(m.Above.g * 1.6f);
            Color wet = RainGrey * bright;
            Color ambient = Color.Lerp(m.Above, wet, 0.4f * rain), side = Color.Lerp(m.Side, wet * 0.9f, 0.4f * rain);
            Color col = Color.Lerp(m.Sun, RainGrey, 0.6f * rain) * (m.Power * (1f - 0.35f * rain));
            if (QualitySettings.activeColorSpace == ColorSpace.Gamma) col = new Color(Steep(col.r, ambient.r), Steep(col.g, ambient.g), Steep(col.b, ambient.b));

            col.a = 1f;
            _sun.color = col;
            _sun.intensity = 1f;
            _sun.shadowStrength = m.Shadow * (1f - 0.45f * rain);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = side;
            RenderSettings.ambientGroundColor = m.Below;
            if (_cam != null) _cam.backgroundColor = Color.Lerp(m.Sky, RainGrey * bright, 0.5f * rain);

            // street lamps: on from 18:45 to 06:15, fading over half an hour
            float lampAmount = h < 12f ? Mathf.Clamp01((6.25f - h) / 0.5f) : Mathf.Clamp01((h - 18.75f) / 0.5f);
            for (int i = 0; i < _lamps.Count; i++) Shine(_lamps[i], LampPower * lampAmount);
            Shine(_stall, sim.AtRestaurant ? 0f : StallPower * lampAmount);
            Shine(_marco, sim.MarcoHere ? StallPower * lampAmount : 0f);
            // our own lamps and fires, and the windows of the houses (they go dark again after midnight, a few hours before the lamps)
            float windows = lampAmount * (h < 12f ? 0f : 1f);
            ArtLibrary.SetNight(0.25f + 0.65f * lampAmount, windows);
            NightAmount = lampAmount;
            if (_look != null) _look.Set(lampAmount, sunUp ? Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(h - 6.8f), Mathf.Abs(h - 18.2f)) / 1.3f) * (1f - rain) : 0f);
        }
    }
}
