using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Cafe.Unity
{
    /// <summary>
    /// One animated person: the KayKit mannequin painted in a single pastel colour. Animations come from the
    /// four "Rig_Medium" FBX files. We play them with a tiny PlayableGraph (a mixer with two inputs) so that
    /// changing from, say, Idle to Walking blends smoothly over 0.2 seconds. If the mannequin model is
    /// missing, a plain capsule is shown instead and <see cref="Play"/> does nothing.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        private const string MannequinModel = "Characters/Mannequin_Medium";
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

        private Material _material;
        private Animator _animator;
        private bool _hasModel;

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

        /// <summary>Makes a character under the parent, in the given outfit colour.</summary>
        public static CharacterRig Create(string name, Transform parent, Color outfit)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            CharacterRig rig = go.AddComponent<CharacterRig>();
            rig.Init(outfit);
            return rig;
        }

        private void Init(Color outfit)
        {
            Current = "";
            GameObject model = ArtLibrary.Spawn(MannequinModel, transform, Vector3.zero, 0f, Vector3.one);
            if (model == null)
            {
                // fallback: a capsule person
                GameObject cap = PlaceholderFactory.Capsule("Body", transform, Vector3.zero, 1.7f, 0.55f, outfit);
                _material = PlaceholderFactory.MakeUniqueMaterial(outfit);
                cap.GetComponent<Renderer>().sharedMaterial = _material;
                return;
            }
            _hasModel = true;

            // a plain colour of our own (no atlas picture), so every guest can have a different outfit
            _material = PlaceholderFactory.MakeUniqueMaterial(outfit);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] mats = new Material[renderers[i].sharedMaterials.Length > 0 ? renderers[i].sharedMaterials.Length : 1];
                for (int k = 0; k < mats.Length; k++) mats[k] = _material;
                renderers[i].sharedMaterials = mats;
            }

            _animator = model.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = model.AddComponent<Animator>();
            _animator.applyRootMotion = false;
        }

        /// <summary>Change the outfit colour (used when a pooled character is given to a new guest).</summary>
        public void SetColor(Color c) { PlaceholderFactory.ApplyColor(_material, c); }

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
        }
    }
}
