# UiPreview: pictures of the game's screens without Unity

It compiles the real UI code (`Scripts/Unity/UI`) and the real game brain (`Scripts/Core`) against a small fake
`UnityEngine` (`Fake/`), writes the element tree as a web page with `Cafe.uss` turned into CSS, and takes the picture
with Chromium. Needs .NET 8, node with Playwright, and Chromium.

```sh
tools/UiPreview/shot.sh day2 menu/prices out.png                 # one window/tab (or "none", or "shop/Decor")
tools/UiPreview/shot.sh --all outdir                             # every window and tab (scenario mid, --scenario to change)
tools/UiPreview/shot.sh mid stock out.png --size 1280x720 --click "Market"
```

Scenarios: `day2` (new story game, day 2 at 12:48), `mid` (sandbox, chapter 3, rented restaurant, day 20),
`midnight` (the same at the end of the day), `late` (the balance bot plays 200 days from day 1; slow, minutes on a busy machine).

Flags: `--brand "Name"` (a brand in use: flower, pepper), `--size WxH`, `--guest` (open a guest card), `--click "Button text"` (repeatable; `"Goals$"` = the last button with that text), `--find text` (print where a
text is), `--scroll px`, `--toasts` (keep old notices), `--html` (keep the pages).

`LINT window/tab: ...` lines report clipped or spilling text and overlapping buttons. The exit code is not zero when the
UI code logs a warning or error (lint does not count).

## It is close to Unity, but it is not Unity

- Layout is the browser's flexbox set up like UI Toolkit (Yoga); text is drawn by the browser, so widths differ by a few pixels.
- The default theme's margins and paddings for labels, buttons, text fields, sliders and scrollers (`theme.css`) are from
  memory, not from Unity's stylesheet.
- No 3D world (the background is flat colour), so no speech bubbles or name tags. No mouse, so no hover or tooltips.
- Sound, camera, shop tools, photo mode and try-on are stand-ins (`Fake/Game.cs`). Photos show as empty boxes.

When the UI code starts using a Unity name that is missing, the build fails: add it under `Fake/`.
