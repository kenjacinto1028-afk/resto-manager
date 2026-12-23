using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The only UI in photo mode (step 1.4): a slim bar at the bottom with the filter buttons, "Take photo" and "Exit", plus the live
    /// filter preview (a screen tint or the polaroid border), a white flash and a short "Saved to Scrapbook" line.
    /// All of it is hidden for the one frame in which the picture is taken.
    /// </summary>
    public sealed class PhotoBar
    {
        private readonly UiRoot _ui;
        private readonly UiCtx _ctx;
        private readonly VisualElement _layer;
        private readonly VisualElement _bar;
        private readonly VisualElement _tint;
        private readonly VisualElement _frame;
        private readonly VisualElement _flash;
        private readonly Label _message;
        private readonly Label _frameLabel;
        private float _flashUntil;
        private float _messageUntil;

        public PhotoBar(UiRoot ui, VisualElement layer)
        {
            _ui = ui;
            _layer = layer;
            _ctx = new UiCtx(ui.Runner, ui);

            _tint = Ui.El("photo-tint");
            _tint.pickingMode = PickingMode.Ignore;
            layer.Add(_tint);

            _frame = Ui.El("photo-frame");
            _frame.pickingMode = PickingMode.Ignore;
            _frameLabel = Ui.Bold(Ui.Text("", "photo-frame-label"));
            _frameLabel.pickingMode = PickingMode.Ignore;
            _frame.Add(_frameLabel);
            layer.Add(_frame);

            _flash = Ui.El("photo-flash");
            _flash.pickingMode = PickingMode.Ignore;
            _flash.style.opacity = 0f;
            layer.Add(_flash);

            _message = Ui.Bold(Ui.Text("", "photo-message"));
            _message.pickingMode = PickingMode.Ignore;
            _message.style.display = DisplayStyle.None;
            layer.Add(_message);

            _bar = Ui.Row("photo-bar");
            Label cam = Ui.BoldText("Photo mode", "t-big");
            cam.style.marginRight = 12;
            _bar.Add(cam);
            _bar.Add(Ui.Segmented(_ctx, PhotoFilters.Names, i => PhotoMode.Instance != null && PhotoMode.Instance.FilterIndex == i,
                i => { if (PhotoMode.Instance != null) PhotoMode.Instance.SetFilter(i); }, true));
            VisualElement hint = Ui.Col("grow");
            hint.style.marginLeft = 14;
            hint.Add(Ui.Text("WASD / arrows move, wheel zooms, Q / E turn, R / F tilt, right-drag turns, Home resets", "t-small", "t-soft", "t-wrap"));
            hint.Add(Ui.Text("Keys 1-5 pick the filter. Space takes the photo. Esc leaves.", "t-small", "t-soft", "t-wrap"));
            _bar.Add(hint);
            Button take = Ui.Btn("Take photo", () => { if (PhotoMode.Instance != null) PhotoMode.Instance.TakePhoto(); }, "primary", "camera");
            take.style.marginLeft = 10;
            _bar.Add(take);
            Button exit = Ui.Btn("Exit", () => { if (PhotoMode.Instance != null) PhotoMode.Instance.Exit(); }, "", "close");
            exit.style.marginLeft = 8;
            _bar.Add(exit);
            Tooltip.Add(take, "Save a picture of what you see (Space). It goes to Guests, Scrapbook, Photos.");
            layer.Add(_bar);
            _ctx.Refresh();
        }

        /// <summary>Preview of the chosen filter: a colour wash, or the white border with the day for the polaroid.</summary>
        public void SetFilter(int index)
        {
            string id = PhotoFilters.Ids[Mathf.Clamp(index, 0, PhotoFilters.Ids.Length - 1)];
            Color tint = new Color(0f, 0f, 0f, 0f);
            if (id == "warm") tint = new Color(1f, 0.62f, 0.2f, 0.16f);
            else if (id == "film") tint = new Color(0.55f, 0.45f, 0.35f, 0.2f);
            else if (id == "bw") tint = new Color(0.5f, 0.5f, 0.5f, 0.55f);
            _tint.style.backgroundColor = tint;
            Ui.Show(_frame, id == "polaroid");
            if (_ui.Sim != null) _frameLabel.text = "DAY " + _ui.Sim.Day;
            _ctx.Refresh();
        }

        /// <summary>Hide everything for the frame in which the screenshot is taken.</summary>
        public void HideForCapture(bool hide)
        {
            DisplayStyle d = hide ? DisplayStyle.None : DisplayStyle.Flex;
            _bar.style.display = d;
            _tint.style.display = d;
            _flash.style.display = d;
            _message.style.display = DisplayStyle.None;
            if (hide) _frame.style.display = DisplayStyle.None;
            else SetFilter(PhotoMode.Instance != null ? PhotoMode.Instance.FilterIndex : 0);
        }

        /// <summary>White flash and a short line of text.</summary>
        public void Flash(string text)
        {
            _flash.style.opacity = 0.85f;
            _flashUntil = Time.unscaledTime + 0.25f;
            _message.text = text;
            _message.style.display = DisplayStyle.Flex;
            _messageUntil = Time.unscaledTime + 2.5f;
        }

        public void Tick()
        {
            _ctx.Refresh();
            float now = Time.unscaledTime;
            if (_flash.resolvedStyle.opacity > 0f && now > _flashUntil) _flash.style.opacity = Mathf.Max(0f, _flash.resolvedStyle.opacity - Time.unscaledDeltaTime * 4f);
            if (_message.style.display == DisplayStyle.Flex && now > _messageUntil) _message.style.display = DisplayStyle.None;
        }
    }
}
