using System;

namespace Cafe.Core
{
    /// <summary>
    /// A position on the ground in metres: X runs west to east, Z runs north to south (the stand
    /// window faces +Z). Core has no Unity types, so this tiny struct is used instead of Vector3.
    /// </summary>
    public struct Vec2
    {
        public double X;
        public double Z;

        public Vec2(double x, double z) { X = x; Z = z; }

        public static double Distance(Vec2 a, Vec2 b)
        {
            double dx = a.X - b.X, dz = a.Z - b.Z;
            return Math.Sqrt(dx * dx + dz * dz);
        }

        public override string ToString() { return "(" + X.ToString("0.00") + ", " + Z.ToString("0.00") + ")"; }
    }
}
