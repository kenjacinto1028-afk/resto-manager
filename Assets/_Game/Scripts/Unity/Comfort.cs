using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>Comfort settings: text size and picture quality. Saved in PlayerPrefs, for every save slot.</summary>
    public static class Comfort
    {
        public static readonly string[] TextNames = { "Normal", "Large", "Extra large" };
        private static readonly float[] TextScales = { 1f, 1.12f, 1.25f };
        public static readonly string[] PictureNames = { "Low", "Medium", "High" };

        private const string TextKey = "text_size", PictureKey = "picture_quality";

        public static int TextSize
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(TextKey, 0), 0, TextScales.Length - 1); }
            set { PlayerPrefs.SetInt(TextKey, value); }
        }

        /// <summary>How much bigger the whole window design is drawn (text, buttons and icons together).</summary>
        public static float TextScale { get { return TextScales[TextSize]; } }

        public static int Picture
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(PictureKey, 2), 0, 2); }
            set { PlayerPrefs.SetInt(PictureKey, value); ApplyPicture(); }
        }

        /// <summary>Edge smoothing, shadows and the glow round the lamps. High is the look the game was made with.</summary>
        public static void ApplyPicture()
        {
            int p = Picture;
            QualitySettings.antiAliasing = p == 0 ? 0 : p == 1 ? 2 : 4;
            QualitySettings.shadows = p == 0 ? ShadowQuality.Disable : ShadowQuality.All;
            QualitySettings.shadowResolution = p == 2 ? ShadowResolution.VeryHigh : ShadowResolution.Medium;
            QualitySettings.shadowCascades = p == 2 ? 4 : 2;
        }
    }
}
