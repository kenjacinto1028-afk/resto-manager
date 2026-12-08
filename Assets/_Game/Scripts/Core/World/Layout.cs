using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The logical map of the street in metres: sidewalk lanes and spots in the line. Seats now come from
    /// the furniture on the patio (<see cref="FurnitureState"/>, step 3.1). The view draws boxes at these positions; the simulation walks guests between them.
    /// </summary>
    public static class Layout
    {
        /// <summary>The window of the stand (where the cook and the guest at the front meet).</summary>
        public static readonly Vec2 StandWindow = new Vec2(0.3, 1.5);

        /// <summary>Position of the i-th spot in the line (0 = at the window).</summary>
        public static Vec2 QueueSpot(int i)
        {
            return new Vec2(-i * Balance.Layout.QueueSpacing, Balance.Layout.QueueZ);
        }
    }
}
