using System;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The free camera (step 6.15): perspective, looking at a point on the ground. From far it has a narrow lens (looks isometric),
    /// close up a wide one (you stand there), see <see cref="CameraLens"/>. Q and E turn it, R and F raise and lower it, the wheel
    /// zooms (towards the mouse), arrow keys / WASD and right-drag pan, middle-drag turns and tilts, Home brings the normal view back.
    /// Input comes from <see cref="InputRouter"/> (IMGUI events), so it works with any input backend.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsoCameraRig : MonoBehaviour
    {
        public float Pitch = StartPitch;
        public float Yaw = StartYaw;   // looks from the street side (matches the preview)
        public float PanSpeed = 8f;

        private const float StartPitch = 30f, StartYaw = 225f, StartZoom = 9f;
        private const float TurnSpeed = 90f, TiltSpeed = 45f;     // degrees per second
        private const float Ease = 12f, WheelStep = 1.15f;
        private static readonly Vector3 StartTarget = new Vector3(1.5f, 0f, 4.5f);

        private Camera _cam;
        private Vector3 _target = StartTarget;
        private float _targetYaw, _targetPitch;                   // Yaw and Pitch chase these
        private float _zoom = StartZoom, _targetZoom = StartZoom;
        private bool _toPointer;                                  // zooming in with the wheel: towards the mouse
        private Vector2 _pointer;

        // ---- photo mode (step 1.4): right-drag turns too; the old view comes back on exit ----
        private bool _photo;
        private Vector3 _savedTarget;
        private float _savedZoom, _savedYaw, _savedPitch;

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

        /// <summary>Stop easing: be where the view was heading.</summary>
        private void Settle()
        {
            Yaw = _targetYaw; Pitch = _targetPitch; _zoom = _targetZoom;
            _toPointer = false;
        }

        public void BeginPhotoMode()
        {
            if (_photo) return;
            StopFollow();
            Settle();
            _photo = true;
            _savedTarget = _target; _savedZoom = _zoom; _savedYaw = Yaw; _savedPitch = Pitch;
        }

        public void EndPhotoMode()
        {
            if (!_photo) return;
            _photo = false;
            _target = _savedTarget; _targetZoom = _savedZoom; _targetYaw = _savedYaw; _targetPitch = _savedPitch;
            Settle();
            Apply();
        }

        // ---- step 4.1: watching the food truck: the view jumps to the truck scene and comes back to where it was ----
        private Vector3 _area = Vector3.zero;   // the middle of the part of the world the pan limits belong to
        private Vector3 _homeTarget, _awayTarget;
        private float _homeZoom, _homeYaw, _homePitch, _awayZoom;
        private bool _away;

        /// <summary>The view is away from home and in this part of the world (a rush hour looks away too, but stays at your place).</summary>
        public bool AwayAt(Vector3 area) { return _away && Mathf.Approximately(_area.x, area.x); }

        public void LookAway(Vector3 area, Vector3 target, float zoom)
        {
            if (_photo) return;
            StopFollow();
            Settle();
            if (!_away) { _homeTarget = _target; _homeZoom = _zoom; _homeYaw = Yaw; _homePitch = Pitch; }
            _away = true;
            _area = new Vector3(area.x, 0f, 0f);
            _target = _awayTarget = target; _zoom = _targetZoom = _awayZoom = zoom;
            Apply();
        }

        public void LookHome()
        {
            if (!_away || _photo) return;
            _away = false;
            _area = Vector3.zero;
            _target = _homeTarget; _targetZoom = _homeZoom; _targetYaw = _homeYaw; _targetPitch = _homePitch;
            Settle();
            Apply();
        }

        // ---- step 10.1: the start menu drives the camera, the player's input does nothing ----
        private bool _cinema;

        public void BeginCinema()
        {
            EndPhotoMode();
            StopFollow();
            LookHome();
            InputRouter.ReleaseAll();
            _cinema = true;
        }

        public void Cinema(Vector3 target, float yaw, float pitch, float zoom)
        {
            if (!_cinema) return;
            _target = target;
            Yaw = _targetYaw = yaw;
            Pitch = _targetPitch = pitch;
            _zoom = _targetZoom = zoom;
            _toPointer = false;
            Apply();
        }

        /// <summary>Back to the start view, at once.</summary>
        public void EndCinema()
        {
            if (!_cinema) return;
            _cinema = false;
            _away = false;
            _area = Vector3.zero;
            _target = StartTarget;
            Yaw = _targetYaw = StartYaw;
            Pitch = _targetPitch = StartPitch;
            _zoom = _targetZoom = StartZoom;
            _toPointer = false;
            InputRouter.ReleaseAll();
            Apply();
        }

        /// <summary>The ground point the camera looks at (the rain follows it).</summary>
        public Vector3 Target { get { return _target; } }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = false;
            _targetYaw = Yaw;
            _targetPitch = Pitch;
            Apply();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) InputRouter.ReleaseAll();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_cinema)
            {
                InputRouter.ScrollDelta = 0f;
                InputRouter.DragDelta = InputRouter.TurnDelta = Vector2.zero;
                Apply();
                return;
            }

            // zoom with the mouse wheel
            if (Mathf.Abs(InputRouter.ScrollDelta) > 0.001f)
            {
                bool closer = InputRouter.ScrollDelta < 0f;
                _targetZoom = Mathf.Clamp(closer ? _targetZoom / WheelStep : _targetZoom * WheelStep, (float)CameraLens.MinZoom, (float)CameraLens.MaxZoom);
                _toPointer = closer;
                _pointer = InputRouter.ScrollPointer;
                InputRouter.ScrollDelta = 0f;
            }

            // pan along the ground, relative to where the camera is turned
            Vector3 right = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;
            Vector3 fwd = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            Vector3 move = Vector3.zero;
            if (InputRouter.IsHeld(KeyCode.LeftArrow) || InputRouter.IsHeld(KeyBinds.Key(KeyAction.Left))) move -= right;
            if (InputRouter.IsHeld(KeyCode.RightArrow) || InputRouter.IsHeld(KeyBinds.Key(KeyAction.Right))) move += right;
            if (InputRouter.IsHeld(KeyCode.UpArrow) || InputRouter.IsHeld(KeyBinds.Key(KeyAction.Forward))) move += fwd;
            if (InputRouter.IsHeld(KeyCode.DownArrow) || InputRouter.IsHeld(KeyBinds.Key(KeyAction.Back))) move -= fwd;
            if (move.sqrMagnitude > 0.0001f) _target += move.normalized * (PanSpeed * (Mathf.Max(_zoom, 2f) / 9f) * dt);

            // right-drag pans (in photo mode it turns), middle-drag turns and tilts
            Vector2 drag = InputRouter.DragDelta, turn = InputRouter.TurnDelta;
            InputRouter.DragDelta = InputRouter.TurnDelta = Vector2.zero;
            if (_photo) { turn += drag; drag = Vector2.zero; }
            if (move.sqrMagnitude > 0.0001f || drag.sqrMagnitude > 0f) StopFollow();   // step 6.11: panning takes over
            if (drag.sqrMagnitude > 0f)
            {
                // the ground stays under the pointer (seen at a low angle, one pixel is more metres away from you)
                float worldPerPixel = Mathf.Max(_zoom, 1f) * 2f / Mathf.Max(1, Screen.height);
                _target += (-right * drag.x + fwd * (drag.y / Mathf.Max(Mathf.Sin(Pitch * Mathf.Deg2Rad), 0.35f))) * worldPerPixel;
            }

            // Q and E turn, R and F tilt, as long as they are held
            _targetYaw += turn.x * 0.25f;
            _targetPitch += turn.y * 0.2f;
            if (InputRouter.IsHeld(KeyBinds.Key(KeyAction.TurnLeft))) _targetYaw -= TurnSpeed * dt;
            if (InputRouter.IsHeld(KeyBinds.Key(KeyAction.TurnRight))) _targetYaw += TurnSpeed * dt;
            if (InputRouter.IsHeld(KeyBinds.Key(KeyAction.TiltUp))) _targetPitch += TiltSpeed * dt;
            if (InputRouter.IsHeld(KeyBinds.Key(KeyAction.TiltDown))) _targetPitch -= TiltSpeed * dt;
            _targetPitch = Mathf.Clamp(_targetPitch, (float)CameraLens.MinPitch, (float)CameraLens.MaxPitch);
            if (InputRouter.IsHeld(KeyBinds.Key(KeyAction.Home))) GoHome();

            float k = 1f - Mathf.Exp(-Ease * dt);
            Yaw = Mathf.Lerp(Yaw, _targetYaw, k);   // a plain Lerp: the two never differ by a whole turn the short way round
            Pitch = Mathf.Lerp(Pitch, _targetPitch, k);
            EaseZoom(k);

            if (_follow != null)   // step 6.11
            {
                Vector3? at = _follow();
                if (at.HasValue) _target = Vector3.Lerp(_target, new Vector3(at.Value.x, 0f, at.Value.z), 1f - Mathf.Exp(-FollowRate * dt));
            }

            _target.x = Mathf.Clamp(_target.x, _area.x - 30f, _area.x + 30f);
            _target.z = Mathf.Clamp(_target.z, -14f, 28f);   // step 12.7: the town ends some way beyond this
            Apply();
        }

        /// <summary>The Home key: the normal angle, tilt, zoom and middle.</summary>
        private void GoHome()
        {
            StopFollow();
            _targetYaw = Yaw + Mathf.DeltaAngle(Yaw, StartYaw);
            _targetPitch = StartPitch;
            _targetZoom = _away ? _awayZoom : StartZoom;
            _target = _away ? _awayTarget : StartTarget;
            _toPointer = false;
        }

        private void EaseZoom(float k)
        {
            float before = _zoom;
            if (Mathf.Abs(_targetZoom - _zoom) < 0.001f) _zoom = _targetZoom;
            else _zoom *= Mathf.Pow(_targetZoom / _zoom, k);
            if (!_toPointer || _follow != null || _zoom >= before) return;
            // keep what is under the pointer where it is
            Ray ray = _cam.ScreenPointToRay(new Vector3(_pointer.x, Screen.height - _pointer.y, 0f));
            if (ray.direction.y > -0.01f) return;
            Vector3 offset = ray.GetPoint(((float)CameraLens.LookHeight(before) - ray.origin.y) / ray.direction.y) - _target;
            offset.y = 0f;
            float far = 4f * before;
            if (offset.sqrMagnitude > far * far) offset = offset.normalized * far;
            _target += offset * (1f - _zoom / before);
        }

        private void Apply()
        {
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float distance = (float)CameraLens.Distance(_zoom);
            transform.rotation = rot;
            transform.position = _target + Vector3.up * (float)CameraLens.LookHeight(_zoom) - (rot * Vector3.forward) * distance;
            _cam.fieldOfView = (float)CameraLens.Fov(_zoom);
            _cam.nearClipPlane = Mathf.Clamp(distance * 0.02f, 0.05f, 1f);
            _cam.farClipPlane = distance + 150f;
            QualitySettings.shadowDistance = distance + 45f;
            // fog in the sky colour, so the edge of the ground never shows at a low angle
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = _cam.backgroundColor;
            RenderSettings.fogStartDistance = distance + 30f;
            RenderSettings.fogEndDistance = distance + 65f;
        }
    }
}
