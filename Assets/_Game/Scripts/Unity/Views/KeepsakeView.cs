using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 1.4: the keepsakes the regulars give you when you have heard their whole story (spec 1.4 section 6, "Street").
    /// There is no decorating yet, so each one has a fixed spot at the stand: Tunde's sign above the window, Dev's mug on the counter,
    /// Pip's painting on an easel, Sal's spatula on a hook by the grill and Nina's lantern, which glows after dark.
    /// Simple placeholder shapes in the same style as <see cref="StandView"/>; nothing here changes the game.
    /// </summary>
    public sealed class KeepsakeView : MonoBehaviour
    {
        private GameRunner _runner;
        private GameObject _sign, _mug, _painting, _spatula, _lantern;
        private Light _lanternLight;
        private Renderer _lanternGlass;
        private bool _built;

        public void Bind(GameRunner runner) { _runner = runner; }

        public void Build()
        {
            if (_built) return;
            _built = true;
            Color wood = new Color(0.55f, 0.38f, 0.22f);
            Color cream = new Color(0.95f, 0.91f, 0.80f);

            // Tunde's newsstand sign: a board on two short chains above the serving window
            Transform sign = PlaceholderFactory.Group("Tunde's sign", transform, new Vector3(0f, 2.05f, 2.72f));
            if (ArtLibrary.Spawn("Own/Props/sign_tunde", sign, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Sign board", sign, Vector3.zero, new Vector3(1.5f, 0.42f, 0.06f), wood);
            PlaceholderFactory.Box("Sign letters", sign, new Vector3(0f, 0f, 0.035f), new Vector3(1.2f, 0.16f, 0.02f), cream);
            PlaceholderFactory.Box("Sign chain L", sign, new Vector3(-0.6f, 0.3f, 0f), new Vector3(0.03f, 0.2f, 0.03f), new Color(0.3f, 0.3f, 0.32f));
            PlaceholderFactory.Box("Sign chain R", sign, new Vector3(0.6f, 0.3f, 0f), new Vector3(0.03f, 0.2f, 0.03f), new Color(0.3f, 0.3f, 0.32f));
            }
            _sign = sign.gameObject;

            // Dev's lucky mug on the counter top
            Transform mug = PlaceholderFactory.Group("Dev's mug", transform, new Vector3(-1.45f, 1.15f, 2.3f));
            if (ArtLibrary.Spawn("Own/Props/mug_dev", mug, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Cylinder("Mug body", mug, new Vector3(0f, 0.08f, 0f), 0.08f, 0.16f, new Color(0.25f, 0.45f, 0.75f));
            PlaceholderFactory.Box("Mug handle", mug, new Vector3(0.1f, 0.08f, 0f), new Vector3(0.05f, 0.09f, 0.02f), new Color(0.25f, 0.45f, 0.75f));
            }
            _mug = mug.gameObject;

            // Pip's painting: an easel with a sunset canvas, beside the stand
            Transform easel = PlaceholderFactory.Group("Pip's easel", transform, new Vector3(-3.2f, 0f, 3.2f));
            if (ArtLibrary.Spawn("Own/Props/easel_pip", easel, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Easel leg L", easel, new Vector3(-0.32f, 0.6f, 0f), new Vector3(0.05f, 1.2f, 0.05f), wood);
            PlaceholderFactory.Box("Easel leg R", easel, new Vector3(0.32f, 0.6f, 0f), new Vector3(0.05f, 1.2f, 0.05f), wood);
            PlaceholderFactory.Box("Easel back leg", easel, new Vector3(0f, 0.55f, -0.3f), new Vector3(0.05f, 1.1f, 0.05f), wood);
            PlaceholderFactory.Box("Canvas", easel, new Vector3(0f, 0.95f, 0.05f), new Vector3(0.8f, 0.6f, 0.04f), cream);
            PlaceholderFactory.Box("Painted sky", easel, new Vector3(0f, 1.02f, 0.075f), new Vector3(0.7f, 0.36f, 0.01f), new Color(0.95f, 0.55f, 0.30f));
            PlaceholderFactory.Box("Painted stand", easel, new Vector3(0f, 0.82f, 0.08f), new Vector3(0.4f, 0.12f, 0.01f), new Color(0.80f, 0.22f, 0.18f));
            }
            easel.rotation = Quaternion.Euler(0f, 20f, 0f);
            _painting = easel.gameObject;

            // Sal's old spatula on a hook on the back wall next to the grill
            Transform spat = PlaceholderFactory.Group("Sal's spatula", transform, new Vector3(-0.35f, 1.55f, -0.44f));
            if (ArtLibrary.Spawn("Own/Props/spatula_sal", spat, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Hook", spat, new Vector3(0f, 0.2f, 0f), new Vector3(0.04f, 0.04f, 0.06f), new Color(0.3f, 0.3f, 0.32f));
            PlaceholderFactory.Box("Spatula handle", spat, new Vector3(0f, 0.02f, 0.03f), new Vector3(0.04f, 0.34f, 0.02f), new Color(0.35f, 0.2f, 0.1f));
            PlaceholderFactory.Box("Spatula head", spat, new Vector3(0f, -0.2f, 0.03f), new Vector3(0.14f, 0.14f, 0.015f), new Color(0.72f, 0.74f, 0.78f));
            }
            _spatula = spat.gameObject;

            // Nina's lantern on the counter: glows after dark
            Transform lan = PlaceholderFactory.Group("Nina's lantern", transform, new Vector3(1.45f, 1.15f, 2.3f));
            if (ArtLibrary.Spawn("Own/Props/lantern_nina", lan, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Lantern base", lan, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.04f, 0.18f), new Color(0.25f, 0.25f, 0.28f));
            GameObject glass = PlaceholderFactory.Cylinder("Lantern glass", lan, new Vector3(0f, 0.15f, 0f), 0.08f, 0.2f, new Color(1f, 0.85f, 0.5f));
            PlaceholderFactory.Box("Lantern top", lan, new Vector3(0f, 0.28f, 0f), new Vector3(0.18f, 0.04f, 0.18f), new Color(0.25f, 0.25f, 0.28f));
            _lanternGlass = glass.GetComponent<Renderer>();
            }
            GameObject lightGo = new GameObject("Lantern light");
            lightGo.transform.SetParent(lan, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            _lanternLight = lightGo.AddComponent<Light>();
            _lanternLight.type = LightType.Point;
            _lanternLight.color = new Color(1f, 0.8f, 0.45f);
            _lanternLight.range = 3.2f;
            _lanternLight.intensity = 0f;
            _lanternLight.shadows = LightShadows.None;
            _lantern = lan.gameObject;

            _sign.SetActive(false); _mug.SetActive(false); _painting.SetActive(false); _spatula.SetActive(false); _lantern.SetActive(false);
        }

        private void Update()
        {
            if (!_built || _runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            SetOn(_sign, sim.HasKeepsake("okafor"));
            SetOn(_mug, sim.HasKeepsake("dev"));
            SetOn(_painting, sim.HasKeepsake("pip"));
            SetOn(_spatula, sim.HasKeepsake("sal"));
            bool lan = sim.HasKeepsake("nina");
            SetOn(_lantern, lan);
            if (lan)
            {
                double h = sim.Clock.Hour;
                bool dark = h >= 19.0 || h < 6.5;
                float want = dark ? 1.4f : 0f;
                _lanternLight.intensity = Mathf.MoveTowards(_lanternLight.intensity, want, Time.deltaTime * 2f);
                if (_lanternGlass != null) PlaceholderFactory.ApplyColor(_lanternGlass.material, dark ? new Color(1f, 0.92f, 0.6f) : new Color(0.85f, 0.7f, 0.45f));
            }
        }

        private static void SetOn(GameObject g, bool on)
        {
            if (g.activeSelf != on) g.SetActive(on);
        }
    }
}
