using Cafe.Core;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.10: the live "How it looks" picture of the My brand screen. The stage itself is in BrandStage.World.cs; without that file
    /// (tools/UiPreview) Show returns null and the screen draws its flat preview.
    /// </summary>
    public static partial class BrandStage
    {
        /// <summary>
        /// The picture of a draft. view: 0 Shop, 1 Truck, 2 Team, 3 Cup and bag. Asked only when the draft or the view changes; it is
        /// drawn again only then.
        /// </summary>
        public static Texture Show(BrandState draft, int view)
        {
            Texture picture = null;
            Draw(draft, view, ref picture);
            return picture;
        }

        /// <summary>The screen is gone: let the stage go.</summary>
        public static void Close() { Drop(); }

        static partial void Draw(BrandState draft, int view, ref Texture picture);
        static partial void Drop();
    }
}
