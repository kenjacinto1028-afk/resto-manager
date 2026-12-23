# SceneShot: look at the world without Unity

Runs the game's real view scripts against a small stand-in for Unity, writes down where every object goes, and draws it in Blender.

    dotnet run --project tools/SceneShot -- resto 13 /tmp/a.json        (scene, hour, output, optional camera turn: 225 is the normal view)
    python3 tools/SceneShot/draw.py /tmp/a.json /tmp/a.png 1200 750     (size, then optional: zoom, x and z of the middle)

Scenes: `stand`, `stand-rain`, `stand-styled`, `resto`, `resto-styled`, `own` (own building), `rival-office` (or any street), `truck-farmers`, `truck-night`, `truck-festival`, `truck-stadium`, `owndishes` (four player-made dishes in a row), `brand` (logos and name plates, step 6.10), `brand-props` (menu boards, cup, bag; hour 21 lights the light box) and `brand-close` (cup, bag and a badge from the side). Pictures made in code are saved in `<out>.json_tex/`.

It shows places, sizes, colours and roughly the light. It does **not** prove that Unity imports the files, and movement, shadow edges, text and speed can differ there.
Needs `pip install bpy` and the .NET 8 SDK.
