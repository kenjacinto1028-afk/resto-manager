using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 1.2: the season in the air. Pink petals drift down in spring, orange and red leaves tumble in autumn, a few
    /// snowflakes fall in winter and a lot of them on a snow day. Summer is clear. Works like <see cref="RainView"/>:
    /// a fixed set of small flat pieces in a 40 x 40 metre area around where the camera looks, no random numbers.
    /// Ground and tree colours per season are left for the art pass.
    /// </summary>
    public sealed class SeasonView : MonoBehaviour
    {
        private const int Count = 320;
        private const float Area = 40f;
        private const float Height = 12f;

        private enum Mode { None, Petals, Leaves, Snow }

        private GameRunner _runner;
        private IsoCameraRig _rig;
        private Transform[] _bits;
        private Renderer[] _renderers;
        private float[] _ox, _oz, _y, _speed, _phase;
        private Material _petal, _leafA, _leafB, _snow;
        private Mode _mode = Mode.None;
        private int _shown = -1;
        private bool _built;

        public void Bind(GameRunner runner) { _runner = runner; }

        public void Build()
        {
            if (_built) return;
            _built = true;
            _petal = PlaceholderFactory.MakeUniqueMaterial(new Color(1f, 0.78f, 0.86f));
            _leafA = PlaceholderFactory.MakeUniqueMaterial(new Color(0.93f, 0.52f, 0.18f));
            _leafB = PlaceholderFactory.MakeUniqueMaterial(new Color(0.78f, 0.27f, 0.17f));
            _snow = PlaceholderFactory.MakeUniqueMaterial(new Color(0.97f, 0.98f, 1f));
            _bits = new Transform[Count];
            _renderers = new Renderer[Count];
            _ox = new float[Count]; _oz = new float[Count]; _y = new float[Count]; _speed = new float[Count]; _phase = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                GameObject b = PlaceholderFactory.Box("Season bit " + i, transform, Vector3.zero, new Vector3(0.12f, 0.015f, 0.09f), Color.white);
                Renderer r = b.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                b.SetActive(false);
                _bits[i] = b.transform;
                _renderers[i] = r;
                // fixed pseudo-random spread (same every time)
                _ox[i] = (Mathf.Repeat(i * 0.6180339f, 1f) - 0.5f) * Area;
                _oz[i] = (Mathf.Repeat(i * 0.7548777f, 1f) - 0.5f) * Area;
                _y[i] = Mathf.Repeat(i * 0.5698403f, 1f) * Height;
                _speed[i] = 0.6f + Mathf.Repeat(i * 0.3247179f, 1f) * 0.8f;
                _phase[i] = Mathf.Repeat(i * 0.4142135f, 1f) * Mathf.PI * 2f;
            }
        }

        private Mode WantMode(out int count)
        {
            Simulation sim = _runner.Sim;
            count = 0;
            if (sim.Snowing) { count = Count; return Mode.Snow; }
            if (sim.CityHere == World.PortSol && (sim.Season == Season.Autumn || sim.Season == Season.Winter)) return Mode.None;   // warm there: no leaves fall, no flakes
            switch (sim.Season)
            {
                case Season.Spring: count = 45; return Mode.Petals;
                case Season.Autumn: count = 70; return Mode.Leaves;
                case Season.Winter: count = 40; return Mode.Snow;
                default: return Mode.None;
            }
        }

        private void Update()
        {
            if (!_built || _runner == null || _runner.Sim == null) return;
            int want;
            Mode mode = WantMode(out want);
            if (_runner.Sim.Raining) want /= 3;   // rain washes most of it out
            if (mode != _mode)
            {
                _mode = mode;
                for (int i = 0; i < Count; i++)
                {
                    _renderers[i].sharedMaterial = mode == Mode.Petals ? _petal : mode == Mode.Snow ? _snow : (i % 2 == 0 ? _leafA : _leafB);
                    _bits[i].localScale = mode == Mode.Snow ? new Vector3(0.07f, 0.07f, 0.07f) : mode == Mode.Leaves ? new Vector3(0.16f, 0.015f, 0.11f) : new Vector3(0.1f, 0.012f, 0.08f);
                }
                _shown = -1;
            }
            if (want != _shown)
            {
                for (int i = 0; i < Count; i++)
                {
                    bool on = i < want;
                    if (_bits[i].gameObject.activeSelf != on) _bits[i].gameObject.SetActive(on);
                }
                _shown = want;
            }
            if (want == 0) return;

            if (_rig == null) _rig = Object.FindFirstObjectByType<IsoCameraRig>();
            Vector3 centre = _rig != null ? _rig.Target : Vector3.zero;
            float dt = Time.deltaTime;
            float t = Time.time;
            float fall = _mode == Mode.Snow ? 1.4f : 1f;
            float sway = _mode == Mode.Snow ? 0.35f : 0.9f;
            for (int i = 0; i < want; i++)
            {
                _y[i] -= _speed[i] * fall * dt;
                if (_y[i] < 0f) _y[i] += Height;
                float s = Mathf.Sin(t * 0.9f + _phase[i]) * sway;
                Vector3 at = new Vector3(centre.x + _ox[i] + s, _y[i], centre.z + _oz[i] + s * 0.5f);
                _bits[i].position = at;
                _renderers[i].enabled = !RainView.Sheltered(_runner.Sim, at);   // step 6.15
                if (_mode != Mode.Snow) _bits[i].rotation = Quaternion.Euler(Mathf.Sin(t * 1.7f + _phase[i]) * 50f, (t * 40f + _phase[i] * 57f) % 360f, Mathf.Cos(t * 1.3f + _phase[i]) * 40f);
            }
        }
    }
}
