using System;
using System.Text;

namespace Cafe.Core
{
    /// <summary>One brand colour: a name and 0xRRGGBB.</summary>
    public sealed class BrandColor
    {
        public readonly string Id, Name;
        public readonly int Rgb;
        public BrandColor(string id, string name, int rgb) { Id = id; Name = name; Rgb = rgb; }
    }

    public sealed class BrandPair
    {
        public readonly string Name, Main, Second;
        public BrandPair(string name, string main, string second) { Name = name; Main = main; Second = second; }
    }

    public sealed class BrandGroup
    {
        public readonly string Name;
        public readonly string[] Pictures;
        public BrandGroup(string name, params string[] pictures) { Name = name; Pictures = pictures; }
    }

    /// <summary>
    /// Step 6.10: everything a brand can be made of (docs/specs/6.10-own-brand.md). Looks only. Every main colour is dark and every second
    /// colour is light; names are written in the main colour on cream, never in the second colour on the main one.
    /// </summary>
    public static class BrandCatalog
    {
        public const int NameMax = 18, LettersMax = 3, Cream = 0xFFFBF2, Ink = 0x3B3F4A;

        // where a brand shows (the six switches)
        public const string Sign = "sign", Awning = "awning", Uniforms = "uniforms", Truck = "truck", Cups = "cups", MenuBoard = "menuboard";
        public static readonly string[] Places = { Sign, Awning, Uniforms, Truck, Cups, MenuBoard };

        public static readonly string[] Shapes = { "circle", "square", "shield", "flower", "hexagon", "plate" };
        public const string Chalk = "chalk", Paper = "paper", Wood = "wood", Lightbox = "lightbox";
        public static readonly string[] Boards = { Chalk, Paper, Wood, Lightbox };

        /// <summary>The ids are the names in Phosphor Icons.</summary>
        public static readonly BrandGroup[] Groups =
        {
            new BrandGroup("Food", "pepper", "hamburger", "pizza", "onigiri", "bowl-steam", "fish-simple", "shrimp", "egg-crack", "bread", "carrot", "cherries", "orange-slice", "ice-cream", "cookie", "chef-hat", "fork-knife"),
            new BrandGroup("Drinks", "coffee", "tea-bag", "beer-stein", "wine", "martini", "pint-glass"),
            new BrandGroup("Animals", "cat", "dog", "bird", "cow", "paw-print", "fish"),
            new BrandGroup("Nature", "leaf", "flower-lotus", "sun", "moon-stars", "mountains", "tree-palm"),
            new BrandGroup("Fun", "star", "heart", "crown", "lightning", "smiley-wink", "flame")
        };

        public static readonly BrandColor[] Mains =
        {
            new BrandColor("tomato", "Tomato", 0xD8432F), new BrandColor("berry", "Berry", 0xB03060), new BrandColor("plum", "Plum", 0x7A3B7E),
            new BrandColor("grape", "Grape", 0x6B4BB0), new BrandColor("navy", "Navy", 0x2F4B8F), new BrandColor("ocean", "Ocean", 0x1F6F9F),
            new BrandColor("teal", "Teal", 0x1D7A78), new BrandColor("forest", "Forest", 0x1F7A5C), new BrandColor("olive", "Olive", 0x6B6B25),
            new BrandColor("pumpkin", "Pumpkin", 0xB9550F), new BrandColor("cocoa", "Cocoa", 0x7A4A2E), new BrandColor("ink", "Ink", 0x3B3F4A)
        };

        public static readonly BrandColor[] Seconds =
        {
            new BrandColor("butter", "Butter", 0xFFC94D), new BrandColor("lemon", "Lemon", 0xF7E05E), new BrandColor("peach", "Peach", 0xFFB48A),
            new BrandColor("pink", "Pink", 0xFF9DB5), new BrandColor("lilac", "Lilac", 0xC9AEF2), new BrandColor("sky", "Sky", 0x8CCBF2),
            new BrandColor("mint", "Mint", 0x8FE0C6), new BrandColor("lime", "Lime", 0xBFE06A), new BrandColor("sand", "Sand", 0xE8CFA0),
            new BrandColor("coral", "Coral", 0xFF8E72), new BrandColor("silver", "Silver", 0xC9D1D8), new BrandColor("gold", "Gold", 0xE0AE4A)
        };

        public static readonly BrandPair[] Pairs =
        {
            new BrandPair("Ember", "tomato", "butter"), new BrandPair("Harbour", "navy", "pink"), new BrandPair("Garden", "forest", "lemon"),
            new BrandPair("Arcade", "grape", "mint"), new BrandPair("Bakery", "pumpkin", "sand"), new BrandPair("Midnight", "ink", "gold")
        };

        public static BrandColor Main(string id) { return Array.Find(Mains, c => c.Id == id) ?? Mains[0]; }
        public static BrandColor Second(string id) { return Array.Find(Seconds, c => c.Id == id) ?? Seconds[0]; }
        public static bool IsPicture(string id) { return Array.Exists(Groups, g => Array.IndexOf(g.Pictures, id) >= 0); }

        /// <summary>Latin letters (with accents), digits, space and &amp; ' - . ! These are the characters the sign can draw.</summary>
        public static bool NameChar(char c)
        {
            return c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c >= '\u00C0' && c <= '\u017F' && c != '\u00D7' && c != '\u00F7'
                || c == ' ' || c == '&' || c == '\'' || c == '-' || c == '.' || c == '!';
        }

        /// <summary>Other characters are dropped, doubled spaces become one, spaces at the ends go, at most 18 characters.</summary>
        public static string CleanName(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char raw in s ?? "")
            {
                char c = raw == '\u2019' ? '\'' : raw;   // a phone or Word apostrophe
                if (!NameChar(c) || c == ' ' && (b.Length == 0 || b[b.Length - 1] == ' ')) continue;
                b.Append(c);
                if (b.Length == NameMax) break;
            }
            return b.ToString().TrimEnd();
        }

        /// <summary>1 to 3 of A to Z, 0 to 9 and &amp;, in capitals.</summary>
        public static string CleanLetters(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char raw in s ?? "")
            {
                char c = char.ToUpperInvariant(raw);
                if (!(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '&')) continue;
                b.Append(c);
                if (b.Length == LettersMax) break;
            }
            return b.ToString();
        }

        /// <summary>The first letter of each word of a name: "Little Ember" gives LE.</summary>
        public static string FirstLetters(string name)
        {
            StringBuilder b = new StringBuilder();
            foreach (string word in (name ?? "").Split(' ', '-')) if (word.Length > 0) b.Append(CleanLetters(word.Substring(0, 1)));
            return CleanLetters(b.ToString());
        }
    }
}
