using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The logical map of the street in metres: sidewalk lanes, spots in the line, seats and the
    /// standing area. The view draws boxes at these positions; the simulation walks guests between them.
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

        /// <summary>Seat positions for the tables you own (1 table = 2 seats, 2 tables = 4).</summary>
        public static List<Vec2> Seats(bool secondTable)
        {
            List<Vec2> s = new List<Vec2>();
            double x = Balance.Layout.TableX, off = Balance.Layout.SeatOffsetX;
            s.Add(new Vec2(x - off, Balance.Layout.Table1Z));
            s.Add(new Vec2(x + off, Balance.Layout.Table1Z));
            if (secondTable)
            {
                s.Add(new Vec2(x - off, Balance.Layout.Table2Z));
                s.Add(new Vec2(x + off, Balance.Layout.Table2Z));
            }
            return s;
        }

        /// <summary>Centre of table 1 or 2.</summary>
        public static Vec2 TableCentre(int table)
        {
            return new Vec2(Balance.Layout.TableX, table == 0 ? Balance.Layout.Table1Z : Balance.Layout.Table2Z);
        }
    }
}
