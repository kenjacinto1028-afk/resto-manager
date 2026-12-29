using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 8.8: the café cat or dog. The Core (<see cref="PetBrain"/>) says where it is and what it does. It only READS the game.
    /// </summary>
    public sealed class PetView : MonoBehaviour
    {
        private const float FloorY = 0.08f, ChairY = 0.40f, BasketY = 0.1f;

        private GameRunner _runner;
        private int _generation = -1;
        private string _look = "";
        private PetFigure _pet;
        private float _yaw, _y = FloorY;

        public void Bind(GameRunner runner) { _runner = runner; }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            string look = sim.PetHere ? sim.Pet.Kind + sim.Pet.Colour : "";
            if (look != _look || _generation != _runner.Generation)
            {
                _look = look;
                _generation = _runner.Generation;
                if (_pet != null) Destroy(_pet.Root.gameObject);
                _pet = look == "" ? null : new PetFigure(sim.Pet.Kind, "#" + PetBook.Colours(sim.Pet.Kind)[sim.Pet.Colour].Fur, transform);
            }
            if (_pet == null) return;
            PetBrain pet = sim.PetBody;
            float y = FloorY;
            if (pet.Seat >= 0) y += ChairY;
            else if (pet.Pose != PetPose.Walk)
            {
                var items = sim.State.Furniture.Items;
                for (int i = 0; i < items.Count; i++)
                    if (items[i].Id == Catalog.FurnPetBasket && Mathf.Abs((float)(items[i].X - pet.Pos.X)) < 0.05f && Mathf.Abs((float)(items[i].Z - pet.Pos.Z)) < 0.05f) y += BasketY;
            }
            float want = Mathf.Atan2((float)pet.Heading.X, (float)pet.Heading.Z) * Mathf.Rad2Deg;
            _yaw = Mathf.LerpAngle(_yaw, want, Mathf.Clamp01(Time.deltaTime * 8f));
            _y = Mathf.MoveTowards(_y, y, Time.deltaTime * 2.5f);   // onto a chair and off again in a moment
            _pet.Root.localPosition = new Vector3((float)pet.Pos.X, _y, (float)pet.Pos.Z);
            _pet.Root.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            _pet.Pose(pet.Pose, Time.deltaTime);
        }
    }

    /// <summary>A cat or dog put together from loose parts (Art/Own/Pets, see tools/PropMaker/pets.py) and posed by turning them in code.
    /// The café pet and the dogs of the street (step 12.9) are both this.</summary>
    public sealed class PetFigure
    {
        public readonly Transform Root;
        private readonly Transform _body, _head, _tail;
        private readonly Transform[] _legs = new Transform[4];   // front left and right, back left and right
        private readonly Vector3 _hip;
        private float _walk;

        public PetFigure(string kind, string fur, Transform parent)
        {
            bool dog = kind == PetBook.Dog;
            Root = PlaceholderFactory.Group("Pet " + kind, parent, Vector3.zero);
            _hip = dog ? new Vector3(0f, 0.27f, -0.14f) : new Vector3(0f, 0.23f, -0.13f);
            _body = PlaceholderFactory.Group("Body", Root, _hip);
            Color flat = ArtLibrary.ParseHex(fur, Color.white);
            Part(kind + "_body", _body, fur, new Vector3(0f, 0f, 0.14f), new Vector3(0.24f, 0.24f, 0.38f), flat);
            _head = PlaceholderFactory.Group("Head", _body, dog ? new Vector3(0f, 0.12f, 0.33f) : new Vector3(0f, 0.10f, 0.31f));
            Part(kind + "_head", _head, fur, new Vector3(0f, 0.04f, 0.04f), new Vector3(0.26f, 0.24f, 0.22f), flat);
            _tail = PlaceholderFactory.Group("Tail", _body, dog ? new Vector3(0f, 0.07f, -0.11f) : new Vector3(0f, 0.05f, -0.10f));
            Part(kind + "_tail", _tail, fur, new Vector3(0f, 0.12f, -0.1f), new Vector3(0.06f, 0.24f, 0.06f), flat);
            float high = dog ? 0.21f : 0.18f;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float x = (i % 2 == 0 ? 1f : -1f) * (dog ? (front ? 0.085f : 0.09f) : (front ? 0.075f : 0.08f));
                _legs[i] = PlaceholderFactory.Group("Leg", _body, new Vector3(x, dog ? -0.06f : -0.05f, front ? (dog ? 0.26f : 0.24f) : 0f));
                Part(kind + "_leg", _legs[i], fur, new Vector3(0f, -high / 2f, 0f), new Vector3(0.08f, high, 0.08f), flat);
            }
        }

        /// <summary>The model, or a plain box while the file is missing.</summary>
        private static void Part(string model, Transform joint, string fur, Vector3 at, Vector3 size, Color flat)
        {
            if (ArtLibrary.Spawn("Own/Pets/" + model, joint, Vector3.zero, 0f, Vector3.one, fur) == null)
                PlaceholderFactory.Box(model, joint, at, size, flat);
        }

        public void Pose(PetPose pose, float dt)
        {
            // angles in radians, a positive one tips the nose (or swings a foot back) down; see tools/PropMaker/pets.py
            float body = 0f, drop = 0f, head = 0f, front = 0f, back = 0f;
            Quaternion tail = Quaternion.identity;
            float t = Time.time;
            switch (pose)
            {
                case PetPose.Walk:
                    _walk += dt * 11f;
                    front = back = Mathf.Sin(_walk) * 0.5f;
                    tail = Turn(0f, Mathf.Sin(_walk * 0.5f) * 0.25f);
                    break;
                case PetPose.Sit:
                    body = -0.45f; drop = 0.115f; head = 0.4f; front = 0.45f; back = -0.95f;
                    tail = Turn(0f, Mathf.Sin(t * 2.5f) * 0.3f);
                    break;
                case PetPose.LookUp:
                    body = -0.45f; drop = 0.115f; head = -0.1f; front = 0.45f; back = -0.95f;
                    break;
                case PetPose.Sleep:
                    drop = 0.135f + Mathf.Sin(t * 1.8f) * 0.004f; head = 0.25f; front = -1.45f; back = 1.45f;
                    tail = Quaternion.AngleAxis(-63f, Vector3.up) * Quaternion.AngleAxis(-52f, Vector3.right);
                    break;
                case PetPose.Eat:
                    head = 0.75f + Mathf.Sin(t * 12f) * 0.12f;
                    tail = Turn(0f, Mathf.Sin(t * 6f) * 0.25f);
                    break;
            }
            _body.localPosition = _hip - new Vector3(0f, drop, 0f);
            _body.localRotation = Turn(body, 0f);
            _head.localRotation = Turn(head, 0f);
            _tail.localRotation = tail;
            // walking swings the diagonal pairs together (front left with back right)
            float other = pose == PetPose.Walk ? -1f : 1f;
            _legs[0].localRotation = Turn(front, 0f);
            _legs[1].localRotation = Turn(front * other, 0f);
            _legs[2].localRotation = Turn(back * other, 0f);
            _legs[3].localRotation = Turn(back, 0f);
        }

        private static Quaternion Turn(float pitch, float yaw) { return Quaternion.Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, 0f); }
    }
}
