using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Makes "press Play" work from a completely empty scene. When the game starts it looks for a
    /// GameRunner; if there is none it builds everything in code: the GameRoot object (runner, HUD),
    /// the street and the stand (from scene_dressing.json via <see cref="SceneDressing"/>; if that fails, the
    /// old placeholder boxes from <see cref="PlaceholderFactory"/>), guests, traffic, rain, sound, a sun that
    /// follows the clock, and the isometric camera. If you later build a real scene that
    /// already contains a GameRunner, this script does nothing.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (Object.FindFirstObjectByType<GameRunner>() != null) return;

            GameObject root = new GameObject("GameRoot");
            GameRunner runner = root.AddComponent<GameRunner>();
            DishArt.OwnRecipe = id => { OwnDish d = runner.Sim == null ? null : runner.Sim.FindOwnDish(id); return d == null ? null : d.Recipe; };

            GameObject world = new GameObject("World");
            world.transform.SetParent(root.transform, false);

            // the real scene first; if the file or most models are missing we fall back to placeholder boxes
            GameObject dressGo = new GameObject("Dressing");
            dressGo.transform.SetParent(world.transform, false);
            SceneDressing dressing = dressGo.AddComponent<SceneDressing>();
            if (!dressing.Build())
            {
                Object.Destroy(dressGo);
                dressing = null;
            }

            StreetView street = world.AddComponent<StreetView>();
            street.Build(dressing);

            GameObject standGo = new GameObject("Stand");
            standGo.transform.SetParent(world.transform, false);
            StandView stand = standGo.AddComponent<StandView>();
            stand.Bind(runner);
            stand.UseDressing(dressing);
            stand.Build();
            if (dressing != null) standGo.AddComponent<StandCrewView>().Bind(runner);   // step 6.18: the hired people (not on the placeholder boxes)

            StyleView style = world.AddComponent<StyleView>();   // step 4.7b: cosmetics
            style.Bind(runner, stand, dressing);

            GameObject guestsGo = new GameObject("Guests");
            guestsGo.transform.SetParent(world.transform, false);
            GuestView guests = guestsGo.AddComponent<GuestView>();
            guests.Bind(runner);

            GameObject trafficGo = new GameObject("Traffic");
            trafficGo.transform.SetParent(world.transform, false);
            TrafficView traffic = trafficGo.AddComponent<TrafficView>();
            traffic.Bind(runner);
            traffic.Build();

            GameObject rainGo = new GameObject("Rain");
            rainGo.transform.SetParent(world.transform, false);
            RainView rain = rainGo.AddComponent<RainView>();
            rain.Bind(runner);
            rain.Build();

            // step 1.2: petals, leaves and snow
            GameObject seasonGo = new GameObject("Season");
            seasonGo.transform.SetParent(world.transform, false);
            SeasonView season = seasonGo.AddComponent<SeasonView>();
            season.Bind(runner);
            season.Build();

            // step 1.3: puddles, paper scraps and the litter bin
            GameObject cleanGo = new GameObject("Clean");
            cleanGo.transform.SetParent(world.transform, false);
            CleanView clean = cleanGo.AddComponent<CleanView>();
            clean.Bind(runner);
            clean.Build();

            AudioDirector audio = root.AddComponent<AudioDirector>();
            audio.Bind(runner);

            // the old IMGUI panel stays as a safety net (off unless the new UI fails; F12 swaps)
            DebugHud hud = root.AddComponent<DebugHud>();
            hud.Bind(runner, stand);
            hud.enabled = false;

            // the window UI (step 0.4b) and the keyboard/mouse feed both UIs share
            UiRoot ui = root.AddComponent<UiRoot>();
            ui.Bind(runner, stand, hud);
            InputFeeder input = root.AddComponent<InputFeeder>();
            input.Bind(runner, stand, hud);

            Light sunLight = EnsureLight();
            Camera cam = EnsureCamera();

            PhotoMode photo = root.AddComponent<PhotoMode>();   // step 1.4
            photo.Bind(runner, cam.GetComponent<IsoCameraRig>());

            GameObject peopleGo = new GameObject("Street people");   // step 12.9: buskers, children, dog walkers, delivery bikes
            peopleGo.transform.SetParent(world.transform, false);   // its own object: a new street clears everything under it
            StreetPeople people = peopleGo.AddComponent<StreetPeople>();
            people.Bind(runner);
            StreetPeople.Spot = audio.Spot; StreetPeople.Once = n => audio.Play(n);   // their sounds (step 12.8)

            // step 3.1: the furniture on the patio and build mode
            GameObject furnGo = new GameObject("Furniture");
            furnGo.transform.SetParent(world.transform, false);
            FurnitureView furniture = furnGo.AddComponent<FurnitureView>();
            furniture.Bind(runner);
            RestaurantView restaurant = world.AddComponent<RestaurantView>();   // step 3.2: the rented restaurant's shell
            restaurant.Bind(runner, dressing);
            GameObject kitchenGo = new GameObject("Kitchen staff");   // step 3.3: the people who walk between the counter and the machines
            kitchenGo.transform.SetParent(world.transform, false);
            KitchenStaffView kitchenStaff = kitchenGo.AddComponent<KitchenStaffView>();
            kitchenStaff.Bind(runner);
            GameObject waiterGo = new GameObject("Waiters");   // step 3.4: the waiters on the dining floor
            waiterGo.transform.SetParent(world.transform, false);
            WaiterView waiters = waiterGo.AddComponent<WaiterView>();
            waiters.Bind(runner);
            GameObject courierGo = new GameObject("Couriers");   // step 4.3: delivery couriers and the tablet on the counter
            courierGo.transform.SetParent(world.transform, false);
            CourierView couriers = courierGo.AddComponent<CourierView>();
            couriers.Bind(runner);
            GameObject petGo = new GameObject("Pet");   // step 8.8: the caf\u00e9 cat or dog
            petGo.transform.SetParent(world.transform, false);
            PetView petView = petGo.AddComponent<PetView>();
            petView.Bind(runner);
            GameObject heatGo = new GameObject("Heat map");   // step 3.3: where staff walked today (H)
            heatGo.transform.SetParent(world.transform, false);
            HeatMapView heat = heatGo.AddComponent<HeatMapView>();
            heat.Bind(runner);
            GameObject truckGo = new GameObject("Food truck");   // step 4.1: the truck's event scene, far from the street
            truckGo.transform.SetParent(world.transform, false);
            TruckSceneView truck = truckGo.AddComponent<TruckSceneView>();
            truck.Bind(runner, cam.GetComponent<IsoCameraRig>());
            ShopMode build = root.AddComponent<ShopMode>();
            build.Bind(runner, furniture);

            // step 1.4: keepsakes from the regulars' stories
            GameObject keepGo = new GameObject("Keepsakes");
            keepGo.transform.SetParent(world.transform, false);
            KeepsakeView keep = keepGo.AddComponent<KeepsakeView>();
            keep.Bind(runner);
            keep.Build();

            DayNightLight daynight = root.AddComponent<DayNightLight>();
            daynight.Bind(runner, sunLight, cam, dressing != null ? dressing.StreetlightHeads : null);
        }

        private static Light EnsureLight()
        {
            Light existing = Object.FindFirstObjectByType<Light>();
            if (existing == null)
            {
                GameObject sun = new GameObject("Sun");
                Light l = sun.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                existing = l;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.66f);
            return existing;   // DayNightLight moves and colours it from the game clock
        }

        private static Camera EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.80f, 0.93f);   // DayNightLight changes it with the time of day
            cam.orthographic = false;   // step 6.15: the rig sets the lens
            if (cam.GetComponent<IsoCameraRig>() == null) cam.gameObject.AddComponent<IsoCameraRig>();
            return cam;
        }
    }
}
