using System;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// The fixed isometric camera: orthographic, looking down at 30 degrees, turned 225 degrees (seen from the street side).
    /// Mouse wheel zooms, arrow keys / WASD pan, Q and E turn the view by 90 degrees,
    /// right-mouse drag also pans. Input comes from <see cref="InputRouter"/> (IMGUI events), so it
    /// works with any input backend.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsoCameraRig : MonoBehaviour
    {
        public float Pitch = 30f;
        public float Yaw = 225f;   // looks from the street side (matches the preview)
        public float Distance = 40f;
        public float MinZoom = 3f;
        public float MaxZoom = 20f;
        public float PanSpeed = 8f;

        private Camera _cam;
        private Vector3 _target = new Vector3(1.5f, 0f, 4.5f);
        private float _targetYaw;
        private float _zoom = 9f;

        // ---- photo mode (step 1.4): free camera, closer zoom, tilt and smooth turning; the old view comes back on exit ----
        public const float PhotoMinZoom = 1.2f;
        public const float PhotoMinPitch = 8f;      // low, almost street level
        public const float PhotoMaxPitch = 85f;     // nearly top-down
        private bool _photo;
        private Vector3 _savedTarget;
        private float _savedZoom, _savedYaw, _savedTargetYaw, _savedPitch;

        public bool PhotoMode { get { return _photo; } }

        // ---- step 6.11: follow a guest: the view glides after them until the player pans (or something else takes the camera) ----
        private const float FollowRate = 6f;   // per second, unscaled time
        private Func<Vector3?> _follow;

        public bool Following { get { return _follow != null; } }

        public void Follow(Func<Vector3?> where)
        {
            if (_photo) return;
            LookHome();   // not from the truck scene
            _follow = where;
        }

        /// <summary>The camera stays where it is.</summary>
        public void StopFollow() { _follow = null; }

        public void BeginPhotoMode()
        {
            if (_photo) return;
            StopFollow();
            _photo = true;
            _savedTarget = _target; _savedZoom = _zoom; _savedYaw = Yaw; _savedTargetYaw = _targetYaw; _savedPitch = Pitch;
            _targetYaw = Yaw;
        }

        public void EndPhotoMode()
        {
            if (!_photo) return;
            _photo = false;
            _target = _savedTarget; _zoom = _savedZoom; Yaw = _savedYaw; _targetYaw = _savedTargetYaw; Pitch = _savedPitch;
            Apply();
        }

        // ---- step 4.1: watching the food truck: the view jumps to the truck scene and comes back to where it was ----
        private Vector3 _area = Vector3.zero;   // the middle of the part of the world the pan limits belong to
        private Vector3 _homeTarget;
        private float _homeZoom, _homeYaw;
        private bool _away;

        public bool Away { get { return _away; } }

        public void LookAway(Vector3 area, Vector3 target, float zoom)
        {
            if (_photo) return;
            StopFollow();
            if (!_away) { _homeTarget = _target; _homeZoom = _zoom; _homeYaw = _targetYaw; }
            _away = true;
            _area = new Vector3(area.x, 0f, 0f);
            _target = target; _zoom = zoom;
            Apply();
        }

        public void LookHome()
        {
            if (!_away || _photo) return;
            _away = false;
            _area = Vector3.zero;
            _target = _homeTarget; _zoom = _homeZoom; _targetYaw = _homeYaw; Yaw = _homeYaw;
            Apply();
        }

        /// <summary>The ground point the camera looks at (the rain follows it).</summary>
        public Vector3 Target { get { return _target; } }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 200f;
            _targetYaw = Yaw;
            Apply();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) InputRouter.ReleaseAll();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // zoom with the mouse wheel
            if (Mathf.Abs(InputRouter.ScrollDelta) > 0.001f)
            {
                _zoom = Mathf.Clamp(_zoom * (1f + Mathf.Sign(InputRouter.ScrollDelta) * 0.1f), _photo ? PhotoMinZoom : MinZoom, MaxZoom);
                InputRouter.ScrollDelta = 0f;
            }

            // pan along the ground, relative to where the camera is turned
            Vector3 right = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
            Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            Vector3 move = Vector3.zero;
            if (InputRouter.IsHeld(KeyCode.LeftArrow) || InputRouter.IsHeld(KeyCode.A)) move -= right;
            if (InputRouter.IsHeld(KeyCode.RightArrow) || InputRouter.IsHeld(KeyCode.D)) move += right;
            if (InputRouter.IsHeld(KeyCode.UpArrow) || InputRouter.IsHeld(KeyCode.W)) move += fwd;
            if (InputRouter.IsHeld(KeyCode.DownArrow) || InputRouter.IsHeld(KeyCode.S)) move -= fwd;
            if (move.sqrMagnitude > 0.0001f) _target += move.normalized * (PanSpeed * (_zoom / 9f) * dt);

            Vector2 drag = InputRouter.DragDelta;
            if (move.sqrMagnitude > 0.0001f || drag.sqrMagnitude > 0f) StopFollow();   // step 6.11: panning takes over
            if (_photo)
            {
                // photo mode: right-drag turns and tilts, Q/E turn smoothly, R/F tilt
                if (drag.sqrMagnitude > 0f)
                {
                    _targetYaw += drag.x * 0.25f;
                    Pitch = Mathf.Clamp(Pitch + drag.y * 0.2f, PhotoMinPitch, PhotoMaxPitch);
                    InputRouter.DragDelta = Vector2.zero;
                }
                if (InputRouter.IsHeld(KeyCode.Q)) _targetYaw -= 70f * dt;
                if (InputRouter.IsHeld(KeyCode.E)) _targetYaw += 70f * dt;
                if (InputRouter.IsHeld(KeyCode.R)) Pitch = Mathf.Clamp(Pitch + 40f * dt, PhotoMinPitch, PhotoMaxPitch);
                if (InputRouter.IsHeld(KeyCode.F)) Pitch = Mathf.Clamp(Pitch - 40f * dt, PhotoMinPitch, PhotoMaxPitch);
                Yaw = Mathf.LerpAngle(Yaw, _targetYaw, Mathf.Clamp01(dt * 12f));
                _target.x = Mathf.Clamp(_target.x, _area.x - 30f, _area.x + 30f);
                _target.z = Mathf.Clamp(_target.z, -20f, 30f);
                Apply();
                return;
            }
            if (drag.sqrMagnitude > 0f)
            {
                float worldPerPixel = (_zoom * 2f) / Mathf.Max(1, Screen.height);
                _target += (-right * drag.x + fwd * drag.y * 1.4f) * worldPerPixel;
                InputRouter.DragDelta = Vector2.zero;
            }

            // turn by 90 degrees with Q and E (one press = one turn)
            if (_turnCooldown > 0f) _turnCooldown -= dt;
            if (_turnCooldown <= 0f)
            {
                if (InputRouter.IsHeld(KeyCode.Q)) { _targetYaw -= 90f; _turnCooldown = 0.35f; }
                else if (InputRouter.IsHeld(KeyCode.E)) { _targetYaw += 90f; _turnCooldown = 0.35f; }
            }
            Yaw = Mathf.LerpAngle(Yaw, _targetYaw, Mathf.Clamp01(dt * 8f));

            if (_follow != null)   // step 6.11
            {
                Vector3? at = _follow();
                if (at.HasValue) _target = Vector3.Lerp(_target, new Vector3(at.Value.x, 0f, at.Value.z), 1f - Mathf.Exp(-FollowRate * dt));
            }

            _target.x = Mathf.Clamp(_target.x, _area.x - 30f, _area.x + 30f);
            _target.z = Mathf.Clamp(_target.z, -20f, 30f);
            Apply();
        }

        private float _turnCooldown;

        private void Apply()
        {
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.rotation = rot;
            transform.position = _target - (rot * Vector3.forward) * Distance;
            _cam.orthographicSize = _zoom;
        }
    }
}
