using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// The finishing touch on the 3D picture (Resources/Shaders/CafeLook.shader): a soft glow around lamps after dark, a little more colour and contrast,
    /// slightly darker corners, and smooth edges. It sits on the camera; <see cref="DayNightLight"/> says how dark it is. Windows and text are not touched.
    /// If the shader is missing or the graphics card cannot run it, the plain picture is shown. Off for good: PlayerPrefs "picture_look" = 0.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PictureLook : MonoBehaviour
    {
        private Material _mat;
        private float _night, _golden;

        private void Awake()
        {
            Comfort.ApplyPicture();
            GetComponent<Camera>().allowMSAA = true;
            Shader s = PlayerPrefs.GetInt("picture_look", 1) == 0 ? null : Resources.Load<Shader>("Shaders/CafeLook");
            if (s != null && s.isSupported) _mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            if (_mat == null || _mat.passCount < 3) { _mat = null; enabled = false; }
        }

        /// <summary>night: 0 by day, 1 while the lamps are on. golden: 1 around sunrise and sunset.</summary>
        public void Set(float night, float golden) { _night = night; _golden = golden; }

        private void OnDestroy() { if (_mat != null) Destroy(_mat); }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_mat == null || Comfort.Picture == 0) { Graphics.Blit(src, dst); return; }
            int w = Mathf.Max(8, src.width / 4), h = Mathf.Max(8, src.height / 4);
            RenderTexture a = RenderTexture.GetTemporary(w, h, 0, src.format), b = RenderTexture.GetTemporary(w, h, 0, src.format);
            a.filterMode = b.filterMode = FilterMode.Bilinear;
            _mat.SetFloat("_From", Mathf.Lerp(0.93f, 0.62f, _night));
            Graphics.Blit(src, a, _mat, 0);
            for (int i = 0; i < 3; i++)   // three rounds, each wider
            {
                float wide = 1f + i * 1.3f;
                _mat.SetVector("_Step", new Vector4(wide / w, 0f, 0f, 0f));
                Graphics.Blit(a, b, _mat, 1);
                _mat.SetVector("_Step", new Vector4(0f, wide / h, 0f, 0f));
                Graphics.Blit(b, a, _mat, 1);
            }
            _mat.SetTexture("_GlowTex", a);
            _mat.SetVector("_Look", new Vector4(Mathf.Lerp(0.10f, 0.60f, _night), 1.10f, 0.22f, Mathf.Lerp(0.10f, 0.24f, _night)));
            _mat.SetVector("_Warm", Vector4.Lerp(new Vector4(1f, 1f, 1f, 1f), new Vector4(1.03f, 0.985f, 0.94f, 1f), _golden));
            Graphics.Blit(src, dst, _mat, 2);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
        }
    }
}
