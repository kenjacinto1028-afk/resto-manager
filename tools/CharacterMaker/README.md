# Character maker (Blender, no clicking)

Builds our own cafe people from simple shapes on the **KayKit Rig_Medium skeleton** (same bone names and rest
pose), so every KayKit animation (walk, sit, cook, wave...) plays on them. Output goes to
`Assets/_Game/Resources/Art/People/<Name>.fbx`. Colours in the FBX are only a preview: the game recolours each
part (Skin, Hair, Top, Bottom, Shoes, Hat, Apron, Accent) from `CharacterLooks.cs`.

Needs Python 3.11 and the `bpy` package (Blender as a Python module): `python3.11 -m venv venv && venv/bin/pip install bpy`.

- `styles.py`: the looks. `CAST` + `EXTRA` list every person (hair style, hat, apron, glasses, mustache...).
  Three styles exist: `toy` (chosen), `story`, `block`.
- `venv/bin/python export_all.py -- toy ../../Assets/_Game/Resources/Art/People` rebuilds every FBX.
- `venv/bin/python lineup.py -- toy lineup.png` renders everyone in a row; `render.py -- toy shot.png` a small cafe scene.
- `export_glb.py` + `anim_check.html`: a three.js page that plays the real KayKit animations on the models
  (a check outside Unity that the skeleton matches). Serve a folder with `packs/People/*.glb`,
  `packs/Characters/Rig_Medium_*.glb` (from the KayKit zip), `packs/Restaurant/*.gltf` and `three/`, then use
  `../ScenePreview/shot.js`.

FBX export settings that matter (they make the file match KayKit's own): `add_leaf_bones=False`,
`apply_scale_options='FBX_SCALE_UNITS'`, armature object named `Rig_Medium`.

## Staff uniforms (step 4.7b)
- `uniforms.py`: the 12 `Crew_*` uniforms (hat, apron, trimmings on top of the toy person). One uniform = one entry in `CREW` + one branch in `dress()`.
- `export_all.py -- toy <Art/People folder> Crew_Diner Crew_Cat` rebuilds only the named people.
- `pictures.py -- one <UI/Style folder>` renders the see-through shop pictures; `pictures.py -- all look.png` renders everyone together.
