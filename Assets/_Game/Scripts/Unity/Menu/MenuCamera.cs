using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 10.1: the slow camera moves behind the start menu. A plain object owned by the menu view: it glides through
    /// <see cref="Shots"/> one after the other; the view closes the curtain just before each cut.
    /// </summary>
    public sealed class MenuCamera
    {
        private struct Shot
        {
            public Vector3 From, To;           // the subject on the ground
            public float YawFrom, YawTo, PitchFrom, PitchTo, ZoomFrom, ZoomTo, Seconds;
        }

        public const float CurtainLead = 0.7f;      // the curtain closes this long before a cut
        private const float SubjectShift = 0.45f;   // subjects sit right of the middle (the menu covers the left), per unit of zoom
        private const float Smoothing = 0.7f;       // below 1, so the camera never quite stands still

        // tuned in Unity; the dining room is about x 3.5..12, z -6..2.5, its street side faces +z, the kitchen is west of it
        private static readonly Shot[] Shots =
        {
            // wide, pushing in from the street
            new Shot { From = new Vector3(7.5f, 0f, -1.5f), To = new Vector3(7.75f, 0f, -1.5f), YawFrom = 205f, YawTo = 217f, PitchFrom = 32f, PitchTo = 28f, ZoomFrom = 8.5f, ZoomTo = 6.5f, Seconds = 14f },
            // low along the dining tables, sliding sideways
            new Shot { From = new Vector3(6.25f, 0f, -1.5f), To = new Vector3(9.25f, 0f, -1.5f), YawFrom = 182f, YawTo = 178f, PitchFrom = 24f, PitchTo = 24f, ZoomFrom = 3.2f, ZoomTo = 3.2f, Seconds = 12f },
            // close on the kitchen and counter, from the far side so the sign stays out of the way
            new Shot { From = new Vector3(0.5f, 0f, 0.5f), To = new Vector3(-0.25f, 0f, 0.5f), YawFrom = 150f, YawTo = 164f, PitchFrom = 27f, PitchTo = 25f, ZoomFrom = 3f, ZoomTo = 2.6f, Seconds = 11f },
            // the street with walkers and lamps, turning slowly
            new Shot { From = new Vector3(5f, 0f, 4.5f), To = new Vector3(5.5f, 0f, 4.5f), YawFrom = 232f, YawTo = 250f, PitchFrom = 20f, PitchTo = 18f, ZoomFrom = 5.5f, ZoomTo = 6f, Seconds = 12f }
        };

        private int _shot;
        private float _time;

        public bool Closing { get { return _time >= Shots[_shot].Seconds - CurtainLead; } }
        public bool Over { get { return _time >= Shots[_shot].Seconds; } }

        public void Restart() { _shot = 0; _time = 0f; }

        public void Next() { _shot = (_shot + 1) % Shots.Length; _time = 0f; }

        /// <summary>Jump to the moment the curtain starts to close.</summary>
        public void CutShort() { _time = Mathf.Max(_time, Shots[_shot].Seconds - CurtainLead); }

        public void Step(float dt) { _time += dt; }

        public void Apply(IsoCameraRig rig)
        {
            if (rig == null) return;
            Shot s = Shots[_shot];
            float t = Mathf.Clamp01(_time / s.Seconds);
            float e = Mathf.Lerp(t, t * t * (3f - 2f * t), Smoothing);
            float yaw = Mathf.Lerp(s.YawFrom, s.YawTo, e), zoom = Mathf.Lerp(s.ZoomFrom, s.ZoomTo, e);
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 target = Vector3.Lerp(s.From, s.To, e) - right * (zoom * SubjectShift);
            rig.Cinema(target, yaw, Mathf.Lerp(s.PitchFrom, s.PitchTo, e), zoom);
        }
    }
}
