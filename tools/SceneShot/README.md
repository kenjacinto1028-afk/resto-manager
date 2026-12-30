# SceneShot: look at the world without Unity

Runs the game's real view scripts against a small stand-in for Unity (`FakeUnity.cs`), writes down where every object and every bone goes, and draws it in Blender.

One picture:

    dotnet run --project tools/SceneShot -- resto 13 /tmp/a.json        (scene, hour, output, then optional: camera turn (225 is the normal view), zoom, tilt, x and z of the middle)
    python3 tools/SceneShot/draw.py /tmp/a.json /tmp/a.png 1200 750     (size, then optional: zoom, x and z of the middle)

Scenes: `stand`, `stand-rain`, `stand-styled`, `stand-crew` (three hired people at work), `resto`, `resto-styled`, `own` (own building), `rival-office` (or any street), `truck-farmers`, `truck-night`, `truck-festival`, `truck-stadium`, `owndishes` (four player-made dishes in a row), `brand` (logos and name plates, step 6.10), `brand-props` (menu boards, cup, bag; hour 21 lights the light box) and `brand-close` (cup, bag and a badge from the side). Pictures made in code are saved in `<out>.json_tex/`.

More scenes: `guests` (two rows of passers-by with every face; draw it with `EYE=0,1.9,8.5 AT=0,1.1,0 FOV=62`), `stand-fresh` (first day of a Story game), `stand-marco`, `furniture` (everything the Shop sells, in rows).
`LANDMARK=0..5` shows the landmark at home with that many stages (0 = the sale board), `BUILD=1` adds the builders.
`DAY=47` sets the game day, so the season, the holiday (its event and decorations) and the snow follow; `SNOW=1` makes it a snow day (the snow builds up from 07:00 to 12:00 where none lies anyway).
`view_roof=0 view_walls=0` in front of the first command hides roofs and walls. `EYE=x,y,z AT=x,y,z FOV=60` in front of draw.py stands somewhere and looks (close-ups). `PLAIN=1` leaves out the finishing touch.

- `python3 tools/SceneShot/floating.py /tmp/a.json`: lists everything that hangs in the air. Run it after adding or moving models, with roofs and walls on and off.
- Shop card pictures: make the scene `furniture`, then `ITEMS=Assets/_Game/Resources/UI/Pics [ONLY=table_bistro,booth] python3 tools/SceneShot/draw.py /tmp/furniture.json x.png`. Do this for every new thing the Shop sells.

A film (the game and the views run on at 30 steps a second; one JSON and one PNG per film frame):

    dotnet run --project tools/SceneShot -- cafe 13 /tmp/film --film 6 --fps 15
    python3 tools/SceneShot/draw.py --film /tmp/film /tmp/png
    ffmpeg -framerate 15 -i /tmp/png/frame_%04d.png -pix_fmt yuv420p /tmp/film.mp4     (if ffmpeg is there)

Film options: `--speed 4` (game speed), `--cache folder` (where the clip cache goes). Drawing options: `--size 640 400`, `--zoom 3`, `--look x z`, `--frames 0:30` (to split the work between processes, with `--threads 1`), `--samples 4`.
A close-up with a perspective camera (Unity metres, vertical field of view):

    python3 tools/SceneShot/draw.py --film /tmp/film /tmp/close --eye 7.8,2.3,1.6 --target 5.6,0.7,-1.5 --fov 40     (the tables in `cafe`)
    python3 tools/SceneShot/draw.py --film /tmp/film /tmp/line --eye 7,2.4,7 --target 3.8,0.6,3.2                     (the line in `cafe`)

Scenes: `city-boardwalk` (a quiet day in any street of any city), `stand`, `stand-rain`, `stand-styled`, `resto`, `resto-styled`, `cafe` (the restaurant on a quiet day: a short line, tables easy to see), `own` (own building), `rival-office` (or any street), `truck-farmers`, `truck-night`, `truck-festival`, `truck-stadium`, `owndishes` (four player-made dishes in a row), `brand` (logos and name plates, step 6.10), `brand-props` (menu boards, cup, bag; hour 21 lights the light box) and `brand-close` (cup, bag and a badge from the side). Pictures made in code are saved in `<out>.json_tex/`.

## How people move
`bones.py` (run by itself from the C# side) reads the clips out of the KayKit FBX files and `Art/Own/Moves/Cafe_Moves.fbx` into `<temp>/sceneshot/bones.json`, again whenever one of them is newer. The stand-in gives every person model its bones, plays the game's `PlayableGraph` (times, speeds, blending) between `Update` and `LateUpdate`, so props parented to a hand follow it. `draw.py` bends the models by those bones.

## Limits
It shows places, sizes, colours, poses and roughly the light. It does **not** prove that Unity imports the files; shadow edges, text and speed can differ there. A blend is worked out as plain weighted bone rotations.
A frame at 640x400 takes about 2 s on a free 4-core machine (several times that when it is busy); close-ups take longer. Needs `pip install bpy` and the .NET 8 SDK.

Own brand (step 6.10): add `-brand` to a scene (`resto-brand`, `stand-brand`, `own-brand`, `truck-farmers-brand`), or use `stage0`..`stage3` for the Brand screen's own stage (shop, truck, team, cup and bag). Environment: `BRAND=ember|whisker|wide`, `OFF=sign,truck,...` (places switched off), `UNIFORM=u_diner:0`, `EXTRAS=x_neon,x_lights`, `SIGN=1`, `CLOSED=1`, `WAIT=togo|togo-bag|togo-cup|courier` (run on until someone takes food away).

- `python3 tools/SceneShot/touching.py film/frame_0060.json [more frames] [--deep 0.03] [--all]`: how deep bodies go into furniture, walls and each other. Run it after a change to a movement, a chair or a table. Scenes with every kind of seat: `cafe`, `cafe-seats`, `stand-seats`.
- `DISHES=corn_dog,udon,lasagna dotnet run --project tools/SceneShot -- cafe 14.5 film --film 3`: everybody has one of these dishes, to look at new ones.
- `GUESTS=1 dotnet run ...`: as busy as a normal game (`stand` and `resto` use the busiest sandbox setting).
- `KIDS=1 dotnet run ...`: every second guest is a child, to check the seats and the cushion.
