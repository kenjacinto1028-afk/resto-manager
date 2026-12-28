using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// One animated person. Uses our own character models (Art/People/..., made in Blender on the KayKit
    /// skeleton) coloured part by part from a <see cref="CharacterLook"/>. If that model is missing, the plain
    /// KayKit mannequin in one colour is used; if that is missing too, a capsule. Animations come from the four
    /// KayKit "Rig_Medium" FBX files and play on every model because they share the same bones. We play them
    /// with a tiny PlayableGraph (a mixer with two inputs) so that changing from, say, Idle to Walking blends
    /// smoothly over 0.2 seconds. Without a model <see cref="Play"/> does nothing.
    /// Step 9.1: our own clips (<see cref="MoveTable.File"/>) play on the same bones, and a character can hold a thing in the hand.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        private const string PeopleFolder = "Art/People/";
        private const string MannequinModel = "Characters/Mannequin_Medium";
        private const float PeopleHeight = 2.15f;   // height of our models in the FBX (metres, before the pack scale)
        private static readonly Color EyeColour = new Color(0.157f, 0.133f, 0.149f);
        private static readonly Color CheekColour = new Color(0.94f, 0.59f, 0.55f);
        private static readonly string[] ClipFiles =
        {
            "Art/KayKit/Characters/Rig_Medium_General",
            "Art/KayKit/Characters/Rig_Medium_MovementBasic",
            "Art/KayKit/Characters/Rig_Medium_Simulation",
            "Art/KayKit/Characters/Rig_Medium_Tools"
        };

        // all clips by short name, loaded once for every character
        private static Dictionary<string, AnimationClip> _clips;
        private static readonly HashSet<string> Warned = new HashSet<string>();

        private Material _material;                                   // mannequin / capsule: the one colour
        private readonly List<Material> _parts = new List<Material>(); // our models: one material per coloured part
        private readonly List<string> _partNames = new List<string>();
        private Animator _animator;
        private bool _hasModel;
        private Transform _chest;                                    // step 6.10
        private Vector3 _chestPos;
        private Quaternion _chestRot;
        private float _chestScale = 1f;
        private GameObject _badge;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private readonly AnimationClipPlayable[] _slots = new AnimationClipPlayable[2];
        private readonly bool[] _slotUsed = new bool[2];
        private readonly AnimationClip[] _slotClip = new AnimationClip[2];
        private readonly bool[] _slotLoop = new bool[2];
        private readonly float[] _slotSpeed = new float[2];
        private int _cur;
        private bool _hasCur;
        private bool _fading;
        private float _fadeT, _fadeDur, _oldStartWeight;
        private bool _frozen, _hurry;

        // step 9.1: the one thing in the hand, and the tools made for this character so far
        private GameObject _prop;
        private string _grip;
        private Dictionary<string, GameObject> _tools;
        private Dictionary<string, Transform> _bones;

        /// <summary>Where in its cycle (0..1) a new loop starts for this person, so people in a line do not move in step.</summary>
        public float Offset01 { get; set; }

        /// <summary>How many times the clip went round since it was started.</summary>
        public int Loops { get; private set; }

        /// <summary>0..1 through the clip that is playing.</summary>
        public float Phase
        {
            get
            {
                if (!_hasCur || !_graph.IsValid()) return 0f;
                float len = _slotClip[_cur].length;
                return len > 0.01f ? Mathf.Clamp01((float)(_slots[_cur].GetTime() / len)) : 0f;
            }
        }

        /// <summary>A once-clip has reached its end (it then holds its last frame).</summary>
        public bool Done { get { return _hasCur && !_slotLoop[_cur] && Phase >= 0.999f; } }

        /// <summary>The thing the current clip is about is in the hand now (<see cref="MoveTable.Held"/>); clips not listed: always.</summary>
        public bool InHand
        {
            get
            {
                Vector2 part;
                if (string.IsNullOrEmpty(Current) || !MoveTable.Held.TryGetValue(Ours(Current), out part)) return true;
                float p = Phase;
                return p >= part.x && p <= part.y;
            }
        }

        /// <summary>Clips that are not walks run at normal speed, a bit faster at the fast game speeds.</summary>
        public static float Rate(double gameSpeed) { return gameSpeed >= 4.0 ? 1.5f : 1f; }

        /// <summary>Name of the clip that is playing now (or empty).</summary>
        public string Current { get; private set; }

        /// <summary>Which model this character uses (as asked for, even if a fallback is shown).</summary>
        public string Model { get; private set; }

        /// <summary>Makes a character under the parent with the given look.</summary>
        public static CharacterRig Create(string name, Transform parent, CharacterLook look)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            CharacterRig rig = go.AddComponent<CharacterRig>();
            rig.Init(look ?? new CharacterLook());
            return rig;
        }

        /// <summary>Makes a plain guest-looking character in the given top colour.</summary>
        public static CharacterRig Create(string name, Transform parent, Color outfit)
        {
            return Create(name, parent, new CharacterLook { Top = outfit });
        }

        private void Init(CharacterLook look)
        {
            Current = "";
            Model = look.Model;
            GameObject model = SpawnPerson(look.Model);
            if (model != null)
            {
                _hasModel = true;
                Renderer[] rs = model.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < rs.Length; i++)
                {
                    Material[] src = rs[i].sharedMaterials;
                    Material[] mats = new Material[src.Length > 0 ? src.Length : 1];
                    for (int k = 0; k < mats.Length; k++) mats[k] = PartMaterial(k < src.Length && src[k] != null ? src[k].name : "Top");
                    rs[i].sharedMaterials = mats;
                    rs[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                // step 6.10: where the chest bone is before any animation has moved it: the badge is placed from this
                _chest = FindBone(model.transform, "chest");
                if (_chest != null)
                {
                    _chestPos = transform.InverseTransformPoint(_chest.position);
                    _chestRot = Quaternion.Inverse(transform.rotation) * _chest.rotation;
                    _chestScale = _chest.lossyScale.y / transform.lossyScale.y;
                }
                SetLook(look);
            }
            else
            {
                model = ArtLibrary.Spawn(MannequinModel, transform, Vector3.zero, 0f, Vector3.one);
                if (model == null)
                {
                    // fallback: a capsule person
                    GameObject cap = PlaceholderFactory.Capsule("Body", transform, Vector3.zero, 1.7f, 0.55f, look.Top);
                    _material = PlaceholderFactory.MakeUniqueMaterial(look.Top);
                    cap.GetComponent<Renderer>().sharedMaterial = _material;
                    return;
                }
                _hasModel = true;

                // a plain colour of our own (no atlas picture)
                _material = PlaceholderFactory.MakeUniqueMaterial(look.Top);
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = new Material[renderers[i].sharedMaterials.Length > 0 ? renderers[i].sharedMaterials.Length : 1];
                    for (int k = 0; k < mats.Length; k++) mats[k] = _material;
                    renderers[i].sharedMaterials = mats;
                }
            }

            _animator = model.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = model.AddComponent<Animator>();
            _animator.applyRootMotion = false;
        }

        /// <summary>Loads and places one of our own people models. Null (with one warning) if it is missing.</summary>
        private GameObject SpawnPerson(string modelName)
        {
            GameObject prefab = Resources.Load<GameObject>(PeopleFolder + modelName);
            if (prefab == null)
            {
                if (Warned.Add("model:" + modelName)) Debug.LogWarning("CharacterRig: model not found: " + PeopleFolder + modelName + " (using the KayKit mannequin instead).");
                return null;
            }
            GameObject go = Instantiate(prefab);
            go.name = modelName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            float s = ArtLibrary.PackScale("Characters");
            go.transform.localScale = new Vector3(s, s, s);

            // models are decoration only: no physics
            Collider[] colliders = go.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) Destroy(colliders[i]);

            // size check: a wrong FBX unit setting would make it 100x too big or small
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                float expected = PeopleHeight * s;
                float ratio = b.size.y / expected;
                if (b.size.y > 0.00001f && (ratio > 5f || ratio < 0.2f))
                {
                    go.transform.localScale = new Vector3(s, s, s) / ratio;
                    if (Warned.Add("unit:" + modelName)) Debug.LogWarning("CharacterRig: " + modelName + " imported " + ratio.ToString("0.##") + "x the expected size (FBX unit setting?). Rescaled it.");
                }
            }
            return go;
        }

        private static Transform FindBone(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform found = FindBone(t.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Step 6.10: the logo badge on the chest bone, so it moves with the body. Null takes it off.</summary>
        private void Wear(BrandState brand)
        {
            if (_badge != null) { _badge.SetActive(false); Destroy(_badge); _badge = null; }
            if (brand == null || _chest == null) return;
            Vector3 at;
            float depth;
            BrandArt.BadgeSpot(Model, out at, out depth);
            _badge = BrandArt.SpawnLogo(brand, transform, at, Quaternion.identity, BrandArt.BadgeSize, "Brand badge", depth);
            Quaternion back = Quaternion.Inverse(_chestRot);
            _badge.transform.SetParent(_chest, false);
            _badge.transform.localPosition = back * (at - _chestPos) / _chestScale;
            _badge.transform.localRotation = back;
            _badge.transform.localScale = Vector3.one / _chestScale;
        }

        /// <summary>Stands in one frame of a clip at once, without the playing graph: for a picture taken in the same moment.</summary>
        public void Still(string clip)
        {
            AnimationClip ac;
            if (!_hasModel || _animator == null) return;
            ac = Find(clip);
            if (ac == null) return;
            ac.SampleAnimation(_animator.gameObject, ac.length * 0.4f);
            Current = clip;
        }

        /// <summary>One material per part name ("Skin", "Hair"...), shared by every renderer of this character.</summary>
        private Material PartMaterial(string rawName)
        {
            string part = PartName(rawName);
            int i = _partNames.IndexOf(part);
            if (i >= 0) return _parts[i];
            Color c = part == "Eyes" ? EyeColour : part == "Cheek" ? CheekColour : Color.white;
            Material m = PlaceholderFactory.MakeUniqueMaterial(c);
            // matte look: the Standard shader is shiny by default
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            m.name = "Person " + part;
            _parts.Add(m);
            _partNames.Add(part);
            return m;
        }

        /// <summary>"Hat.001 (Instance)" -> "Hat": the part name without Blender or Unity suffixes.</summary>
        private static string PartName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Top";
            int cut = raw.IndexOfAny(new[] { '.', ' ', '_' });
            return cut > 0 ? raw.Substring(0, cut) : raw;
        }

        /// <summary>Recolours every part from a look (the model stays the same).</summary>
        public void SetLook(CharacterLook look)
        {
            if (look == null) return;
            if (_parts.Count == 0) { SetColor(look.Top); return; }
            for (int i = 0; i < _parts.Count; i++)
            {
                Color c;
                if (look.TryColorFor(_partNames[i], out c)) PlaceholderFactory.ApplyColor(_parts[i], c);
            }
            Wear(look.Badge);
        }

        /// <summary>Change the outfit (top) colour.</summary>
        public void SetColor(Color c)
        {
            if (_material != null) PlaceholderFactory.ApplyColor(_material, c);
            int i = _partNames.IndexOf("Top");
            if (i >= 0) PlaceholderFactory.ApplyColor(_parts[i], c);
        }

        // ------------------------------------------------------------------ clips

        private static void LoadClips()
        {
            if (_clips != null) return;
            _clips = new Dictionary<string, AnimationClip>();
            for (int f = 0; f <= ClipFiles.Length; f++)
            {
                string file = f < ClipFiles.Length ? ClipFiles[f] : MoveTable.File;
                AnimationClip[] all = Resources.LoadAll<AnimationClip>(file);
                if (all == null || all.Length == 0)
                {
                    Debug.LogWarning("CharacterRig: no animation clips found in " + file);
                    continue;
                }
                for (int i = 0; i < all.Length; i++)
                {
                    string n = all[i].name;
                    if (n.StartsWith("__preview__")) continue;
                    int bar = n.LastIndexOf('|');
                    if (bar >= 0) n = n.Substring(bar + 1);
                    if (!_clips.ContainsKey(n)) _clips[n] = all[i];
                }
            }
        }

        /// <summary>The older KayKit names that other views still ask for, and our clip for each.</summary>
        private static string Ours(string clip)
        {
            switch (clip)
            {
                case "Walking_A": return "Walk_A";
                case "Idle_A": return "Stand_A";
                case "Idle_B": return "Stand_B";
                case "Working_A": return "Cook_Prep";
                case "Sit_Chair_Idle": return "Sit_Rest";
                default: return clip;
            }
        }

        /// <summary>The KayKit clip that stands in when our own file is missing.</summary>
        private static string Theirs(string clip)
        {
            if (clip.StartsWith("Walk_")) return "Walking_A";
            if (clip.StartsWith("Sit_")) return "Sit_Chair_Idle";
            if (clip == "Stand_B") return "Idle_B";
            if (clip == "Cook_Rest" || clip == "Waiter_Rest" || clip.StartsWith("Stand_") || clip.StartsWith("Queue_") || clip == "Order_Talk") return "Idle_A";
            return "Working_A";
        }

        /// <summary>The imported clip for a name (ours first), or null.</summary>
        private static AnimationClip Find(string clip)
        {
            LoadClips();
            AnimationClip ac;
            string ours = Ours(clip);
            if (_clips.TryGetValue(ours, out ac) || _clips.TryGetValue(clip, out ac) || _clips.TryGetValue(Theirs(ours), out ac)) return ac;
            return null;
        }

        /// <summary>True if an animation clip with this short name was imported (so a caller can pick a fallback instead of a warning).</summary>
        public bool HasClip(string clip)
        {
            LoadClips();
            return _clips.ContainsKey(clip) || _clips.ContainsKey(Ours(clip));
        }

        private void BuildGraph()
        {
            _graph = PlayableGraph.Create("Character " + name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "Animation", _animator);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            output.SetSourcePlayable(_mixer);
            _graph.Play();
        }

        /// <summary>
        /// Plays an animation by its short name (for example "Sit_Eat"). Blends from the old one over
        /// <paramref name="fade"/> seconds. Playing the same clip again only changes its speed. While frozen, the pose stays.
        /// </summary>
        public void Play(string clip, bool loop = true, float fade = 0.2f, float speed = 1f)
        {
            if (!_hasModel || (_frozen && _hasCur)) return;
            AnimationClip ac = Find(clip);
            if (ac == null)
            {
                if (Warned.Add(clip)) Debug.LogWarning("CharacterRig: animation clip not found: " + clip);
                return;
            }
            if (!_graph.IsValid()) BuildGraph();

            // old callers give a speed made for "1.4 m/s at speed 1"
            float per;
            if (clip == "Walking_A" && _clips.ContainsKey("Walk_A") && MoveTable.WalkSpeed.TryGetValue("Walk_A", out per) && per > 0.01f) speed *= 1.4f / per;
            float run = _frozen ? 0f : speed;

            if (_hasCur && _slotClip[_cur] == ac && _slotLoop[_cur] == loop)
            {
                if (Current != clip) { Current = clip; Loops = 0; }
                _slotSpeed[_cur] = speed;
                _slots[_cur].SetSpeed(run);
                return;
            }

            // walk to walk: the legs carry on where they are
            float start = loop ? Mathf.Repeat(Offset01, 1f) : 0f;
            if (_hasCur && loop && Ours(clip).StartsWith("Walk_") && Ours(Current).StartsWith("Walk_")) start = Phase;

            int next = _hasCur ? 1 - _cur : 0;
            Free(next);
            _slots[next] = AnimationClipPlayable.Create(_graph, ac);
            _slots[next].SetTime(start * ac.length);
            _slots[next].SetSpeed(run);
            _slotSpeed[next] = speed;
            _graph.Connect(_slots[next], 0, _mixer, next);
            _slotUsed[next] = true;
            _slotClip[next] = ac;
            _slotLoop[next] = loop;

            if (_hasCur && fade > 0.001f && !_frozen)
            {
                _oldStartWeight = _fading ? Mathf.Clamp01(_fadeT / _fadeDur) : 1f;
                _fading = true;
                _fadeT = 0f;
                _fadeDur = fade;
                _mixer.SetInputWeight(next, 0f);
            }
            else
            {
                _fading = false;
                _mixer.SetInputWeight(next, 1f);
                if (_hasCur) _mixer.SetInputWeight(_cur, 0f);
            }
            _cur = next;
            _hasCur = true;
            Current = clip;
            Loops = 0;
        }

        /// <summary>
        /// Walks (or runs) at this many metres per second without the feet sliding. <paramref name="clip"/> is one of the walks
        /// (null = Walk_A). Very fast changes to Walk_Hurry, unless the walk has something in the hands.
        /// </summary>
        public void Walk(float metresPerSecond, string clip = null)
        {
            if (_frozen && _hasCur) return;
            string c = clip ?? "Walk_A";
            if (c != "Walk_Tray" && c != "Walk_Bag" && c != "Walk_Umbrella" && c != "Walk_Food" && c != "Walk_Narrow")
            {
                _hurry = _hurry ? metresPerSecond > 2.1f : metresPerSecond > 2.4f;
                if (_hurry) c = "Walk_Hurry";
            }
            LoadClips();
            float per;
            if (!_clips.ContainsKey(c) || !MoveTable.WalkSpeed.TryGetValue(c, out per) || per <= 0.01f) per = 1.4f;   // KayKit's walk
            float size = Mathf.Max(0.1f, transform.localScale.y);
            Play(c, true, 0.2f, Mathf.Clamp(metresPerSecond / (per * size), 0.3f, 2.6f));
        }

        /// <summary>Holds the pose (while the game is paused). A character that has not played anything yet still gets its first pose.</summary>
        public void Freeze(bool on)
        {
            if (_frozen == on) return;
            _frozen = on;
            for (int s = 0; s < 2; s++) if (_slotUsed[s]) _slots[s].SetSpeed(on ? 0f : _slotSpeed[s]);
        }

        /// <summary>For a pooled character that goes to somebody else: no clip, empty hands, not frozen.</summary>
        public void ResetPlayback()
        {
            Drop();
            for (int s = 0; s < 2; s++) Free(s);
            _hasCur = _fading = _frozen = _hurry = false;
            Loops = 0;
            Current = "";
        }

        private void Free(int slot)
        {
            if (!_slotUsed[slot]) return;
            _graph.Disconnect(_mixer, slot);
            _graph.DestroyPlayable(_slots[slot]);
            _slotUsed[slot] = false;
        }

        // ------------------------------------------------------------------ things in the hand

        /// <summary>A bone of the model by name, or null.</summary>
        public Transform Bone(string boneName)
        {
            if (_bones == null) _bones = new Dictionary<string, Transform>();
            Transform found;
            if (_bones.TryGetValue(boneName, out found)) return found;
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++) if (all[i].name == boneName) { found = all[i]; break; }
            _bones[boneName] = found;
            return found;
        }

        /// <summary>Puts a thing in the hand (or hands) the way <see cref="MoveTable.Grips"/> says, instead of what was there.</summary>
        public void Hold(string grip, GameObject prop)
        {
            if (prop == _prop && grip == _grip) return;
            Drop();
            if (prop == null) return;
            MoveTable.Grip g;
            bool has = MoveTable.Grips.TryGetValue(grip, out g);
            Transform at = !has ? null : string.IsNullOrEmpty(g.Bone) ? transform : Bone(g.Bone);
            Vector3 pos = g.Pos;
            Quaternion rot = g.Rot;
            if (at == null)   // capsule or mannequin without that bone: in front of the body (the umbrella has its own height)
            {
                at = transform;
                pos = grip == "Umbrella" ? Vector3.zero : new Vector3(0.2f, 1.0f, 0.35f);
                rot = Quaternion.identity;
            }
            // drawn at the character's own size, whatever the bone's scale is
            Vector3 mine = transform.lossyScale, theirs = at.lossyScale;
            Vector3 k = new Vector3(mine.x / theirs.x, mine.y / theirs.y, mine.z / theirs.z);
            Transform t = prop.transform;
            t.SetParent(at, false);
            t.localScale = k;
            t.localRotation = rot;
            t.localPosition = Vector3.Scale(pos, k);
            _prop = prop;
            _grip = grip;
            prop.SetActive(InHand);
        }

        /// <summary>Empties the hand. The thing is hidden and stays with the character.</summary>
        public void Drop()
        {
            if (_prop != null)
            {
                _prop.SetActive(false);
                _prop.transform.SetParent(transform, false);
            }
            _prop = null;
            _grip = null;
        }

        /// <summary>Holds this character's own tool for a grip ("Phone", "Spatula"...), made the first time; null empties the hand.</summary>
        public GameObject Tool(string grip)
        {
            if (grip == null) { Drop(); return null; }
            if (_tools == null) _tools = new Dictionary<string, GameObject>();
            GameObject prop;
            if (!_tools.TryGetValue(grip, out prop) || prop == null) _tools[grip] = prop = HandProps.Make(grip, transform);
            Hold(grip, prop);
            return prop;
        }

        /// <summary>After a rebuild (a new uniform): the same thing in the hand and the same clip.</summary>
        public void TakeOver(CharacterRig old)
        {
            Offset01 = old.Offset01;
            GameObject prop = old._prop;
            string grip = old._grip;
            old._prop = null;
            if (prop != null) Hold(grip, prop);
            if (gameObject.activeSelf && !string.IsNullOrEmpty(old.Current)) Play(old.Current, old._slotLoop[old._cur], 0f);
        }

        private void OnDisable()
        {
            // hidden in the pool: pause the graph so it costs nothing
            if (_graph.IsValid()) _graph.Stop();
        }

        private void OnEnable()
        {
            // a pooled character that was hidden and is shown again: make sure the graph runs
            if (_graph.IsValid()) _graph.Play();
        }

        private void Update()
        {
            if (!_hasModel || !_graph.IsValid()) return;

            // imported clips do not loop by themselves: wrap the time ourselves
            for (int s = 0; s < 2; s++)
            {
                if (!_slotUsed[s]) continue;
                float len = _slotClip[s].length;
                if (len <= 0.01f) continue;
                double t = _slots[s].GetTime();
                if (_slotLoop[s])
                {
                    if (t >= len)
                    {
                        _slots[s].SetTime(t % len);
                        if (s == _cur) Loops += (int)(t / len);
                    }
                }
                else if (t > len)
                {
                    _slots[s].SetTime(len);
                }
            }

            if (_fading && !_frozen)
            {
                _fadeT += Time.deltaTime;
                float w = Mathf.Clamp01(_fadeT / _fadeDur);
                _mixer.SetInputWeight(_cur, w);
                _mixer.SetInputWeight(1 - _cur, _oldStartWeight * (1f - w));
                if (w >= 1f) _fading = false;
            }
        }

        private void LateUpdate()
        {
            if (_prop == null) return;
            bool show = InHand;
            if (_prop.activeSelf != show) _prop.SetActive(show);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
            if (_material != null) Object.Destroy(_material);
            for (int i = 0; i < _parts.Count; i++) if (_parts[i] != null) Object.Destroy(_parts[i]);
        }
    }

    /// <summary>Step 9.1: how fast somebody is really walking, measured from how far they moved.</summary>
    public struct Pace
    {
        private Vector3 _last;
        private bool _has;
        public float Speed;   // smoothed metres per second

        public float Measure(Vector3 pos, float dt)
        {
            if (!_has) { _has = true; _last = pos; Speed = 1.4f; return Speed; }
            if (dt > 0.0001f)
            {
                Speed = Mathf.Lerp(Speed, Vector3.Distance(pos, _last) / dt, Mathf.Clamp01(dt * 10f));
                _last = pos;
            }
            return Speed;
        }
    }

    /// <summary>Step 9.1: the small things people hold, by grip name (Art/Own/Props), with plain boxes if a model is missing.</summary>
    public static class HandProps
    {
        public static GameObject Make(string grip, Transform parent)
        {
            Transform g = PlaceholderFactory.Group(grip, parent, Vector3.zero);
            string model = grip == "Paper" ? "newspaper" : grip == "Basket" ? "fry_basket" : grip == "Bag" ? "paper_bag" : grip == "PhoneUp" ? "phone"
                : grip == "Clipboard" ? "clipboard_hand" : grip.ToLowerInvariant();
            if (ArtLibrary.Spawn("Own/Props/" + model, g, Vector3.zero, 0f, Vector3.one) == null) Fallback(grip, g);
            return g.gameObject;
        }

        private static void Fallback(string grip, Transform g)
        {
            Color steel = new Color(0.72f, 0.74f, 0.78f), dark = new Color(0.2f, 0.2f, 0.22f), paper = new Color(0.97f, 0.96f, 0.92f), wood = new Color(0.50f, 0.34f, 0.20f);
            switch (grip)
            {
                case "PhoneUp":
                case "Phone": Box(g, 0f, 0f, 0f, 0.1f, 0.18f, 0.02f, dark); break;
                case "Paper": Box(g, 0f, 0.13f, 0f, 0.36f, 0.26f, 0.01f, paper); break;
                case "Notepad": Box(g, 0f, 0f, 0f, 0.1f, 0.14f, 0.02f, paper); break;
                case "Tray": Box(g, 0f, 0f, 0f, 0.4f, 0.03f, 0.3f, steel); break;
                case "Bag": Box(g, 0f, 0f, 0f, 0.22f, 0.24f, 0.16f, new Color(0.72f, 0.55f, 0.35f)); break;
                case "Fork": Box(g, 0f, 0f, 0f, 0.02f, 0.16f, 0.01f, steel); break;
                case "Spatula": Box(g, 0f, 0f, 0f, 0.03f, 0.22f, 0.02f, wood); Box(g, 0f, 0.15f, 0f, 0.09f, 0.1f, 0.01f, steel); break;
                case "Ladle": Box(g, 0f, 0f, 0f, 0.02f, 0.3f, 0.02f, steel); Box(g, 0f, -0.17f, 0f, 0.08f, 0.05f, 0.08f, steel); break;
                case "Basket": Box(g, 0f, 0f, 0f, 0.02f, 0.02f, 0.2f, dark); Box(g, 0f, 0f, 0.18f, 0.16f, 0.09f, 0.16f, steel); break;
                case "Umbrella":   // like the model: the canopy high above its own middle
                    PlaceholderFactory.Cylinder("Canopy", g, new Vector3(0f, 2.0f, 0f), 0.55f, 0.06f, new Color(0.18f, 0.44f, 0.71f));
                    PlaceholderFactory.Cylinder("Pole", g, new Vector3(0f, 1.5f, 0f), 0.02f, 1.0f, dark);
                    break;
                case "Knife": Box(g, 0f, 0f, 0f, 0.02f, 0.11f, 0.02f, wood); Box(g, 0f, 0.12f, 0f, 0.008f, 0.14f, 0.04f, steel); break;
                case "Clipboard":
                    Box(g, 0f, 0.13f, 0f, 0.28f, 0.36f, 0.03f, wood); Box(g, 0f, 0.13f, 0.02f, 0.23f, 0.30f, 0.01f, paper);
                    Box(g, 0f, 0.31f, 0.025f, 0.10f, 0.04f, 0.02f, steel);
                    break;
            }
        }

        private static void Box(Transform g, float x, float y, float z, float sx, float sy, float sz, Color c)
        {
            PlaceholderFactory.Box("Part", g, new Vector3(x, y, z), new Vector3(sx, sy, sz), c);
        }
    }
}
