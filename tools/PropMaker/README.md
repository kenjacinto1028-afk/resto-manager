# PropMaker (samples for the new look, Phase 6)

Blender-as-Python scripts (`pip install bpy pillow`) that made the approval pictures. Nothing here is used by the game yet.

- `props.py`, `food.py`: sample remakes (10 props, 8 dishes). `scene.py day|evening out.png 1920 1080 48`: the target look scene.
- `extract.js` reads the stand-in shapes out of the game's C# files; `thumbs.py` takes a picture of every model; `audit.js` holds the keep / touch up / remake ratings; `remade.py` pictures the remakes.
- `ui_mockups.js`: the three UI style mockups (A Toy Box, B Fresh Market, C Night Bistro).
- Own brand (6.10): `logo.js` draws the logos (needs `npm i @phosphor-icons/core @fontsource/fredoka`), `brand_names.js` the sign and menu pictures, `brand.py ember|whisker out.png 1920 1080 24` the shop scene, `brand_ui.js` the three screens (it reads `ui_mockups.js` as `gen.js`).

Replace `REPO/` with this repository's folder and `WORK/` with a scratch folder before running.
