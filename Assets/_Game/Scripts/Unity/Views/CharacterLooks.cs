using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// What one person looks like: which of our own character models to use (Art/People/...) and the colour of
    /// each part. The models were made in Blender for this game on the KayKit skeleton, so every KayKit animation
    /// (walk, sit, cook...) plays on them. Each model has coloured parts named Skin, Hair, Top, Bottom, Shoes,
    /// Hat, Apron and Accent (tie or scarf); Eyes and Cheek always get the same dark and pink (set in CharacterRig).
    /// </summary>
    public sealed class CharacterLook
    {
        public string Model = "Guest_Short";
        public Color Skin = Hex(0xF2C9A0);
        public Color Hair = Hex(0x4A3326);
        public Color Top = Hex(0x8FB8F0);
        public Color Bottom = Hex(0x3F5A8A);
        public Color Shoes = Hex(0xF5F2EB);
        public Color Hat = Hex(0xD9544F);
        public Color Apron = Hex(0x8FB7D9);
        public Color Accent = Hex(0xE07A5F);
        /// <summary>Step 6.10: the brand whose logo is worn on the chest, or null.</summary>
        public BrandState Badge;

        public CharacterLook Copy() { return (CharacterLook)MemberwiseClone(); }

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        /// <summary>The colour for a part, by the part's material name. False for parts that keep their own colour.</summary>
        public bool TryColorFor(string part, out Color c)
        {
            switch (part)
            {
                case "Skin": c = Skin; return true;
                case "Hair": c = Hair; return true;
                case "Top": c = Top; return true;
                case "Bottom": c = Bottom; return true;
                case "Shoes": c = Shoes; return true;
                case "Hat": c = Hat; return true;
                case "Apron": c = Apron; return true;
                case "Accent": c = Accent; return true;
                default: c = Color.white; return false;
            }
        }

        // ------------------------------------------------------------------ palettes

        private static readonly Color[] SkinTones = { Hex(0xF2C9A0), Hex(0xE8B48E), Hex(0xD9A27A), Hex(0xA86F4C), Hex(0x6E4630) };
        private static readonly Color[] HairColours = { Hex(0x2A2220), Hex(0x4A3326), Hex(0x7A4A2B), Hex(0xC98A4B), Hex(0xD9773F), Hex(0x1E1A1A), Hex(0xBDB6AE) };
        private static readonly Color[] Bottoms = { Hex(0x3F5A8A), Hex(0x33363D), Hex(0x6B6F78), Hex(0xC9B18A), Hex(0x8A5A44), Hex(0x5A4E6E) };
        private static readonly Color[] ShoeColours = { Hex(0xF5F2EB), Hex(0x3A3A3A), Hex(0x5A4636), Hex(0x2A2A2E) };
        private static readonly Color[] HatColours = { Hex(0xD9544F), Hex(0xF0C24A), Hex(0x6BA370), Hex(0x2E70B5), Hex(0xE8A0C8), Hex(0x3F7A6A) };

        /// <summary>Models for ordinary passers-by (the colours are picked per guest).</summary>
        public static readonly string[] GuestModels =
        {
            "Guest_Short", "Guest_Ponytail", "Guest_Bun", "Guest_Curly", "Guest_Cap", "Guest_Beanie", "Guest_Sides"
        };

        /// <summary>An ordinary guest: model and colours come from a seed (guest Id and Look), top colour is given.</summary>
        public static CharacterLook ForGuest(int seed, Color top)
        {
            uint h = Mix((uint)seed);
            CharacterLook l = new CharacterLook();
            l.Model = GuestModels[(int)(h % (uint)GuestModels.Length)]; h = Mix(h);
            l.Skin = SkinTones[(int)(h % (uint)SkinTones.Length)]; h = Mix(h);
            l.Hair = HairColours[(int)(h % (uint)HairColours.Length)]; h = Mix(h);
            l.Bottom = Bottoms[(int)(h % (uint)Bottoms.Length)]; h = Mix(h);
            l.Shoes = ShoeColours[(int)(h % (uint)ShoeColours.Length)]; h = Mix(h);
            l.Hat = HatColours[(int)(h % (uint)HatColours.Length)];
            l.Top = LikeSkin(l.Skin, top) ? NotSkinTops[(int)(Mix(h) % (uint)NotSkinTops.Length)] : top;
            if (LikeSkin(l.Skin, l.Bottom)) l.Bottom = Bottoms[(int)(Mix(h) % 2u)];   // blue or dark grey
            if (l.Model == "Guest_Sides") l.Hair = HairColours[HairColours.Length - 1];   // the balding look has grey hair
            return l;
        }

        private static readonly Color[] NotSkinTops = { Hex(0x8FB8F0), Hex(0x9EDB8A), Hex(0xC6A6F0), Hex(0x8FD3E8) };

        /// <summary>So close to the skin colour that they would look undressed.</summary>
        private static bool LikeSkin(Color skin, Color cloth)
        {
            float r = skin.r - cloth.r, g = skin.g - cloth.g, b = skin.b - cloth.b;
            return r * r + g * g + b * b < 0.21f * 0.21f;
        }

        private static uint Mix(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352dU; x ^= x >> 15; x *= 0x846ca68bU; x ^= x >> 16;
            return x;
        }

        // ------------------------------------------------------------------ the named people

        public static CharacterLook Cook()
        {
            return new CharacterLook { Model = "Cook", Skin = Hex(0xD9A27A), Hair = Hex(0x2E2522), Top = Hex(0xFAF8F0), Bottom = Hex(0x33363D), Shoes = Hex(0x2A2A2E), Hat = Hex(0xFAF8F0), Apron = Hex(0x8FB7D9) };
        }

        private static readonly Color[] Aprons = { Hex(0xE9A07C), Hex(0xF0C24A), Hex(0x8FC7A0), Hex(0xE8A0C8), Hex(0xB7A0DC), Hex(0xD9544F) };

        /// <summary>A hired person: the cook's model with skin, hair and apron from their id, so they look the same every day.</summary>
        public static CharacterLook ForStaff(Employee e)
        {
            if (e == null || e.IsRelative) return Cook();
            uint h = 2166136261u;
            for (int i = 0; i < e.Id.Length; i++) h = (h ^ e.Id[i]) * 16777619u;   // string.GetHashCode is not the same every run
            CharacterLook l = Cook();
            h = Mix(h); l.Skin = SkinTones[(int)(h % (uint)SkinTones.Length)];
            h = Mix(h); l.Hair = HairColours[(int)(h % (uint)HairColours.Length)];
            h = Mix(h); l.Apron = Aprons[(int)(h % (uint)Aprons.Length)];
            return l;
        }

        public static CharacterLook Marco()
        {
            return new CharacterLook { Model = "Marco", Skin = Hex(0xD9A27A), Hair = Hex(0x4A3326), Top = Hex(0x5B84C9), Bottom = Hex(0x6B6F78), Shoes = Hex(0x5A3D2B) };
        }

        public static CharacterLook Critic()
        {
            return new CharacterLook { Model = "Critic", Skin = Hex(0xF2C9A0), Hair = Hex(0x2A2220), Top = Hex(0x8A8F98), Bottom = Hex(0x44474F), Shoes = Hex(0x1E1E22), Accent = Hex(0x8B2E3C) };
        }

        /// <summary>The health inspector (step 2.5): the critic's model in a light blue shirt, dark trousers and a blue cap.</summary>
        public static CharacterLook Inspector()
        {
            return new CharacterLook { Model = "Critic", Skin = Hex(0xD9A27A), Hair = Hex(0x3A2E28), Top = Hex(0x7FA6D6), Bottom = Hex(0x2F3A4F), Shoes = Hex(0x1E1E22), Accent = Hex(0x2F5E9E), Hat = Hex(0x2F5E9E) };
        }

        public static CharacterLook Musician()
        {
            return new CharacterLook { Model = "Musician", Skin = Hex(0xA86F4C), Hair = Hex(0x2A2220), Top = Hex(0xE3B04B), Bottom = Hex(0x3F5A8A), Shoes = Hex(0x5A3D2B), Hat = Hex(0x3F7A6A) };
        }

        // outfit colours of the passers-by (picked by the guest's Look and Id)
        private static readonly Color[] Outfits =
        {
            Hex(0xF2C46D), Hex(0x8FB8F0), Hex(0xF29A9A), Hex(0xC6A6F0), Hex(0x9EDB8A),
            Hex(0x5FB8A8), Hex(0x8FD3E8), Hex(0xE8A0C8), Hex(0xB8D86B), Hex(0xF5D76E)
        };
        // each regular keeps the same colour every visit
        private static readonly Color[] RegularOutfits =
        {
            Hex(0xE07A5F), Hex(0x81B29A), Hex(0x6C8EAD), Hex(0xB08968), Hex(0xA78BCA)
        };

        /// <summary>
        /// How a guest looks: the critic and each regular always look the same (a regular without a model of
        /// their own keeps a fixed top colour); everybody else gets a model and colours from Look and Id.
        /// </summary>
        public static CharacterLook Of(Guest g)
        {
            if (g.IsInspector) return Inspector();
            if (g.IsCritic) return Critic();
            int seed = Mathf.Abs(g.Id) * 7 + Mathf.FloorToInt((float)g.Look * 1000f);
            if (g.Regular != null)
            {
                string id = g.Regular.Def.Id;
                CharacterLook own = ForRegular(id);
                if (own != null) return own;
                if (g.Regular.Def.Street != null)   // step 4.5b: no new art: the ordinary character maker, seeded by their own Look
                {
                    int mine = Mathf.RoundToInt((float)g.Look * 1000f);
                    return ForGuest(mine, Outfits[Mathf.RoundToInt((float)g.Look * 100f) % Outfits.Length]);
                }
                int sum = 0;
                for (int i = 0; i < id.Length; i++) sum += id[i];
                return ForGuest(sum, RegularOutfits[sum % RegularOutfits.Length]);
            }
            return ForGuest(seed, Outfits[seed % Outfits.Length]);
        }

        /// <summary>A regular by their id . Null for an unknown id.</summary>
        public static CharacterLook ForRegular(string id)
        {
            switch (id)
            {
                case "okafor": return new CharacterLook { Model = "Okafor", Skin = Hex(0x6E4630), Hair = Hex(0xC9C4BE), Top = Hex(0xA78BCA), Bottom = Hex(0x5A4E6E), Shoes = Hex(0x3A3A3A), Accent = Hex(0xE07A5F) };
                case "dev": return new CharacterLook { Model = "Dev", Skin = Hex(0xA86F4C), Hair = Hex(0x1E1A1A), Top = Hex(0xF0F4FA), Bottom = Hex(0x33363D), Shoes = Hex(0x2A2A2E), Accent = Hex(0x6C8EAD) };
                case "pip": return new CharacterLook { Model = "Pip", Skin = Hex(0xF2C9A0), Hair = Hex(0xD9773F), Top = Hex(0x81B29A), Bottom = Hex(0x8A5A44), Shoes = Hex(0xF2C46D), Accent = Hex(0xF5D76E) };
                case "sal": return new CharacterLook { Model = "Sal", Skin = Hex(0xD9A27A), Hair = Hex(0xD8D4CE), Top = Hex(0x8A5A3C), Bottom = Hex(0x55504A), Shoes = Hex(0x3A2A20) };
                // the others use the ordinary guest models; their portraits are made from these lines by tools/UiPics/render.py
                case "nina": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0xD9A27A), Hair = Hex(0x2A2220), Top = Hex(0x7FC4C0), Bottom = Hex(0x3F5A8A) };
                case "priya": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0xA86F4C), Hair = Hex(0x1E1A1A), Top = Hex(0x6C8EAD), Bottom = Hex(0x33363D) };
                case "gus": return new CharacterLook { Model = "Guest_Cap", Skin = Hex(0xE8B48E), Hair = Hex(0x7A4A2B), Top = Hex(0x5F7FA8), Hat = Hex(0x2F4A6E), Bottom = Hex(0x6B6F78) };
                case "mei": return new CharacterLook { Model = "Guest_Short", Skin = Hex(0xF2C9A0), Hair = Hex(0x1E1A1A), Top = Hex(0xC6A6F0), Bottom = Hex(0x8A5A44) };
                case "tom": return new CharacterLook { Model = "Guest_Short", Skin = Hex(0xF2C9A0), Hair = Hex(0xD9773F), Top = Hex(0x9EDB8A), Bottom = Hex(0x5A4E6E) };
                case "ruth": return new CharacterLook { Model = "Guest_Bun", Skin = Hex(0x6E4630), Hair = Hex(0x1E1A1A), Top = Hex(0x8FD3E8), Bottom = Hex(0x3F5A8A) };
                case "marisol": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0xD9A27A), Hair = Hex(0x4A3326), Top = Hex(0xF5D76E), Bottom = Hex(0x33363D) };
                case "jun": return new CharacterLook { Model = "Guest_Cap", Skin = Hex(0xD9A27A), Hair = Hex(0x1E1A1A), Top = Hex(0x8FB8F0), Hat = Hex(0x2E70B5), Bottom = Hex(0x6B6F78) };
                case "kofi": return new CharacterLook { Model = "Guest_Short", Skin = Hex(0x6E4630), Hair = Hex(0x1E1A1A), Top = Hex(0x9EDBC8), Bottom = Hex(0x3F5A8A) };
                case "lupe": return new CharacterLook { Model = "Guest_Bun", Skin = Hex(0xA86F4C), Hair = Hex(0xD8D4CE), Top = Hex(0xE07A9A), Bottom = Hex(0x5A4E6E) };
                case "ray": return new CharacterLook { Model = "Guest_Beanie", Skin = Hex(0xF2C9A0), Hair = Hex(0x4A3326), Top = Hex(0x8A8F98), Hat = Hex(0xD9544F), Bottom = Hex(0x3F5A8A) };
                case "kiko": return new CharacterLook { Model = "Guest_Beanie", Skin = Hex(0xD9A27A), Hair = Hex(0x1E1A1A), Top = Hex(0xC6A6F0), Hat = Hex(0xF0C24A), Bottom = Hex(0x33363D) };
                case "bea": return new CharacterLook { Model = "Guest_Curly", Skin = Hex(0xA86F4C), Hair = Hex(0x2A2220), Top = Hex(0xE07A5F), Bottom = Hex(0x6B6F78) };
                case "frank": return new CharacterLook { Model = "Guest_Sides", Skin = Hex(0xE8B48E), Hair = Hex(0xBDB6AE), Top = Hex(0x5A4E6E), Bottom = Hex(0x8A5A44) };
                case "zoe": return new CharacterLook { Model = "Guest_Bun", Skin = Hex(0xF2C9A0), Hair = Hex(0x1E1A1A), Top = Hex(0x9EDBC8), Bottom = Hex(0x5A4E6E) };
                case "lenny": return new CharacterLook { Model = "Guest_Cap", Skin = Hex(0xA86F4C), Hair = Hex(0x2A2220), Top = Hex(0x5FB8A8), Hat = Hex(0x3F7A6A), Bottom = Hex(0x3F5A8A) };
                case "ines": return new CharacterLook { Model = "Guest_Bun", Skin = Hex(0xF2C9A0), Hair = Hex(0x7A4A2B), Top = Hex(0x81B29A), Bottom = Hex(0x33363D) };
                case "walter": return new CharacterLook { Model = "Guest_Sides", Skin = Hex(0xE8B48E), Hair = Hex(0xD8D4CE), Top = Hex(0x6C8EAD), Bottom = Hex(0x6B6F78) };
                case "jade": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0x6E4630), Hair = Hex(0x1E1A1A), Top = Hex(0xB8D86B), Bottom = Hex(0x3F5A8A) };
                case "novak": return new CharacterLook { Model = "Guest_Short", Skin = Hex(0xF2C9A0), Hair = Hex(0xC98A4B), Top = Hex(0xE07A9A), Bottom = Hex(0x5A4E6E) };
                case "ana": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0xD9A27A), Hair = Hex(0x4A3326), Top = Hex(0x6BA370), Bottom = Hex(0x3F5A8A) };
                case "hana": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0xF2C9A0), Hair = Hex(0x2A2220), Top = Hex(0xE8A0C8), Bottom = Hex(0x33363D) };
                case "bert": return new CharacterLook { Model = "Guest_Cap", Skin = Hex(0xF2C9A0), Hair = Hex(0xBDB6AE), Top = Hex(0x3F5A8A), Hat = Hex(0x2F3A4F), Bottom = Hex(0x6B6F78) };
                case "amara": return new CharacterLook { Model = "Guest_Curly", Skin = Hex(0x6E4630), Hair = Hex(0x1E1A1A), Top = Hex(0xF2C46D), Bottom = Hex(0x6B6F78) };
                case "felix": return new CharacterLook { Model = "Guest_Beanie", Skin = Hex(0xF2C9A0), Hair = Hex(0xC98A4B), Top = Hex(0x8FB8F0), Hat = Hex(0x2E70B5), Bottom = Hex(0x5A4E6E) };
                case "rosa_m": return new CharacterLook { Model = "Guest_Bun", Skin = Hex(0xD9A27A), Hair = Hex(0x4A3326), Top = Hex(0xB0506A), Bottom = Hex(0x3F5A8A) };
                case "edith": return new CharacterLook { Model = "Guest_Bun", Skin = Hex(0xF2C9A0), Hair = Hex(0xD8D4CE), Top = Hex(0xA78BCA), Bottom = Hex(0x33363D) };
                case "marcus": return new CharacterLook { Model = "Guest_Short", Skin = Hex(0x6E4630), Hair = Hex(0x1E1A1A), Top = Hex(0x8B2E3C), Bottom = Hex(0x6B6F78) };
                case "lila": return new CharacterLook { Model = "Guest_Ponytail", Skin = Hex(0xD9A27A), Hair = Hex(0x7A4A2B), Top = Hex(0x5A5E68), Bottom = Hex(0x8A5A44) };
                case "hugo": return new CharacterLook { Model = "Guest_Sides", Skin = Hex(0xF2C9A0), Hair = Hex(0xBDB6AE), Top = Hex(0x6BA370), Bottom = Hex(0x5A4E6E) };
                case "penny": return new CharacterLook { Model = "Guest_Curly", Skin = Hex(0x6E4630), Hair = Hex(0x2A2220), Top = Hex(0x8FB8F0), Bottom = Hex(0x3F5A8A) };
                default: return null;
            }
        }
    }
}
