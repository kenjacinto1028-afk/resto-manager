using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Photo mode (step 1.4, spec docs/specs/1.4-scrapbook-photo.md section 6). Press P (or the camera button in the dock):
    /// the game pauses, all UI hides except a slim bar, the camera becomes free (see <see cref="IsoCameraRig"/>), filters 1-5 change
    /// the look, Space or "Take photo" saves a PNG. The game itself (Core) only keeps the record of each photo.
    /// Pictures go to the game's own Photos folder; a copy is tried in the computer's Pictures folder, quietly.
    /// </summary>
    public sealed class PhotoMode : MonoBehaviour
    {
        public static PhotoMode Instance { get; private set; }
        public static bool Active { get { return Instance != null && Instance._active; } }

        private GameRunner _runner;
        private IsoCameraRig _rig;
        private bool _active;
        private bool _busy;
        private bool _prevPaused;
        private int _prevSpeed;
        private int _filter;
        private int _generation = -1;
        private bool _wasUnlocked;

        public int FilterIndex { get { return _filter; } }
        public bool Busy { get { return _busy; } }

        public void Bind(GameRunner runner, IsoCameraRig rig)
        {
            _runner = runner;
            _rig = rig;
        }

        private void Awake() { Instance = this; }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>The dock button and the P key use this: photo mode can start while the stand is open and nothing is waiting for an answer.</summary>
        public bool CanEnter
        {
            get
            {
                Simulation sim = _runner != null ? _runner.Sim : null;
                UiRoot ui = UiRoot.Instance;
                return sim != null && _rig != null && ui != null && ui.Active && !_active && sim.PhotoModeUnlocked && sim.Phase == DayPhase.Open && !sim.Asking;
            }
        }

        private void Update()
        {
            Simulation sim = _runner != null ? _runner.Sim : null;
            if (sim == null || _runner.InMenu) return;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                _wasUnlocked = sim.PhotoModeUnlocked;   // a loaded game that is already unlocked says nothing
            }
            else if (!_wasUnlocked && sim.PhotoModeUnlocked)
            {
                _wasUnlocked = true;
                _runner.AddToast("Photo mode is open! Press P to take pictures, or look in Guests, Photo.");
            }
        }

        public void Toggle()
        {
            if (_active) Exit();
            else Enter();
        }

        public void Enter()
        {
            if (!CanEnter) return;
            UiRoot ui = UiRoot.Instance;
            _prevPaused = _runner.Paused;
            _prevSpeed = _runner.SpeedIndex;
            _runner.Paused = true;
            ui.Windows.ForceClose();
            ui.CardGuestId = -1;
            _rig.BeginPhotoMode();
            _active = true;
            ui.SetPhotoUi(true);
            ui.Photo.SetFilter(_filter);
        }

        public void Exit()
        {
            if (!_active) return;
            _active = false;
            if (_rig != null) _rig.EndPhotoMode();
            UiRoot ui = UiRoot.Instance;
            if (ui != null) ui.SetPhotoUi(false);
            if (_runner != null)
            {
                _runner.SpeedIndex = _prevSpeed;
                _runner.Paused = _prevPaused;
            }
            UiRoot.MarkDirty();
        }

        public void SetFilter(int index)
        {
            _filter = Mathf.Clamp(index, 0, PhotoFilters.Ids.Length - 1);
            UiRoot ui = UiRoot.Instance;
            if (ui != null && ui.Photo != null) ui.Photo.SetFilter(_filter);
        }

        /// <summary>Photo mode keys: 1-5 filters, Space / Enter takes the picture, Esc leaves. Camera keys come through InputRouter.</summary>
        public void HandleKey(Event e)
        {
            if (e.type != EventType.KeyDown) return;
            switch (e.keyCode == KeyCode.Space ? KeyCode.Space : KeyBinds.Canon(e.keyCode, KeyAction.Photo))   // Space always takes the photo
            {
                case KeyCode.Escape: case KeyCode.P: Exit(); e.Use(); break;
                case KeyCode.Space: case KeyCode.Return: case KeyCode.KeypadEnter: TakePhoto(); e.Use(); break;
                case KeyCode.Alpha1: case KeyCode.Keypad1: SetFilter(0); e.Use(); break;
                case KeyCode.Alpha2: case KeyCode.Keypad2: SetFilter(1); e.Use(); break;
                case KeyCode.Alpha3: case KeyCode.Keypad3: SetFilter(2); e.Use(); break;
                case KeyCode.Alpha4: case KeyCode.Keypad4: SetFilter(3); e.Use(); break;
                case KeyCode.Alpha5: case KeyCode.Keypad5: SetFilter(4); e.Use(); break;
            }
        }

        public void TakePhoto()
        {
            if (!_active || _busy) return;
            StartCoroutine(CaptureRoutine());
        }

        private IEnumerator CaptureRoutine()
        {
            _busy = true;
            UiRoot ui = UiRoot.Instance;
            Simulation sim = _runner.Sim;
            string filter = PhotoFilters.Ids[_filter];
            int day = sim.Day;
            int minute = (int)Math.Floor(sim.Clock.Minute) % (24 * 60);

            Texture2D shot = null;
            ui.Photo.HideForCapture(true);
            try
            {
                yield return null;                          // let the panel draw once without the bar
                yield return new WaitForEndOfFrame();
                shot = ScreenCapture.CaptureScreenshotAsTexture();
            }
            finally
            {
                ui.Photo.HideForCapture(false);
                if (shot == null) _busy = false;
            }

            string error = null;
            string file = null;
            if (shot == null) error = "Could not take the picture.";
            else
            {
                Texture2D result = null;
                try
                {
                    result = PhotoFilters.Apply(shot, filter, day);
                    byte[] png = result.EncodeToPNG();
                    Directory.CreateDirectory(PhotoStore.Folder);
                    string stamp = "photo_day" + day + "_" + (minute / 60).ToString("00") + (minute % 60).ToString("00") + "_";
                    int k = 0;
                    while (File.Exists(Path.Combine(PhotoStore.Folder, stamp + k + ".png"))) k++;
                    file = stamp + k + ".png";
                    File.WriteAllBytes(Path.Combine(PhotoStore.Folder, file), png);
                    CopyToPictures(file, png);
                }
                catch (Exception ex)
                {
                    error = "Could not save the picture. " + ex.Message;
                    file = null;
                }
                if (result != null && result != shot) Destroy(result);
                Destroy(shot);
            }

            if (file != null)
            {
                sim.AddPhoto(file, filter);
                if (AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
                ui.Photo.Flash("Saved to Scrapbook");
            }
            else ui.Photo.Flash(error ?? "Could not save the picture.");
            _busy = false;
        }

        /// <summary>A second copy in Pictures/Isometric Cafe. Any problem is ignored on purpose.</summary>
        private static void CopyToPictures(string file, byte[] png)
        {
            try
            {
                string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (string.IsNullOrEmpty(pictures)) return;
                string dir = Path.Combine(pictures, "Isometric Cafe");
                Directory.CreateDirectory(dir);
                string name = file;
                for (int k = 1; File.Exists(Path.Combine(dir, name)); k++) name = Path.GetFileNameWithoutExtension(file) + "_" + k + Path.GetExtension(file);
                File.WriteAllBytes(Path.Combine(dir, name), png);
            }
            catch (Exception) { }
        }
    }
}
