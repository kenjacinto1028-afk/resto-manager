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
        private int _cur;
        private bool _hasCur;
        private bool _fading;
        private float _fadeT, _fadeDur, _oldStartWeight;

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
            LoadClips();
            if (!_clips.TryGetValue(clip, out ac)) return;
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
            for (int f = 0; f < ClipFiles.Length; f++)
            {
                AnimationClip[] all = Resources.LoadAll<AnimationClip>(ClipFiles[f]);
                if (all == null || all.Length == 0)
                {
                    Debug.LogWarning("CharacterRig: no animation clips found in " + ClipFiles[f]);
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

        /// <summary>True if an animation clip with this short name was imported (so a caller can pick a fallback instead of a warning).</summary>
        public bool HasClip(string clip)
        {
            LoadClips();
            return _clips.ContainsKey(clip);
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
        /// Plays an animation by its short name (for example "Walking_A"). Blends from the old one over
        /// <paramref name="fade"/> seconds. Playing the same clip again only changes its speed.
        /// </summary>
        public void Play(string clip, bool loop = true, float fade = 0.2f, float speed = 1f)
        {
            if (!_hasModel) return;
            LoadClips();
            AnimationClip ac;
            if (!_clips.TryGetValue(clip, out ac))
            {
                if (Warned.Add(clip)) Debug.LogWarning("CharacterRig: animation clip not found: " + clip);
                return;
            }
            if (!_graph.IsValid()) BuildGraph();

            if (_hasCur && _slotUsed[_cur] && _slotClip[_cur] == ac && _slotLoop[_cur] == loop)
            {
                _slots[_cur].SetSpeed(speed);
                return;
            }

            int next = _hasCur ? 1 - _cur : 0;
            if (_slotUsed[next])
            {
                _graph.Disconnect(_mixer, next);
                _graph.DestroyPlayable(_slots[next]);
                _slotUsed[next] = false;
            }
            _slots[next] = AnimationClipPlayable.Create(_graph, ac);
            _slots[next].SetTime(0.0);
            _slots[next].SetSpeed(speed);
            _graph.Connect(_slots[next], 0, _mixer, next);
            _slotUsed[next] = true;
            _slotClip[next] = ac;
            _slotLoop[next] = loop;

            if (_hasCur && fade > 0.001f)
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
                    if (t >= len) _slots[s].SetTime(t % len);
                }
                else if (t > len)
                {
                    _slots[s].SetTime(len);
                }
            }

            if (_fading)
            {
                _fadeT += Time.deltaTime;
                float w = Mathf.Clamp01(_fadeT / _fadeDur);
                _mixer.SetInputWeight(_cur, w);
                _mixer.SetInputWeight(1 - _cur, _oldStartWeight * (1f - w));
                if (w >= 1f) _fading = false;
            }
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
            if (_material != null) Object.Destroy(_material);
            for (int i = 0; i < _parts.Count; i++) if (_parts[i] != null) Object.Destroy(_parts[i]);
        }
    }
}
