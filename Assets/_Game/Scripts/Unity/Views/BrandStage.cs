using Cafe.Core;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.10: the live "How it looks" picture of the My brand screen. A stub for now: the screen draws a flat preview while
    /// Show returns null.
    /// </summary>
    public static class BrandStage
    {
        /// <summary>The picture of a draft. view: 0 Shop, 1 Truck, 2 Team, 3 Cup and bag. Asked only when the draft or the view changes.</summary>
        public static Texture Show(BrandState draft, int view) { return null; }

        /// <summary>The screen is gone: let the stage go.</summary>
        public static void Close() { }
    }
}
