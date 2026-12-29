using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The seasons you can see, without rebuilding anything: all materials are shared, so a season only swaps the palette picture of the
    /// plants and the lawn picture, and snow is one global number with the shader Resources/Shaders/CafeSnow. Materials that can change are
    /// told to <see cref="Track"/> when they are made. Missing pictures or a missing shader leave things as they are.
    /// </summary>
    public static class SeasonLook
    {
        /// <summary>Packs of our own models: plants, other things out in the street, the stand's awning paint and what else gets only patches of snow. Everything else is "Own".</summary>
        public const string Nature = "OwnNature", Street = "OwnStreet", Awning = "OwnAwning";
        private const string Lawn = "Lawn", Paving = "Paving", PlainPalette = "Art/Own/palette", PlainLawn = "grass";

        private sealed class Tracked { public Material Mat; public float Cover; public bool Leaves, Grass; }

        private static readonly List<Tracked> All = new List<Tracked>();
        private static readonly Dictionary<string, Material> Grounds = new Dictionary<string, Material>();
        private static Season _look = Season.Summer;
        private static float _snow;
        private static bool _set, _searched;
        private static Shader _shader;

        /// <summary>How much snow lies in town now, 0 to 1.</summary>
        public static float Snow { get { return _snow; } }

        /// <summary>The pack (and so the shared material) of one of our own models, "Own/...".</summary>
        public static string PackFor(string model)
        {
            if (model.StartsWith("Own/Building/")) return model.Contains("/stand_awning_") ? Street : "Own";
            if (!model.StartsWith("Own/Street/")) return "Own";
            string n = model.Substring("Own/Street/".Length);
            if (n.StartsWith("tree_") || n.StartsWith("bush_") || n.StartsWith("pine") || n.StartsWith("hedge_box") || n.StartsWith("flower_bed_") || n.StartsWith("plot_")) return Nature;
            // no snow: stalls, your truck and Tina's, boards and signs, walls of the rivals' shops, lamp glass, snowmen (white already)
            bool bare = n.StartsWith("stall_") || n == "market_stall" || n.StartsWith("my_truck") || n == "tina_truck" || n == "menu_board" || n == "combo_board" || n == "specials_board"
                || n == "closed_sign" || n == "litter_bin" || n == "lamp_glass" || n.StartsWith("snowman_") || n.StartsWith("shop_") && n.EndsWith("_walls");
            if (n == "holi_tree" || n == "holi_kumquat" || n == "holi_lamp_winter") return Awning;   // only patches: they must stay green
            return bare ? "Own" : Street;
        }

        private static float CoverOf(string pack)
        {
            switch (pack)
            {
                case Nature: case Street: case "CityNight": case Lawn: return 1f;
                case Awning: return 0.45f;
                case Paving: return 0.3f;
                default: return 0f;
            }
        }

        /// <summary>A new shared material: if it changes with the seasons, it gets today's look and is remembered.</summary>
        public static void Track(Material m, string pack)
        {
            float cover = CoverOf(pack);
            if (cover <= 0f) return;
            Tracked t = new Tracked { Mat = m, Cover = cover, Leaves = pack == Nature };
            All.Add(t);
            Apply(t);
        }

        /// <summary>The material of a lawn or pavement box of the street. Its own copy, so the Brand stage and the truck's ground stay as they are.</summary>
        public static Material Ground(string texture, Color colour, bool lawn)
        {
            string key = texture + "|" + ColorUtility.ToHtmlStringRGB(colour) + (lawn ? "|lawn" : "|paving");
            Material m;
            if (Grounds.TryGetValue(key, out m) && m != null) return m;
            m = new Material(ArtLibrary.TextureMaterial(texture, colour));
            Grounds[key] = m;
            Tracked t = new Tracked { Mat = m, Cover = CoverOf(lawn ? Lawn : Paving), Grass = lawn && texture == PlainLawn };
            All.Add(t);
            Apply(t);
            return m;
        }

        /// <summary>Today's season, climate and snow. Cheap when nothing changed.</summary>
        public static void Set(Simulation sim)
        {
            Season season = sim.Season;
            bool warm = sim.CityHere == World.PortSol || sim.CityHere == World.Bellacosta;
            float snow = 0f;
            if (season == Season.Winter && !warm) snow = 1f;
            else if (sim.Snowing) snow = Mathf.Clamp01((float)(sim.Clock.Minute % 1440.0 / 60.0 - 7.0) / 5f);   // it builds up from 7 to 12
            snow = Mathf.Round(snow * 50f) / 50f;
            Season look = season == Season.Winter && warm && !sim.Snowing ? Season.Summer : season;   // a mild winter stays green
            if (_set && look == _look && snow == _snow) return;
            _set = true;
            _look = look;
            _snow = snow;
            Shader.SetGlobalFloat("_CafeSnow", snow);
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (All[i].Mat == null) All.RemoveAt(i);
                else Apply(All[i]);
            }
        }

        private static void Apply(Tracked t)
        {
            Material m = t.Mat;
            if (t.Leaves)
            {
                Texture2D palette = Resources.Load<Texture2D>(PlainPalette + "_" + Calendar.Name(_look).ToLowerInvariant());
                if (palette == null) palette = Resources.Load<Texture2D>(PlainPalette);
                if (palette != null) m.mainTexture = palette;
            }
            if (t.Grass)
            {
                Texture2D grass = _look == Season.Spring || _look == Season.Autumn ? Resources.Load<Texture2D>("Art/Own/Textures/grass_" + Calendar.Name(_look).ToLowerInvariant()) : null;
                if (grass == null) grass = Resources.Load<Texture2D>("Art/Own/Textures/" + PlainLawn);
                else { grass.wrapMode = TextureWrapMode.Repeat; grass.anisoLevel = 4; }
                if (grass != null) m.mainTexture = grass;
            }
            Shader snowy = _snow > 0f ? SnowShader() : null;
            Shader want = snowy != null ? snowy : PlaceholderFactory.FindShader();
            if (m.shader != want) m.shader = want;
            if (snowy != null) m.SetFloat("_SnowCover", t.Cover);
        }

        private static Shader SnowShader()
        {
            if (!_searched)
            {
                _searched = true;
                _shader = Resources.Load<Shader>("Shaders/CafeSnow");
                if (_shader != null && !_shader.isSupported) _shader = null;
            }
            return _shader;
        }
    }
}
