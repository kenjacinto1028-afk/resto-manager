# SceneShot: look at the world without Unity

Runs the game's real view scripts against a small stand-in for Unity, writes down where every object goes, and draws it in Blender.

    dotnet run --project tools/SceneShot -- resto 13 /tmp/a.json        (scene, hour, output, then optional: camera turn (225 is the normal view), zoom, tilt, x and z of the middle)
    python3 tools/SceneShot/draw.py /tmp/a.json /tmp/a.png 1200 750     (size, then optional: zoom, x and z of the middle)

Scenes: `stand`, `stand-rain`, `stand-styled`, `stand-crew` (three hired people at work), `resto`, `resto-styled`, `own` (own building), `rival-office` (or any street), `truck-farmers`, `truck-night`, `truck-festival`, `truck-stadium`, `owndishes` (four player-made dishes in a row).

More scenes: `stand-fresh` (first day of a Story game), `stand-marco`, `furniture` (everything the Shop sells, in rows).
`view_roof=0 view_walls=0` in front of the first command hides roofs and walls. `EYE=x,y,z AT=x,y,z FOV=60` in front of draw.py stands somewhere and looks (close-ups). `PLAIN=1` leaves out the finishing touch.

- `python3 tools/SceneShot/floating.py /tmp/a.json`: lists everything that hangs in the air. Run it after adding or moving models, with roofs and walls on and off.
- Shop card pictures: make the scene `furniture`, then `ITEMS=Assets/_Game/Resources/UI/Pics [ONLY=table_bistro,booth] python3 tools/SceneShot/draw.py /tmp/furniture.json x.png`. Do this for every new thing the Shop sells.

It shows places, sizes, colours and roughly the light. It does **not** prove that Unity imports the files, and movement, shadow edges, text and speed can differ there.
Needs `pip install bpy` and the .NET 8 SDK.
