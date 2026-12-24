using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 6.15 (free camera). See docs/specs/6.15-free-camera.md.</summary>
    internal static partial class Program
    {
        private static void CheckCamera()
        {
            bool smooth = true, seen = true, above = true;
            double prevNear = 1, prevFov = CameraLens.Fov(CameraLens.MinZoom), prevDist = 0, prevHigh = CameraLens.LookHeight(CameraLens.MinZoom);
            for (double z = CameraLens.MinZoom; z <= CameraLens.MaxZoom; z *= 1.01)
            {
                double near = CameraLens.Near(z), fov = CameraLens.Fov(z), dist = CameraLens.Distance(z), high = CameraLens.LookHeight(z);
                smooth &= near <= prevNear && fov <= prevFov && high <= prevHigh && dist > prevDist
                    && prevNear - near < 0.02 && prevFov - fov < 0.8 && dist - prevDist < 2 + z * 0.1;
                seen &= Near(2 * dist * Math.Tan(fov * Math.PI / 360), 2 * z, 1e-9);
                for (double p = CameraLens.MinPitch; p <= CameraLens.MaxPitch; p += 5) above &= high + dist * Math.Sin(p * Math.PI / 180) > 0.04;
                prevNear = near; prevFov = fov; prevDist = dist; prevHigh = high;
            }
            Check("The lens changes smoothly and one way only", smooth, "");
            Check("What you see at the look point is 2 x zoom high at every zoom", seen, "");
            Check("The camera stays above the ground at every zoom and tilt", above, "");
            Check("Far away looks as before (20 degrees), close up is wide (60)", Near(CameraLens.Fov(9), 20, 1e-9) && Near(CameraLens.Fov(20), 20, 1e-9) && Near(CameraLens.Fov(0.35), 60, 1e-9), "");
            Check("The closest view is inside the stand", CameraLens.Distance(CameraLens.MinZoom) < 0.8, F(CameraLens.Distance(CameraLens.MinZoom)));

            // a far queue: small bodies, each a little behind the one before
            List<CameraLens.Body> queue = new List<CameraLens.Body>();
            for (int i = 0; i < 4; i++) queue.Add(new CameraLens.Body(100 + i * 14, 300 - i * 6, 100 + i * 14, 270 - i * 6, 50 + i));
            bool far = true;
            for (int i = 0; i < 4; i++) far &= CameraLens.BodyHit(100 + i * 14, 285 - i * 6, queue, 40) == i;
            Check("A far queue: each click picks the one under it", far, "");
            Check("A click beside the queue picks the nearest, a click far away picks nobody", CameraLens.BodyHit(70, 285, queue, 40) == 0 && CameraLens.BodyHit(400, 100, queue, 40) == -1, "");

            // close up: two big bodies, one behind the other
            List<CameraLens.Body> close = new List<CameraLens.Body> { new CameraLens.Body(520, 900, 520, 200, 3.0), new CameraLens.Body(480, 950, 480, 100, 1.5) };
            Check("Close up: the person in front is picked", CameraLens.BodyHit(500, 500, close, 40) == 1, "");
            Check("Close up: a click on the head works", CameraLens.BodyHit(530, 130, close, 40) == 1 && CameraLens.BodyHit(670, 200, close, 40) == 0, "");

            Check("A ray hits a box where it goes in", Near(CameraLens.BoxHit(0, 0.5, -5, 0, 0, 1, -1, 0, -1, 1, 1, 1), 4, 1e-9), "");
            Check("A ray that passes over, or a box behind it, is a miss", CameraLens.BoxHit(0, 2, -5, 0, 0, 1, -1, 0, -1, 1, 1, 1) == -1 && CameraLens.BoxHit(0, 0.5, 5, 0, 0, 1, -1, 0, -1, 1, 1, 1) == -1, "");
            Check("A ray from inside a box hits at once, a slanted one too", CameraLens.BoxHit(0, 0.5, 0, 1, 0, 0, -1, 0, -1, 1, 1, 1) == 0 && CameraLens.BoxHit(-3, 3.5, 0, 1, -1, 0, -1, 0, -1, 1, 1, 1) > 0, "");
        }
    }
}
