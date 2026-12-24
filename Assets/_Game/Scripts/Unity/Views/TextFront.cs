using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>Hides a sign's text while the camera is behind it: 3D text shows through walls, and from behind it reads backwards.</summary>
    public sealed class TextFront : MonoBehaviour
    {
        private Renderer _text;

        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (_text == null) _text = GetComponent<Renderer>();
            if (cam == null || _text == null) return;
            bool front = Vector3.Dot(transform.forward, transform.position - cam.transform.position) > 0f;   // text is read along its forward direction
            if (_text.enabled != front) _text.enabled = front;
        }
    }
}
