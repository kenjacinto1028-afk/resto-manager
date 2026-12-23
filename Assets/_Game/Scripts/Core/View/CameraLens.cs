using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 6.15: the pure maths of the free camera (no Unity, so CoreCheck can test it). "zoom" is half the height, in metres,
    /// of what you see at the point you look at. From far the lens is narrow (looks isometric), close up it is wide (you stand there).
    /// Looks only: nothing here is part of the game.
    /// </summary>
    public static class CameraLens
    {
        public const double MinZoom = 0.35, MaxZoom = 20, MinPitch = 5, MaxPitch = 85;
        private const double FarZoom = 9, CloseZoom = 0.8;          // where the lens starts and stops changing
        private const double NarrowFov = 20, WideFov = 60;
        private const double EyeHeight = 1.35;                      // close up you look at eyes, not feet
        private const double BodyWidth = 0.22, BodySlackPixels = 6; // a body's radius as a part of its height on screen

        /// <summary>0 from far (zoom 9 and more) to 1 close up (zoom 0.8 and less).</summary>
        public static double Near(double zoom)
        {
            double t = (Math.Log(FarZoom) - Math.Log(zoom)) / (Math.Log(FarZoom) - Math.Log(CloseZoom));
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        /// <summary>The camera's vertical field of view, in degrees.</summary>
        public static double Fov(double zoom) { return NarrowFov + (WideFov - NarrowFov) * Near(zoom); }

        /// <summary>How far the camera stands from the point it looks at.</summary>
        public static double Distance(double zoom) { return zoom / Math.Tan(Fov(zoom) * Math.PI / 360.0); }

        /// <summary>How high above the ground point the camera looks.</summary>
        public static double LookHeight(double zoom) { return EyeHeight * Near(zoom); }

        /// <summary>A person on the screen: the points of the feet and the head (pixels) and how far from the camera.</summary>
        public struct Body
        {
            public double FeetX, FeetY, HeadX, HeadY, Depth;

            public Body(double feetX, double feetY, double headX, double headY, double depth)
            {
                FeetX = feetX; FeetY = feetY; HeadX = headX; HeadY = headY; Depth = depth;
            }
        }

        /// <summary>
        /// Which person was clicked (the index), or -1. If the click is on one or more bodies, the one nearest the camera;
        /// else the nearest to the click within <paramref name="reach"/> pixels.
        /// </summary>
        public static int BodyHit(double x, double y, IList<Body> bodies, double reach)
        {
            int on = -1, near = -1;
            double onDepth = double.MaxValue, nearD = reach;
            for (int i = 0; i < bodies.Count; i++)
            {
                Body b = bodies[i];
                double dx = b.HeadX - b.FeetX, dy = b.HeadY - b.FeetY, length2 = dx * dx + dy * dy;
                double t = length2 > 0 ? Math.Max(0, Math.Min(1, ((x - b.FeetX) * dx + (y - b.FeetY) * dy) / length2)) : 0;
                double ex = x - b.FeetX - dx * t, ey = y - b.FeetY - dy * t, d = Math.Sqrt(ex * ex + ey * ey);
                if (d <= Math.Max(BodyWidth * Math.Sqrt(length2), BodySlackPixels) && b.Depth < onDepth) { on = i; onDepth = b.Depth; }
                if (d < nearD) { near = i; nearD = d; }
            }
            return on >= 0 ? on : near;
        }

        /// <summary>A ray against an axis-aligned box: how far along the ray it goes in (0 when it starts inside), or -1 for a miss.</summary>
        public static double BoxHit(double ox, double oy, double oz, double dx, double dy, double dz,
            double x0, double y0, double z0, double x1, double y1, double z1)
        {
            double enter = 0, leave = double.MaxValue;
            if (!Slab(ox, dx, x0, x1, ref enter, ref leave) || !Slab(oy, dy, y0, y1, ref enter, ref leave) || !Slab(oz, dz, z0, z1, ref enter, ref leave)) return -1;
            return enter;
        }

        private static bool Slab(double o, double d, double lo, double hi, ref double enter, ref double leave)
        {
            if (Math.Abs(d) < 1e-9) return o >= lo && o <= hi;
            double a = (lo - o) / d, b = (hi - o) / d;
            enter = Math.Max(enter, Math.Min(a, b));
            leave = Math.Min(leave, Math.Max(a, b));
            return enter <= leave;
        }
    }
}
