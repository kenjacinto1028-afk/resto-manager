using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 6.10: the brand of your business, or a draft of one. No name = no brand: everything looks as it did before.
    /// The logo shows the picture, the letters, or both when neither is empty.
    /// </summary>
    public sealed class BrandState
    {
        public string Name = "", Shape = "circle", Picture = "fork-knife", Letters = "", Main = "tomato", Second = "butter", Board = BrandCatalog.Chalk;
        /// <summary>The places switched off.</summary>
        public readonly HashSet<string> Off = new HashSet<string>();

        public bool Set { get { return Name.Length > 0; } }

        /// <summary>True when a brand is in use and shows at this place (BrandCatalog.Places).</summary>
        public bool Shows(string place) { return Set && !Off.Contains(place); }

        /// <summary>The save block; null while there is no brand, so such a save looks as it always did.</summary>
        internal BrandSave Write()
        {
            if (!Set) return null;
            BrandSave o = new BrandSave { Name = Name, Shape = Shape, Picture = Picture, Letters = Letters, Main = Main, Second = Second, Board = Board };
            if (Off.Count > 0) o.Off = new List<string>(Array.FindAll(BrandCatalog.Places, Off.Contains));
            return o;
        }

        /// <summary>A missing block, or a name with nothing left after cleaning, is no brand.</summary>
        internal void Load(BrandSave o)
        {
            BrandState b = new BrandState();
            if (o != null)
            {
                b.Name = o.Name; b.Shape = o.Shape; b.Picture = o.Picture; b.Letters = o.Letters; b.Main = o.Main; b.Second = o.Second; b.Board = o.Board;
                for (int i = 0; o.Off != null && i < o.Off.Count; i++) if (o.Off[i] != null) b.Off.Add(o.Off[i]);
                b.Clean();
            }
            TakeFrom(b.Set ? b : new BrandState());
        }

        public BrandState Copy()
        {
            BrandState b = new BrandState();
            b.TakeFrom(this);
            return b;
        }

        /// <summary>Same name, logo, colours, board and switches.</summary>
        public bool SameAs(BrandState o)
        {
            return o != null && Name == o.Name && Shape == o.Shape && Picture == o.Picture && Letters == o.Letters && Main == o.Main && Second == o.Second
                && Board == o.Board && Off.SetEquals(o.Off);
        }

        internal void TakeFrom(BrandState o)
        {
            Name = o.Name; Shape = o.Shape; Picture = o.Picture; Letters = o.Letters; Main = o.Main; Second = o.Second; Board = o.Board;
            Off.Clear();
            Off.UnionWith(o.Off);
        }

        /// <summary>Mends anything unknown: used on every brand that comes in, from the screen or from a save.</summary>
        internal void Clean()
        {
            Name = BrandCatalog.CleanName(Name);
            Letters = BrandCatalog.CleanLetters(Letters);
            if (Array.IndexOf(BrandCatalog.Shapes, Shape) < 0) Shape = "circle";
            if (string.IsNullOrEmpty(Picture) && Letters.Length > 0) Picture = "";
            else if (!BrandCatalog.IsPicture(Picture)) Picture = "fork-knife";
            Main = BrandCatalog.Main(Main).Id;
            Second = BrandCatalog.Second(Second).Id;
            if (Array.IndexOf(BrandCatalog.Boards, Board) < 0) Board = BrandCatalog.Chalk;
            Off.RemoveWhere(p => Array.IndexOf(BrandCatalog.Places, p) < 0);
        }
    }
}
