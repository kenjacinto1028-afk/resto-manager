using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Falling rain: about 350 thin light-blue streaks in a 40 x 40 metre area around where the camera looks.
    /// Only active while the game says it is raining; how many streaks show depends on how hard it rains.
    /// </summary>
    public sealed class RainView : MonoBehaviour
    {
        private const int Count = 350;
        private const float Area = 40f;
        private const float Height = 14f;

        private GameRunner _runner;
        private IsoCameraRig _rig;
        private Transform[] _streaks;
        private Renderer[] _renderers;
        private float[] _ox, _oz, _y, _speed;
        private int _shown;
        private bool _built;

        public void Bind(GameRunner runner) { _runner = runner; }

        /// <summary>Step 6.15: indoors (or under the stand's roof) nothing falls, so the close view has no rain in your face.</summary>
        internal static bool Sheltered(Simulation sim, Vector3 p)
        {
            if (sim.AtRestaurant) return p.y < 2.4f && RestaurantView.BetweenWalls(p);
            return ViewToggles.RoofOn && p.y < 2.6f && p.x > -2.4f && p.x < 2.4f && p.z > -0.7f && p.z < 3.1f;
        }

        /// <summary>Makes the streaks (hidden until it rains).</summary>
        public void Build()
        {
            if (_built) return;
            _built = true;
            Color c = new Color(0.78f, 0.88f, 1f, 0.55f);
            Material mat = PlaceholderFactory.MakeUniqueMaterial(c);
            MakeTransparent(mat);
            _streaks = new Transform[Count];
            _renderers = new Renderer[Count];
            _ox = new float[Count]; _oz = new float[Count]; _y = new float[Count]; _speed = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                GameObject s = PlaceholderFactory.Box("Rain " + i, transform, Vector3.zero, new Vector3(0.02f, 0.6f, 0.02f), c);
                Renderer r = s.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                s.transform.rotation = Quaternion.Euler(0f, 0f, 8f);   // a slight slant
                s.SetActive(false);
                _streaks[i] = s.transform;
                _renderers[i] = r;
                // fixed pseudo-random spread (no random numbers: same rain every time)
                _ox[i] = (Mathf.Repeat(i * 0.6180339f, 1f) - 0.5f) * Area;
                _oz[i] = (Mathf.Repeat(i * 0.7548777f, 1f) - 0.5f) * Area;
                _y[i] = Mathf.Repeat(i * 0.5698403f, 1f) * Height;
                _speed[i] = 14f + Mathf.Repeat(i * 0.3247179f, 1f) * 6f;
            }
        }

        /// <summary>Slightly see-through if the shader is the Standard one (it has a "_Mode" switch); otherwise stays opaque.</summary>
        private static void MakeTransparent(Material m)
        {
            if (!m.HasProperty("_Mode")) return;
            m.SetFloat("_Mode", 3f);
            m.SetFloat("_SrcBlend", 5f);   // SrcAlpha
            m.SetFloat("_DstBlend", 10f);  // OneMinusSrcAlpha
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
        }

        private void Update()
        {
            if (!_built || _runner == null || _runner.Sim == null) return;
            float k = (float)_runner.Sim.Weather.Intensity;
            int want = k < 0.02f ? 0 : Mathf.Clamp(Mathf.RoundToInt(Count * k), 1, Count);
            for (int i = 0; i < Count; i++)
            {
                bool on = i < want;
                if (_streaks[i].gameObject.activeSelf != on) _streaks[i].gameObject.SetActive(on);
            }
            if (want == 0) return;

            if (_rig == null) _rig = Object.FindFirstObjectByType<IsoCameraRig>();
            Vector3 centre = _rig != null ? _rig.Target : Vector3.zero;
            float dt = Time.deltaTime;
            for (int i = 0; i < want; i++)
            {
                _y[i] -= _speed[i] * dt;
                if (_y[i] < 0f) _y[i] += Height;
                Vector3 at = new Vector3(centre.x + _ox[i], _y[i], centre.z + _oz[i]);
                _streaks[i].position = at;
                _renderers[i].enabled = !Sheltered(_runner.Sim, at);
            }
        }
    }
}
