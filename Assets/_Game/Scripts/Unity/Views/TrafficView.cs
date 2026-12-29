using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Eight cars driving along the road for atmosphere: four in the near lane (heading east) and four in the far
    /// lane (heading west). They loop between x = -90 and x = 90, drive with real time multiplied by the game
    /// speed (so they stop when the game is paused and speed up with the game, capped at 3x so cars stay readable), and at night only half of them are left.
    /// </summary>
    public sealed class TrafficView : MonoBehaviour
    {
        private sealed class Car
        {
            public GameObject Go;
            public float Dir;      // +1 east, -1 west
            public float Speed;    // metres per second at 1x
            public float X;
            public float Z;
            public bool Extra;     // every second car of a lane: hidden at night
        }

        private const float LimitX = 90f;
        private const float OutOfSightX = 62f;     // cars only appear/disappear beyond this, so nobody pops in view

        private GameRunner _runner;
        private readonly Car[] _cars = new Car[8];

        public void Bind(GameRunner runner) { _runner = runner; }

        /// <summary>Creates the cars. If a model is missing that car is simply not shown.</summary>
        public void Build()
        {
            string[] models = { "City/car_sedan", "City/car_hatchback", "City/car_stationwagon", "City/car_taxi", "City/car_taxi", "City/car_stationwagon", "City/car_sedan", "City/car_hatchback" };
            // lane z 10.2 heads +x (yaw 90), lane z 13.0 heads -x (yaw -90), clear of the delivery bikes at the kerbs; fixed numbers so every game looks the same
            float[] z = { 10.2f, 10.2f, 13.0f, 13.0f, 10.2f, 10.2f, 13.0f, 13.0f };
            float[] dir = { 1f, 1f, -1f, -1f, 1f, 1f, -1f, -1f };
            float[] x = { -32f, 14f, 30f, -12f, 60f, -76f, -58f, 78f };
            float[] speed = { 6.8f, 6.8f, 6.0f, 6.0f, 6.8f, 6.8f, 6.0f, 6.0f };   // one speed per lane, so that nobody drives through the car in front
            for (int i = 0; i < _cars.Length; i++)
            {
                Car c = new Car();
                c.Dir = dir[i];
                c.Speed = speed[i];
                c.X = x[i];
                c.Z = z[i];
                c.Extra = i == 1 || i == 3;
                c.Go = ArtLibrary.Spawn(models[i], transform, new Vector3(c.X, 0f, c.Z), dir[i] > 0f ? 90f : -90f, Vector3.one);
                if (c.Go != null)   // step 12.1: headlights on the road, and a little red behind (in the car's own measures: it is a scaled model)
                {
                    float k = 1f / ArtLibrary.PackScale("City");
                    AddLight(c.Go.transform, new Vector3(0f, 0.17f, 4.3f) * k, 3.4f * k, 5.6f * k, new Color(0.50f, 0.44f, 0.30f));
                    AddLight(c.Go.transform, new Vector3(0f, 0.17f, -2.6f) * k, 2.4f * k, 2.0f * k, new Color(0.42f, 0.06f, 0.04f));
                }
                _cars[i] = c;
            }
        }

        private static void AddLight(Transform car, Vector3 at, float width, float depth, Color colour) { LightPool.Add(car, at, width, depth, colour, LightPool.Kind.Lamp); }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            float step = Time.deltaTime * Mathf.Min(3f, (float)_runner.SpeedMultiplier);   // 0 while paused; capped so cars stay readable at fast speeds
            double minute = _runner.Sim.Clock.Minute % 1440.0;
            bool night = minute >= 23 * 60 || minute < 6 * 60;

            for (int i = 0; i < _cars.Length; i++)
            {
                Car c = _cars[i];
                if (c == null || c.Go == null) continue;
                c.X += c.Dir * c.Speed * step;
                if (c.X > LimitX) c.X = -LimitX;
                if (c.X < -LimitX) c.X = LimitX;
                c.Go.transform.position = new Vector3(c.X, 0f, c.Z);

                bool wantShown = !(night && c.Extra);
                // switch cars on/off only out of sight, except on the first frame (a game loaded at night)
                if (c.Go.activeSelf != wantShown && (_firstFrame || Mathf.Abs(c.X) > OutOfSightX)) c.Go.SetActive(wantShown);
            }
            _firstFrame = false;
        }

        private bool _firstFrame = true;
    }
}
