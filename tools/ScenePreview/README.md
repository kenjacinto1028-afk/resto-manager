# Scene preview (approximate)

Renders `Assets/_Game/Resources/Art/scene_dressing.json` with three.js in headless Chromium, so the layout can be checked without Unity. It uses the packs' **glTF** copies (not in this repo), so colours and lighting are close to Unity but not identical.

1. Unzip the four KayKit packs somewhere. Make a folder `www/` with `preview.html`, `chars.json`, the JSON above, `three/` (npm package `three`), and `packs/Restaurant`, `packs/Furniture`, `packs/City` (each pack's `Assets/gltf` folder) and `packs/Characters` (`Mannequin_Medium.glb` + `Rig_Medium_*.glb`).
2. Serve it: `python3 -m http.server 8765` inside `www/`.
3. `node shot.js "http://localhost:8765/preview.html?layout=scene_dressing.json&extra=chars.json&yaw=225&zoom=9&target=1.5,0,4.5" out.png`
   Options: `night=1`, `rain=1`, `flags=roof,sign,fryer,...` (which optional pieces to show), `pitch`, `yaw`, `zoom`, `target`.

`make_layout.py` writes `scene_dressing.json` (edit positions there, not in the JSON).
